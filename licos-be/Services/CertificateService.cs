using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;
using SixLabors.ImageSharp.Drawing.Processing;
using QRCoder;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Constants;
using licos_be.DTOs;
using System.Text.Json;
using licos_be.Interfaces.Services;

namespace licos_be.Services;

public class CertificateService : ICertificateService
{
    private readonly ICertificateRepository _repo;
    private readonly IMediaService _mediaService;
    private readonly IPrizeRepository _prizeRepo; // Assuming this exists or needed for batch
    private readonly ITeamRepository _teamRepo;

    public CertificateService(
        ICertificateRepository repo, 
        IMediaService mediaService,
        IPrizeRepository prizeRepo,
        ITeamRepository teamRepo)
    {
        _repo = repo;
        _mediaService = mediaService;
        _prizeRepo = prizeRepo;
        _teamRepo = teamRepo;
    }

    public async Task<CertificateTemplate?> GetTemplateAsync(Guid templateId)
    {
        return await _repo.GetTemplateByIdAsync(templateId);
    }

    public async Task<Guid> CreateTemplateAsync(CertificateTemplate template, IEnumerable<CertTemplateField> fields, IFormFile? backgroundFile)
    {
        if (backgroundFile != null)
        {
            var uploadResult = await _mediaService.UploadMediaAsync(backgroundFile);
            template.BackgroundMediaId = uploadResult.MediaId;
        }

        if (await _repo.TemplateNameExistsAsync(template.CreatedByUserId, template.TemplateName))
        {
            throw new Exception($"A template with the name '{template.TemplateName}' already exists.");
        }

        await _repo.AddTemplateAsync(template);
        await _repo.SaveChangesAsync(); // Save to get ID

        foreach (var field in fields)
        {
            field.TemplateId = template.CertificateTemplateId;
        }
        await _repo.AddFieldsBatchAsync(fields);
        await _repo.SaveChangesAsync();

        return template.CertificateTemplateId;
    }

    public async Task UpdateTemplateAsync(Guid templateId, CertificateTemplate template, IEnumerable<CertTemplateField> fields, IFormFile? backgroundFile)
    {
        var existing = await _repo.GetTemplateByIdAsync(templateId) ?? throw new Exception("Template not found");
        
        if (await _repo.TemplateNameExistsAsync(existing.CreatedByUserId, template.TemplateName, templateId))
        {
            throw new Exception($"A template with the name '{template.TemplateName}' already exists.");
        }

        existing.TemplateName = template.TemplateName;
        existing.Description = template.Description;
        existing.IsActive = template.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        if (backgroundFile != null)
        {
            var uploadResult = await _mediaService.UploadMediaAsync(backgroundFile);
            existing.BackgroundMediaId = uploadResult.MediaId;
        }

        await _repo.RemoveFieldsByTemplateIdAsync(templateId);
        foreach (var field in fields)
        {
            field.TemplateId = templateId;
        }
        await _repo.AddFieldsBatchAsync(fields);
        
        await _repo.UpdateTemplateAsync(existing);
        await _repo.SaveChangesAsync();
    }

    public async Task DeleteTemplateAsync(Guid templateId)
    {
        var template = await _repo.GetTemplateByIdAsync(templateId) ?? throw new Exception("Template not found");
        await _repo.DeleteTemplateAsync(template);
        await _repo.SaveChangesAsync();
    }

    public async Task<IEnumerable<CertificateTemplate>> GetTemplatesByCreatedUserAsync(Guid userId)
    {
        return await _repo.GetTemplatesByCreatedUserAsync(userId);
    }

    public async Task<byte[]> GeneratePreviewAsync(Guid? templateId, string? backgroundBase64, IEnumerable<CertTemplateField> fields)
    {
        Image bgImage;
        if (!string.IsNullOrEmpty(backgroundBase64))
        {
            var bytes = Convert.FromBase64String(backgroundBase64.Split(',').Last());
            bgImage = Image.Load(bytes);
        }
        else if (templateId.HasValue)
        {
            var template = await _repo.GetTemplateByIdAsync(templateId.Value);
            if (template?.BackgroundMedia?.Url == null) throw new Exception("Background not found");
            // In a real app, you'd download the image from Cloudinary URL or keep a local cache
            // For now, let's assume we can load from URL (need HttpClient)
            using var client = new HttpClient();
            var stream = await client.GetStreamAsync(template.BackgroundMedia.Url);
            bgImage = await Image.LoadAsync(stream);
        }
        else
        {
            throw new Exception("No background provided for preview");
        }

        using (bgImage)
        {
            RenderFields(bgImage, fields, GetMockData());
            using var ms = new MemoryStream();
            await bgImage.SaveAsJpegAsync(ms);
            return ms.ToArray();
        }
    }

    public async Task GenerateBatchAsync(Guid competitionId)
    {
        var awards = await _repo.GetPrizeAwardsByCompetitionIdAsync(competitionId);
        var certificatesToIssue = new List<IssuedCertificate>();

        foreach (var award in awards)
        {
            // Check if already has a certificate (assuming PrizeAwardId is unique enough)
            // In a real system, we might check IssuedCertificates table
            
            var template = award.Prize.CertificateTemplate 
                          ?? (await _repo.GetTemplatesByCreatedUserAsync(award.Competition.CreatedByUserId)).FirstOrDefault();

            if (template == null) continue;

            var recipientType = award.TeamId.HasValue ? "TEAM" : "USER";
            var recipientName = recipientType == "TEAM" 
                ? award.Team?.TeamName ?? "Team" 
                : award.User?.FullName ?? "Participant";

            var data = new Dictionary<string, string>
            {
                { CertificateFields.WinnerName, recipientName },
                { CertificateFields.CompetitionName, award.Competition.Title },
                { CertificateFields.PrizeName, award.Prize.PrizeName },
                { CertificateFields.IssueDate, DateTime.UtcNow.ToString("MMMM dd, yyyy") },
                { CertificateFields.CertificateId, Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper() },
                { CertificateFields.AwardNote, award.AwardNote ?? "" }
            };

            var certCode = Guid.NewGuid().ToString("N");
            var verifyUrl = $"https://licos.example.com/verify/{certCode}"; // Should come from config

            // Rendering
            using var client = new HttpClient();
            if (template.BackgroundMedia?.Url == null) continue;
            var streamData = await client.GetStreamAsync(template.BackgroundMedia.Url);
            using var image = await Image.LoadAsync(streamData);
            
            RenderFields(image, template.CertTemplateFields, data, verifyUrl);

            using var ms = new MemoryStream();
            await image.SaveAsJpegAsync(ms);
            ms.Position = 0;

            var fileName = $"cert_{certCode}.jpg";
            var uploadResult = await _mediaService.UploadImageStreamAsync(competitionId, ms, fileName, MediaTypes.CertificateImage);

            var issuedCert = new IssuedCertificate
            {
                CertificateCode = certCode,
                CertificateTemplateId = template.CertificateTemplateId,
                CompetitionId = competitionId,
                IssuedAt = DateTime.UtcNow,
                IssuedToName = recipientName,
                RecipientTypeCode = recipientType,
                UserId = award.UserId,
                TeamId = award.TeamId,
                PrizeAwardId = award.PrizeAwardId,
                FileUrl = uploadResult.Url,
                IssuedByUserId = award.Competition.CreatedByUserId // Set to organizer
            };

            certificatesToIssue.Add(issuedCert);
        }

        if (certificatesToIssue.Any())
        {
            await _repo.AddIssuedCertificatesBatchAsync(certificatesToIssue);
            await _repo.SaveChangesAsync();
        }
    }

    public async Task<object?> VerifyCertificateAsync(string certificateCode)
    {
        var cert = await _repo.GetIssuedCertificateByUuidAsync(certificateCode);
        if (cert == null) return null;

        var result = new
        {
            cert.CertificateCode,
            cert.IssuedToName,
            cert.IssuedAt,
            CompetitionTitle = cert.Competition.Title,
            PrizeName = cert.PrizeAward?.Prize?.PrizeName,
            RecipientType = cert.RecipientTypeCode,
            TeamMembers = cert.RecipientTypeCode == "TEAM" && cert.TeamId.HasValue 
                ? (await _teamRepo.GetTeamWithMembersAndCompetitionAsync(cert.TeamId.Value))?.TeamMembers.Select(tm => tm.User?.FullName ?? "Unknown")
                : null
        };

        return result;
    }

    private void RenderFields(Image image, IEnumerable<CertTemplateField> fields, Dictionary<string, string> data, string? verifyUrl = null)
    {
        foreach (var field in fields)
        {
            var style = JsonSerializer.Deserialize<JsonElement>(field.Style ?? "{}");
            var text = field.FieldName == CertificateFields.CustomText 
                ? (style.TryGetProperty("text", out var t) ? t.GetString() : "")
                : (data.ContainsKey(field.FieldName!) ? data[field.FieldName!] : "");

            if (field.FieldName == CertificateFields.QRCode)
            {
                RenderQRCode(image, field, verifyUrl ?? "https://licos.example.com/verify/MOCK");
                continue;
            }

            if (string.IsNullOrEmpty(text)) continue;

            // Use SystemFonts or load specific .ttf
            var fontSize = GetFontSize(style, image.Height);
            var font = SystemFonts.CreateFont("Arial", fontSize); 
            var color = Color.ParseHex(style.TryGetProperty("color", out var c) ? c.GetString() ?? "#000000" : "#000000");

            var x = (float)((field.PosX ?? 0) * image.Width / 100);
            var y = (float)((field.PosY ?? 0) * image.Height / 100);
            
            image.Mutate(ctx => ctx.DrawText(text, font, color, new PointF(x, y)));
        }
    }

    private void RenderQRCode(Image image, CertTemplateField field, string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        var qrBytes = qrCode.GetGraphic(20);
        using var qrImage = Image.Load(qrBytes);

        var style = JsonSerializer.Deserialize<JsonElement>(field.Style ?? "{}");
        var widthPercent = style.TryGetProperty("width", out var w) ? w.GetSingle() : 10f;
        
        var targetWidth = (int)(widthPercent * image.Width / 100);
        qrImage.Mutate(ctx => ctx.Resize(targetWidth, targetWidth));

        var x = (int)((field.PosX ?? 0) * image.Width / 100) - (targetWidth / 2);
        var y = (int)((field.PosY ?? 0) * image.Height / 100) - (targetWidth / 2);

        image.Mutate(ctx => ctx.DrawImage(qrImage, new Point(x, y), 1f));
    }

    private float GetFontSize(JsonElement style, int imageHeight)
    {
        if (style.TryGetProperty("fontSize", out var fs))
        {
            // fontSize is likely in pixels or points from FE canvas, need to scale to background image height if necessary
            // For now, assume it's absolute
            return fs.GetSingle();
        }
        return 24f;
    }

    private Dictionary<string, string> GetMockData()
    {
        return new Dictionary<string, string>
        {
            { CertificateFields.WinnerName, "John Doe" },
            { CertificateFields.CompetitionName, "Global Coding Challenge 2026" },
            { CertificateFields.PrizeName, "Grand Prize Winner" },
            { CertificateFields.IssueDate, DateTime.UtcNow.ToString("MMMM dd, yyyy") },
            { CertificateFields.CertificateId, "CERT-12345-6789" },
            { CertificateFields.AwardNote, "Outstanding performance in the algorithm round." }
        };
    }
}
