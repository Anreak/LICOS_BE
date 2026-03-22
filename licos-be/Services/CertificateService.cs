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
        var fieldList = fields.ToList();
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

        foreach (var field in fieldList)
        {
            field.TemplateId = template.CertificateTemplateId;
        }
        await _repo.AddFieldsBatchAsync(fieldList);
        await _repo.SaveChangesAsync();

        return template.CertificateTemplateId;
    }

    public async Task UpdateTemplateAsync(Guid templateId, CertificateTemplate templateDto, IEnumerable<CertTemplateField> fields, IFormFile? backgroundFile)
    {
        var fieldList = fields.ToList();
        var existing = await _repo.GetTemplateByIdAsync(templateId) ?? throw new Exception("Template not found");
        
        ValidateNotLockedByRegistration(existing);

        if (await _repo.TemplateNameExistsAsync(existing.CreatedByUserId, templateDto.TemplateName, templateId))
        {
            throw new Exception($"A template with the name '{templateDto.TemplateName}' already exists.");
        }

        existing.TemplateName = templateDto.TemplateName;
        existing.Description = templateDto.Description;
        existing.IsActive = templateDto.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        if (backgroundFile != null)
        {
            // Clean up old background media before assigning new one
            if (existing.BackgroundMediaId.HasValue)
            {
                await _mediaService.DeleteCompetitionMediaAsync(existing.BackgroundMediaId.Value);
            }

            var stream = backgroundFile.OpenReadStream();
            var uploadResult = await _mediaService.UploadImageStreamAsync(Guid.Empty, stream, backgroundFile.FileName, "CERT_BACKGROUND");
            existing.BackgroundMediaId = uploadResult.MediaId;
        }

        await _repo.RemoveFieldsByTemplateIdAsync(templateId);
        foreach (var field in fieldList)
        {
            field.TemplateId = templateId;
        }
        await _repo.AddFieldsBatchAsync(fieldList);
        
        await _repo.UpdateTemplateAsync(existing);
        await _repo.SaveChangesAsync();
    }

    public async Task DeleteTemplateAsync(Guid templateId)
    {
        var template = await _repo.GetTemplateByIdAsync(templateId) ?? throw new Exception("Template not found");
        
        ValidateNotLockedByRegistration(template);

        // Delete background media if exists
        if (template.BackgroundMediaId.HasValue)
        {
            await _mediaService.DeleteCompetitionMediaAsync(template.BackgroundMediaId.Value);
        }

        await _repo.DeleteTemplateAsync(template);
        await _repo.SaveChangesAsync();
    }

    public async Task<IEnumerable<CertificateTemplate>> GetTemplatesByCreatedUserAsync(Guid userId)
    {
        return await _repo.GetTemplatesByCreatedUserAsync(userId);
    }

    public async Task<byte[]> GeneratePreviewAsync(Guid? templateId, string? backgroundSource, IEnumerable<CertTemplateField> fields)
    {
        Image bgImage;
        if (!string.IsNullOrEmpty(backgroundSource))
        {
            if (backgroundSource.StartsWith("http"))
            {
                using var client = new HttpClient();
                var stream = await client.GetStreamAsync(backgroundSource);
                bgImage = await Image.LoadAsync(stream);
            }
            else
            {
                try
                {
                    var bytes = Convert.FromBase64String(backgroundSource.Split(',').Last());
                    bgImage = Image.Load(bytes);
                }
                catch (FormatException)
                {
                    throw new Exception("Invalid background image format. Expected Base64 or URL.");
                }
            }
        }
        else if (templateId.HasValue)
        {
            var template = await _repo.GetTemplateByIdAsync(templateId.Value);
            if (template?.BackgroundMedia?.Url == null) throw new Exception("Background not found");
            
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

            // Extract style properties
            var fontFamilyName = style.TryGetProperty("fontFamily", out var ff) ? ff.GetString() ?? "Arial" : "Arial";
            var color = Color.ParseHex(style.TryGetProperty("color", out var c) ? c.GetString() ?? "#000000" : "#000000");
            var isBold = style.TryGetProperty("fontWeight", out var fw) && fw.ValueKind == JsonValueKind.String && fw.GetString() == "bold";
            var isItalic = style.TryGetProperty("fontStyle", out var fst) && fst.ValueKind == JsonValueKind.String && fst.GetString() == "italic";
            var textAlignStr = style.TryGetProperty("textAlign", out var ta) ? ta.GetString() ?? "center" : "center";

            var fontStyle = FontStyle.Regular;
            if (isBold && isItalic) fontStyle = FontStyle.BoldItalic;
            else if (isBold) fontStyle = FontStyle.Bold;
            else if (isItalic) fontStyle = FontStyle.Italic;

            var horizontalAlignment = HorizontalAlignment.Center;
            if (textAlignStr == "left") horizontalAlignment = HorizontalAlignment.Left;
            else if (textAlignStr == "right") horizontalAlignment = HorizontalAlignment.Right;

            var fontSize = GetFontSize(style, image.Width);
            Font? font = null;
            try
            {
                // Try finding the requested font, otherwise fallback to Arial
                font = SystemFonts.CreateFont(fontFamilyName, fontSize, fontStyle);
            }
            catch
            {
                font = SystemFonts.CreateFont("Arial", fontSize, fontStyle);
            }

            var x = (float)((field.PosX ?? 0) * image.Width / 100);
            var y = (float)((field.PosY ?? 0) * image.Height / 100);

            // Text bounding box clamping
            var bbWidth = (field.Width ?? 0) > 0 
                ? (float)(field.Width.Value * image.Width / 100.0) 
                : 0f;

            if (bbWidth > 0 && font != null)
            {
                var options = new TextOptions(font);
                var measured = TextMeasurer.MeasureSize(text, options);
                
                // Shrink text until it fits within the bounding box width (minimum 6px)
                while (measured.Width > bbWidth && fontSize > 6f)
                {
                    fontSize -= 0.5f;
                    try { font = SystemFonts.CreateFont(fontFamilyName, fontSize, fontStyle); }
                    catch { font = SystemFonts.CreateFont("Arial", fontSize, fontStyle); }
                    
                    options = new TextOptions(font);
                    measured = TextMeasurer.MeasureSize(text, options);
                }
            }
            
            // Since the UI uses `padding: 4px`, the text visually starts 4 pixels indented from the box boundaries.
            // But this 4px is in the UI's 1000px coordinate system, so it needs to scale with image.Width.
            var scaleRatio = image.Width / 1000f;
            var paddingOffset = 4f * scaleRatio;

            // In HTML/CSS, the text height is line-height: 1.2 * fontSize. 
            // The symmetrical padding adds 8px total. Wait, the exact center of the UI box is:
            // Y + paddingTop + (1.2 * fontSize) / 2 = Y + 4px + 0.6 * fontSize.
            // ImageSharp's VerticalAlignment.Center perfectly aligns the em-box center to the origin!
            var verticalCenterOffset = 0.6f * fontSize; 

            var originX = x + paddingOffset;
            var originY = y + paddingOffset + verticalCenterOffset;
            var vertAlign = VerticalAlignment.Bottom; // Legacy default

            if (bbWidth > 0)
            {
                // Box mode: use VerticalAlignment.Center at the exact calculated CSS box center
                vertAlign = VerticalAlignment.Center;
                
                if (horizontalAlignment == HorizontalAlignment.Center)
                    originX = x + (bbWidth / 2);
                else if (horizontalAlignment == HorizontalAlignment.Right)
                    originX = x + bbWidth - paddingOffset;
            }
            else
            {
                // Legacy mode: x,y is Center-Bottom
                horizontalAlignment = HorizontalAlignment.Center;
                originX = x;
                originY = y;
            }

            var textOptions = new RichTextOptions(font!)
            {
                HorizontalAlignment = horizontalAlignment,
                VerticalAlignment = vertAlign,
                Origin = new PointF(originX, originY)
            };

            image.Mutate(ctx => ctx.DrawText(textOptions, text, color));
        }
    }

    private void RenderQRCode(Image image, CertTemplateField field, string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        var qrBytes = qrCode.GetGraphic(20);
        using var qrImage = Image.Load(qrBytes);

        var widthPercent = field.Width ?? 10;
        if (widthPercent <= 0) widthPercent = 10; // Fallback
        
        var targetWidth = (int)((float)widthPercent * image.Width / 100.0f);
        qrImage.Mutate(ctx => ctx.Resize(targetWidth, targetWidth));

        int x, y;
        if ((field.Width ?? 0) > 0)
        {
            // Box mode: x,y is Top-Left
            x = (int)((field.PosX ?? 0) * image.Width / 100);
            y = (int)((field.PosY ?? 0) * image.Height / 100);
        }
        else
        {
            // Legacy mode: x,y is Bottom-Center
            x = (int)((field.PosX ?? 0) * image.Width / 100) - (targetWidth / 2);
            y = (int)((field.PosY ?? 0) * image.Height / 100) - targetWidth;
        }

        image.Mutate(ctx => ctx.DrawImage(qrImage, new Point(x, y), 1f));
    }

    private float GetFontSize(JsonElement style, int imageWidth)
    {
        float baseSize = 24f;
        if (style.TryGetProperty("fontSize", out var fs))
        {
            if (fs.ValueKind == JsonValueKind.Number)
            {
                baseSize = fs.GetSingle();
            }
            else if (fs.ValueKind == JsonValueKind.String)
            {
                var strValue = fs.GetString();
                if (!string.IsNullOrEmpty(strValue))
                {
                    strValue = strValue.Replace("px", "").Trim();
                    if (float.TryParse(strValue, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedSize))
                    {
                        baseSize = parsedSize;
                    }
                }
            }
        }
        // SCALE: FE canvas max-width is 1000px. 
        // We scale the font size proportionally to the actual background image width.
        return baseSize * (imageWidth / 1000f);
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

    private void ValidateNotLockedByRegistration(CertificateTemplate template)
    {
        if (template.Prizes != null && template.Prizes.Any(p => p.Competition != null && p.Competition.RegistrationOpenAt <= DateTime.UtcNow))
        {
            throw new InvalidOperationException("Cannot modify or delete certificate template after competition registration has opened.");
        }
    }
}
