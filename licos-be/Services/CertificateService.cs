using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;
using SixLabors.ImageSharp.Drawing.Processing;
using QRCoder;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Constants;
using System.Text.Json;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using licos_be.Interfaces.Services;
using licos_be.DTOs;
using Microsoft.Extensions.Configuration;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.IRepositories;

namespace licos_be.Services;

public class CertificateService : ICertificateService
{
    private readonly ICertificateRepository _repo;
    private readonly IMediaService _mediaService;
    private readonly IPrizeRepository _prizeRepo; // Assuming this exists or needed for batch
    private readonly ITeamRepository _teamRepo;
    private readonly IConfiguration _config;
    private readonly INotificationService _notificationService;
    private readonly ICompetitionRepository _competitionRepo;

    public CertificateService(
        ICertificateRepository repo, 
        IMediaService mediaService,
        IPrizeRepository prizeRepo,
        ITeamRepository teamRepo,
        IConfiguration config,
        INotificationService notificationService,
        ICompetitionRepository competitionRepo)
    {
        _repo = repo;
        _mediaService = mediaService;
        _prizeRepo = prizeRepo;
        _teamRepo = teamRepo;
        _config = config;
        _notificationService = notificationService;
        _competitionRepo = competitionRepo;
    }

    public async Task<CertificateTemplate?> GetTemplateAsync(Guid templateId)
    {
        return await _repo.GetTemplateByIdAsync(templateId);
    }

    public async Task<Guid> CreateTemplateAsync(CertificateTemplate template, IEnumerable<CertTemplateField> fields, IFormFile? backgroundFile)
    {
        var fieldList = fields.ToList();
        
        if (backgroundFile == null || backgroundFile.Length == 0)
        {
            throw new ArgumentException("Cần có ảnh nền để tạo mẫu chứng chỉ.");
        }

        var uploadResult = await _mediaService.UploadMediaAsync(backgroundFile);
        template.BackgroundMediaId = uploadResult.MediaId;

        if (template.TemplateName.Length > 200)
        {
            throw new ArgumentException("Tên mẫu không được vượt quá 200 ký tự.");
        }

        if (template.Description?.Length > 1000)
        {
            throw new ArgumentException("Mô tả không được vượt quá 1000 ký tự.");
        }

        foreach (var field in fieldList)
        {
            if (field.FieldName?.Length > 50)
                throw new ArgumentException($"Tên trường '{field.FieldName}' vượt quá 50 ký tự.");
            if (field.Style?.Length > 500)
                throw new ArgumentException($"Kiểu hiển thị của trường '{field.FieldName}' vượt quá 500 ký tự.");
        }

        if (await _repo.TemplateNameExistsAsync(template.CreatedByUserId, template.TemplateName))
        {
            throw new Exception($"Mẫu có tên '{template.TemplateName}' đã tồn tại.");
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
        var existing = await _repo.GetTemplateByIdAsync(templateId) ?? throw new Exception("Không tìm thấy mẫu");
        
        ValidateNotLockedByRegistration(existing);

        if (templateDto.TemplateName.Length > 200)
        {
            throw new ArgumentException("Tên mẫu không được vượt quá 200 ký tự.");
        }

        if (templateDto.Description?.Length > 1000)
        {
            throw new ArgumentException("Mô tả không được vượt quá 1000 ký tự.");
        }

        foreach (var field in fieldList)
        {
            if (field.FieldName?.Length > 50)
                throw new ArgumentException($"Tên trường '{field.FieldName}' vượt quá 50 ký tự.");
            if (field.Style?.Length > 500)
                throw new ArgumentException($"Kiểu hiển thị của trường '{field.FieldName}' vượt quá 500 ký tự.");
        }

        if (await _repo.TemplateNameExistsAsync(existing.CreatedByUserId, templateDto.TemplateName, templateId))
        {
            throw new Exception($"Mẫu có tên '{templateDto.TemplateName}' đã tồn tại.");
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
        var template = await _repo.GetTemplateByIdAsync(templateId) ?? throw new Exception("Không tìm thấy mẫu");
        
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

    public async Task<bool> IsTemplateLockedAsync(Guid templateId)
    {
        var template = await _repo.GetTemplateByIdAsync(templateId);
        if (template == null) return false;
        
        return template.IssuedCertificates.Any() || 
               (template.Prizes != null && template.Prizes.Any(p => p.Competition != null && p.Competition.RegistrationOpenAt <= DateTime.UtcNow));
    }

    public async Task<byte[]> GeneratePreviewAsync(Guid? templateId, string? backgroundBase64, IEnumerable<CertTemplateField> fields)
    {
        SixLabors.ImageSharp.Image bgImage;
        if (!string.IsNullOrEmpty(backgroundBase64))
        {
            if (backgroundBase64.StartsWith("http"))
            {
                try
                {
                    var stream = await _mediaService.GetMediaStreamAsync(backgroundBase64);
                    bgImage = await SixLabors.ImageSharp.Image.LoadAsync(stream);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Không thể tải ảnh nền từ URL: {ex.Message}");
                }
            }
            else
            {
                try
                {
                    var bytes = Convert.FromBase64String(backgroundBase64.Split(',').Last());
                    bgImage = SixLabors.ImageSharp.Image.Load(bytes);
                }
                catch (FormatException)
                {
                    throw new Exception("Định dạng ảnh nền không hợp lệ. Vui lòng cung cấp Base64 hoặc URL.");
                }
            }
        }
        else if (templateId.HasValue)
        {
            var template = await _repo.GetTemplateByIdAsync(templateId.Value);
            if (template?.BackgroundMedia?.Url == null) throw new Exception("Không tìm thấy ảnh nền");
            
            var stream = await _mediaService.GetMediaStreamAsync(template.BackgroundMedia.Url);
            bgImage = await SixLabors.ImageSharp.Image.LoadAsync(stream);
        }
        else
        {
            throw new Exception("Chưa cung cấp ảnh nền để xem trước");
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
            
            var template = award.Prize?.CertificateTemplate 
                          ?? (await _repo.GetTemplatesByCreatedUserAsync(award.Competition?.CreatedByUserId ?? Guid.Empty)).FirstOrDefault();

            if (template?.BackgroundMedia?.Url == null)
            {
                 continue;
            }

            var recipientType = award.TeamId.HasValue ? "TEAM" : "USER";
            var recipientName = recipientType == "TEAM" 
                ? award.Team?.TeamName ?? "Team" 
                : award.User?.FullName ?? "Participant";

            var data = new Dictionary<string, string>
            {
                { CertificateFields.WinnerName, recipientName },
                { CertificateFields.CompetitionName, award.Competition?.Title ?? "Competition" },
                { CertificateFields.PrizeName, award.Prize?.PrizeName ?? "Award" },
                { CertificateFields.IssueDate, DateTime.UtcNow.ToString("MMMM dd, yyyy") },
                { CertificateFields.CertificateId, Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper() },
            };

            var certCode = Guid.NewGuid().ToString("N");

            // Rendering
            var streamData = await _mediaService.GetMediaStreamAsync(template.BackgroundMedia.Url);
            using var image = await SixLabors.ImageSharp.Image.LoadAsync(streamData);
            
            RenderFields(image, template.CertTemplateFields, data, certCode);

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
                IssuedByUserId = award.Competition?.CreatedByUserId ?? Guid.Empty
            };

            certificatesToIssue.Add(issuedCert);
        }

        if (certificatesToIssue.Any())
        {
            await _repo.AddIssuedCertificatesBatchAsync(certificatesToIssue);
            await _repo.SaveChangesAsync();

            // Get all participants for this competition to check status
            var participants = await _competitionRepo.GetParticipantSummariesAsync(competitionId, CancellationToken.None);
            var memberStatuses = participants.ToDictionary(p => p.UserId, p => p.RegistrationStatusCode);

            // Gửi thông báo
            var payloads = new List<(Guid userId, Dictionary<string, string> data)>();
            foreach (var cert in certificatesToIssue)
            {
                var award = awards.FirstOrDefault(a => a.PrizeAwardId == cert.PrizeAwardId);
                var competitionName = award?.Competition?.Title ?? "cuộc thi";
                var prizeName = award?.Prize?.PrizeName ?? "giải thưởng";

                var notiData = new Dictionary<string, string>
                {
                    { "CompetitionName", competitionName },
                    { "PrizeName", prizeName }
                };

                if (cert.UserId.HasValue)
                {
                    // For individual winners, they must be approved
                    if (memberStatuses.TryGetValue(cert.UserId.Value, out var status) && status == ParticipantRegistrationStatus.Approved)
                    {
                        payloads.Add((cert.UserId.Value, notiData));
                    }
                }
                else if (cert.TeamId.HasValue)
                {
                    var members = await _teamRepo.GetTeamMembersByTeamIdAsync(cert.TeamId.Value);
                    foreach (var member in members)
                    {
                        // Only notify APPROVED members
                        if (memberStatuses.TryGetValue(member.UserId, out var status) && status == ParticipantRegistrationStatus.Approved)
                        {
                            payloads.Add((member.UserId, notiData));
                        }
                    }
                }
            }

            if (payloads.Any())
            {
                await _notificationService.NotifyBulkAsync(payloads, NotificationTypes.CertificateAwarded);
            }
        }
    }

    public async Task<object?> VerifyCertificateAsync(string certificateCode)
    {
        var issued = await _repo.GetIssuedCertificateByUuidAsync(certificateCode);
        if (issued == null) return null;

        var participants = await _competitionRepo.GetParticipantSummariesAsync(issued.CompetitionId, CancellationToken.None);
        var memberStatuses = participants.ToDictionary(p => p.UserId, p => p.RegistrationStatusCode);

        // 1. Kiểm tra trạng thái của người nhận chính (nếu là cá nhân)
        if (!issued.TeamId.HasValue && issued.UserId.HasValue)
        {
            if (!memberStatuses.TryGetValue(issued.UserId.Value, out var status) || status != ParticipantRegistrationStatus.Approved)
                return null; // Chứng chỉ cá nhân bị vô hiệu hóa
        }

        var isTeam = issued.RecipientTypeCode == "TEAM" && issued.Team != null;
        var teamMembers = isTeam 
            ? issued.Team!.TeamMembers.ToList() 
            : new List<TeamMember>();

        // 2. Lọc danh sách thành viên: Chỉ hiển thị APPROVED
        var filteredMembers = teamMembers
            .Where(tm => memberStatuses.TryGetValue(tm.UserId, out var status) && status == ParticipantRegistrationStatus.Approved)
            .Select(tm => new { tm.User.FullName, tm.User.Email })
            .ToList();

        // 3. Nếu là chứng chỉ đội nhưng không còn thành viên nào Approved (hiếm gặp nhưng có thể)
        if (isTeam && !filteredMembers.Any())
            return null;

        return new
        {
            issued.IssuedToName,
            RecipientEmail = issued.User?.Email,
            issued.IssuedAt,
            CompetitionTitle = issued.Competition.Title,
            TemplateName = issued.CertificateTemplate.TemplateName,
            issued.FileUrl,
            issued.RecipientTypeCode,
            TeamMembers = isTeam ? filteredMembers : null
        };
    }

    public async Task<byte[]> GenerateCertificatePdfAsync(string certificateCode)
    {
        var issued = await _repo.GetIssuedCertificateByUuidAsync(certificateCode);
        if (issued == null) throw new KeyNotFoundException("Không tìm thấy chứng chỉ.");

        // 1. Get Image Bytes
        byte[] imageBytes;
        if (!string.IsNullOrEmpty(issued.FileUrl))
        {
            using (var client = new HttpClient())
            {
                imageBytes = await client.GetByteArrayAsync(issued.FileUrl);
            }
        }
        else
        {
            // If not uploaded yet, render it on the fly
            var fields = await _repo.GetFieldsByTemplateIdAsync(issued.CertificateTemplateId);
            var data = new Dictionary<string, string> { { CertificateFields.WinnerName, issued.IssuedToName } };
            // Add other data if available
            imageBytes = await RenderCertificateImageAsync(issued.CertificateTemplateId, fields, data, issued.CertificateCode);
        }

        // 2. Wrap into PDF using QuestPDF
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                // Set page size to fit image or standard A4 landscape
                page.Size(PageSizes.A4.Landscape());
                page.Margin(0);

                page.Content().Element(e =>
                {
                    e.Image(imageBytes).FitArea();
                });
            });
        }).GeneratePdf();
    }

    private async Task<byte[]> RenderCertificateImageAsync(Guid templateId, IEnumerable<CertTemplateField> fields, Dictionary<string, string> data, string code)
    {
        var template = await _repo.GetTemplateByIdAsync(templateId);
        if (template == null) return Array.Empty<byte>();

        byte[] backgroundBytes;
        using (var stream = await _mediaService.GetMediaStreamAsync(template.BackgroundMedia!.Url!))
        using (var ms = new MemoryStream())
        {
            await stream.CopyToAsync(ms);
            backgroundBytes = ms.ToArray();
        }

        using (var image = SixLabors.ImageSharp.Image.Load(backgroundBytes))
        {
            RenderFields(image, fields, data, code);
            using (var ms = new MemoryStream())
            {
                await image.SaveAsJpegAsync(ms);
                return ms.ToArray();
            }
        }
    }

    public async Task<IEnumerable<IssuedCertificateDto>> GetIssuedCertificatesByUserIdAsync(Guid userId)
    {
        var certificates = await _repo.GetIssuedCertificatesByUserIdAsync(userId);
        var filtered = new List<IssuedCertificate>();

        foreach (var c in certificates)
        {
            var p = await _competitionRepo.GetParticipantAsync(c.CompetitionId, userId, CancellationToken.None);
            if (p != null && p.RegistrationStatusCode == ParticipantRegistrationStatus.Approved)
            {
                filtered.Add(c);
            }
        }

        return filtered.Select(c => new IssuedCertificateDto
        {
            IssuedCertificateId = c.IssuedCertificateId,
            CertificateCode = c.CertificateCode,
            CompetitionTitle = c.Competition.Title,
            IssuedAt = c.IssuedAt,
            FileUrl = c.FileUrl
        });
    }

    public async Task<IEnumerable<CertificateCardDto>> GetMyCertificatesAsync(Guid userId)
    {
        var certificates = await _repo.GetMyCertificatesByUserIdAsync(userId);
        var filtered = new List<IssuedCertificate>();

        foreach (var c in certificates)
        {
            var p = await _competitionRepo.GetParticipantAsync(c.CompetitionId, userId, CancellationToken.None);
            if (p != null && p.RegistrationStatusCode == ParticipantRegistrationStatus.Approved)
            {
                filtered.Add(c);
            }
        }

        return filtered.Select(c => new CertificateCardDto
        {
            CompetitionName = c.Competition.Title,
            CertificateType = c.PrizeAward?.Prize?.PrizeName ?? "Người tham gia",
            IssuedAt = c.IssuedAt,
            ThumbnailUrl = c.FileUrl,
            CertificateCode = c.CertificateCode
        });
    }

    public async Task<CertificateDetailDto?> GetCertificateDetailAsync(string certificateCode, Guid? userId = null, string? userRole = null)
    {
        var cert = await _repo.GetIssuedCertificateByUuidAsync(certificateCode);
        if (cert == null) return null;

        var dto = new CertificateDetailDto
        {
            CompetitionName = cert.Competition.Title,
            IssuedToName = cert.IssuedToName,
            IssuedAt = cert.IssuedAt,
            CertificateImageUrl = cert.FileUrl,
            CertificateDescription = cert.CertificateTemplate.Description,
            IsTeam = cert.TeamId.HasValue,
            CertificateCode = cert.CertificateCode,
            CanDownload = userId.HasValue && !string.IsNullOrEmpty(userRole) 
                ? await IsUserAuthorizedToDownloadAsync(certificateCode, userId.Value, userRole)
                : false
        };

        // Nếu là chứng chỉ cá nhân, kiểm tra xem người nhận có bị loại không
        if (!cert.TeamId.HasValue && cert.UserId.HasValue)
        {
            var p = await _competitionRepo.GetParticipantAsync(cert.CompetitionId, cert.UserId.Value, CancellationToken.None);
            if (p == null || p.RegistrationStatusCode != ParticipantRegistrationStatus.Approved)
                return null;
        }

        if (cert.TeamId.HasValue)
        {
            var participants = await _competitionRepo.GetParticipantSummariesAsync(cert.CompetitionId, CancellationToken.None);
            var memberStatuses = participants.ToDictionary(p => p.UserId, p => p.RegistrationStatusCode);

            var teamMembers = await _teamRepo.GetTeamMembersByTeamIdAsync(cert.TeamId.Value);
            dto.TeamDescription = cert.Team?.TeamDescription;
            dto.TeamMembers = teamMembers
                .Where(tm => memberStatuses.TryGetValue(tm.UserId, out var status) && status == ParticipantRegistrationStatus.Approved)
                .Select(tm => new CertificateTeamMemberDto
                {
                    FullName = tm.User.FullName,
                    Role = tm.IsLeader ? "Trưởng nhóm" : "Thành viên"
                }).ToList();
        }

        return dto;
    }

    public async Task<bool> IsUserAuthorizedToDownloadAsync(string certificateCode, Guid userId, string userRole)
    {
        // 1. Organizer and Admin always have access
        if (userRole == "ORGANIZER" || userRole == "ADMIN")
            return true;

        var issued = await _repo.GetIssuedCertificateByUuidAsync(certificateCode);
        if (issued == null) return false;

        // 2. Individual owner check
        if (!issued.TeamId.HasValue && issued.UserId == userId)
        {
            var p = await _competitionRepo.GetParticipantAsync(issued.CompetitionId, userId, CancellationToken.None);
            return p != null && p.RegistrationStatusCode == ParticipantRegistrationStatus.Approved;
        }

        // 3. Team member check
        if (issued.TeamId.HasValue)
        {
            var participants = await _competitionRepo.GetParticipantSummariesAsync(issued.CompetitionId, CancellationToken.None);
            var memberStatuses = participants.ToDictionary(p => p.UserId, p => p.RegistrationStatusCode);

            if (memberStatuses.TryGetValue(userId, out var status) && status == ParticipantRegistrationStatus.Approved)
            {
                var members = await _teamRepo.GetTeamMembersByTeamIdAsync(issued.TeamId.Value);
                if (members.Any(m => m.UserId == userId))
                    return true;
            }
        }

        return false;
    }

    private void RenderFields(SixLabors.ImageSharp.Image image, IEnumerable<CertTemplateField> fields, Dictionary<string, string> data, string? certificateCode = null)
    {
        float paddingPx = 4f * (image.Width / 1000f);

        foreach (var field in fields)
        {
            var style = JsonSerializer.Deserialize<JsonElement>(field.Style ?? "{}");
            // TODO: Future development - Enable custom label handling
            /*
            var text = field.FieldName == CertificateFields.CustomText 
                ? (style.TryGetProperty("text", out var t) ? t.GetString() : "")
                : (data.ContainsKey(field.FieldName!) ? data[field.FieldName!] : "");
            */
            var text = (field.FieldName != CertificateFields.CustomText && data.ContainsKey(field.FieldName!)) 
                ? data[field.FieldName!] 
                : "";

            if (field.FieldName == CertificateFields.QRCode)
            {
                var frontendUrl = _config["Frontend:BaseUrl"] ?? "https://localhost:7223";
                var fullUrl = $"{frontendUrl.TrimEnd('/')}/Public/Certificates/Verify?code={Uri.EscapeDataString(certificateCode ?? "MOCK")}";
                RenderQRCode(image, field, paddingPx, fullUrl);
                continue;
            }

            if (string.IsNullOrEmpty(text)) continue;

            // Extract style properties
            var fontFamilyName = style.TryGetProperty("fontFamily", out var ff) ? ff.GetString() ?? "Arial" : "Arial";
            var color = SixLabors.ImageSharp.Color.ParseHex(style.TryGetProperty("color", out var c) ? c.GetString() ?? "#000000" : "#000000");
            var isBold = style.TryGetProperty("fontWeight", out var fw) && fw.ValueKind == JsonValueKind.String && fw.GetString() == "bold";
            var isItalic = style.TryGetProperty("fontStyle", out var fst) && fst.ValueKind == JsonValueKind.String && fst.GetString() == "italic";
            var textAlignStr = style.TryGetProperty("textAlign", out var ta) ? ta.GetString() ?? "center" : "center";

            var fontStyle = SixLabors.Fonts.FontStyle.Regular;
            if (isBold && isItalic) fontStyle = SixLabors.Fonts.FontStyle.BoldItalic;
            else if (isBold) fontStyle = SixLabors.Fonts.FontStyle.Bold;
            else if (isItalic) fontStyle = SixLabors.Fonts.FontStyle.Italic;

            var horizontalAlignment = SixLabors.Fonts.HorizontalAlignment.Center;
            if (textAlignStr == "left") horizontalAlignment = SixLabors.Fonts.HorizontalAlignment.Left;
            else if (textAlignStr == "right") horizontalAlignment = SixLabors.Fonts.HorizontalAlignment.Right;

            float fontSize = GetFontSize(style, image.Width);

            SixLabors.Fonts.Font? font;
            try { font = SixLabors.Fonts.SystemFonts.CreateFont(fontFamilyName, fontSize, fontStyle); }
            catch { font = SixLabors.Fonts.SystemFonts.CreateFont("Arial", fontSize, fontStyle); }

            // Calculate absolute coordinates based on % (0-100)
            double boxX = (field.PosX ?? 0) * image.Width / 100.0;
            double boxY = (field.PosY ?? 0) * image.Height / 100.0;
            double boxW = (field.Width ?? 0) * image.Width / 100.0;
            
            // Match UI's padding: 4px on a 1000px width reference 
            // This ensures the text inside the box aligns perfectly with the FE display.


            if (boxW > 0 && font != null)
            {
                var options = new SixLabors.Fonts.TextOptions(font);
                var measured = SixLabors.Fonts.TextMeasurer.MeasureSize(text, options);
                
                // Shrink text until it fits within the box width (with a safe margin)
                float safeWidth = (float)boxW - (paddingPx * 2);
                while (measured.Width > safeWidth && fontSize > 6f)
                {
                    fontSize -= 0.5f;
                    try { font = SixLabors.Fonts.SystemFonts.CreateFont(fontFamilyName, fontSize, fontStyle); }
                    catch { font = SixLabors.Fonts.SystemFonts.CreateFont("Arial", fontSize, fontStyle); }
                    
                    options = new SixLabors.Fonts.TextOptions(font);
                    measured = SixLabors.Fonts.TextMeasurer.MeasureSize(text, options);
                }
            }

            // originY is the Bottom of the text. 
            // On UI, the text bottom is `boxBottom - padding`.
            float originY = (float)(boxY - paddingPx);

            // originX depends on alignment
            float originX = (float)boxX + paddingPx; // Left alignment default
            if (horizontalAlignment == SixLabors.Fonts.HorizontalAlignment.Center)
                originX = (float)(boxX + (boxW / 2.0));
            else if (horizontalAlignment == SixLabors.Fonts.HorizontalAlignment.Right)
                originX = (float)(boxX + boxW - paddingPx);

            var textOptions = new SixLabors.ImageSharp.Drawing.Processing.RichTextOptions(font!)
            {
                HorizontalAlignment = horizontalAlignment,
                VerticalAlignment = SixLabors.Fonts.VerticalAlignment.Bottom,
                Origin = new SixLabors.ImageSharp.PointF(originX, originY)
            };

            image.Mutate(ctx => ctx.DrawText(textOptions, text, color));
        }
    }

    private void RenderQRCode(SixLabors.ImageSharp.Image image, CertTemplateField field, float paddingPx, string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        var qrBytes = qrCode.GetGraphic(20);
        using var qrImage = SixLabors.ImageSharp.Image.Load(qrBytes);

        var widthPercent = field.Width ?? 10;
        if (widthPercent <= 0) widthPercent = 10; // Fallback
        
        // targetWidth is the actual QR content size, which is (FullWidthPercent * imageWidth - 2 * padding)
        var boxWidth = (float)widthPercent * image.Width / 100.0f;
        var targetWidth = (int)(boxWidth - (2 * paddingPx));
        if (targetWidth < 1) targetWidth = 1;

        qrImage.Mutate(ctx => ctx.Resize(targetWidth, targetWidth));

        int x, y;
        if ((field.Width ?? 0) > 0)
        {
            // Box mode: field.PosY is the BOTTOM relative position of the box.
            // DrawImage needs Top-Left, so we subtract targetWidth (height of QR) and padding.
            x = (int)((field.PosX ?? 0) * image.Width / 100) + (int)paddingPx;
            y = (int)((field.PosY ?? 0) * image.Height / 100) - targetWidth - (int)paddingPx;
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
        if (template.IssuedCertificates.Any() || (template.Prizes != null && template.Prizes.Any(p => p.Competition != null && p.Competition.RegistrationOpenAt <= DateTime.UtcNow)))
        {
            throw new InvalidOperationException("Không thể chỉnh sửa hoặc xóa mẫu chứng chỉ sau khi cuộc thi đã mở đăng ký hoặc đã cấp chứng chỉ.");
        }
    }
}
