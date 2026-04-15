using licos_be.DTOs;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/certificates")]
public class CertificateController : ControllerBase
{
    private readonly ICertificateService _certificateService;
    private readonly IUserRepository _userRepository;

    public CertificateController(ICertificateService certificateService, IUserRepository userRepository)
    {
        _certificateService = certificateService;
        _userRepository = userRepository;
    }

    // ───────── Templates (CRUD) ─────────
    [HttpGet("templates")]
    [Authorize(Roles = "ORGANIZER,ADMIN")]
    public async Task<IActionResult> GetTemplates()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var templates = await _certificateService.GetTemplatesByCreatedUserAsync(userId.Value);
        
        // Map to include media URL if needed, or just return templates
        // For Index page, we want the BG image URL
        var dtos = new List<object>();
        foreach (var t in templates)
        {
            dtos.Add(new {
                t.CertificateTemplateId,
                t.TemplateName,
                t.Description,
                BackgroundImageUrl = t.BackgroundMedia?.Url,
                IsLocked = await _certificateService.IsTemplateLockedAsync(t.CertificateTemplateId)
            });
        }

        return Ok(dtos);
    }

    [HttpPost("templates")]
    [Authorize(Roles = "ORGANIZER,ADMIN")]
    public async Task<IActionResult> CreateTemplate([FromForm] CertificateTemplateCreateDto dto, IFormFile? background)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var template = new CertificateTemplate
        {
            TemplateName = dto.TemplateName,
            Description = dto.Description,
            CreatedByUserId = userId.Value,
            TemplateCode = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(), // Short unique code
            IsActive = true
        };

        var fields = dto.Fields.Select(f => new CertTemplateField
        {
            FieldName = f.FieldName,
            PosX = f.X,
            PosY = f.Y,
            Width = f.Width,
            Height = f.Height,
            Style = f.Style
        });

        try
        {
            var id = await _certificateService.CreateTemplateAsync(template, fields, background);
            return CreatedAtAction(nameof(GetTemplate), new { id }, new { id });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("templates/{id}")]
    [Authorize(Roles = "ORGANIZER,ADMIN")]
    public async Task<IActionResult> GetTemplate(Guid id)
    {
        var template = await _certificateService.GetTemplateAsync(id);
        if (template == null) return NotFound();

        var dto = new CertificateTemplateDetailDto
        {
            CertificateTemplateId = template.CertificateTemplateId,
            TemplateName = template.TemplateName,
            BackgroundImageUrl = template.BackgroundMedia?.Url,
            IsLocked = await _certificateService.IsTemplateLockedAsync(id),
            Fields = template.CertTemplateFields.Select(f => new CertificateFieldDto
            {
                FieldName = f.FieldName ?? "",
                X = f.PosX ?? 0,
                Y = f.PosY ?? 0,
                Width = f.Width ?? 0,
                Height = f.Height ?? 0,
                Style = f.Style ?? "{}"
            }).ToList()
        };

        return Ok(dto);
    }

    [HttpPut("templates/{id}")]
    [Authorize(Roles = "ORGANIZER,ADMIN")]
    public async Task<IActionResult> UpdateTemplate(Guid id, [FromForm] CertificateTemplateCreateDto dto, IFormFile? background)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var template = new CertificateTemplate
        {
            TemplateName = dto.TemplateName,
            Description = dto.Description,
            IsActive = true
        };

        var fields = dto.Fields.Select(f => new CertTemplateField
        {
            FieldName = f.FieldName,
            PosX = f.X,
            PosY = f.Y,
            Width = f.Width,
            Height = f.Height,
            Style = f.Style
        });

        try
        {
            await _certificateService.UpdateTemplateAsync(id, template, fields, background);
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("templates/{id}")]
    [Authorize(Roles = "ORGANIZER,ADMIN")]
    public async Task<IActionResult> DeleteTemplate(Guid id)
    {
        try
        {
            await _certificateService.DeleteTemplateAsync(id);
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ───────── Preview ─────────

    [HttpPost("templates/preview")]
    [Authorize(Roles = "ORGANIZER,MENTOR,ADMIN")]
    public async Task<IActionResult> Preview([FromBody] CertificatePreviewRequestDto dto)
    {
        var fields = dto.Fields.Select(f => new CertTemplateField
        {
            FieldName = f.FieldName,
            PosX = f.X,
            PosY = f.Y,
            Width = f.Width,
            Height = f.Height,
            Style = f.Style
        });

        try
        {
            var bytes = await _certificateService.GeneratePreviewAsync(null, dto.BackgroundBase64, fields);
            return File(bytes, "image/jpeg");
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ───────── Verification ─────────

    [HttpGet("verify/{code}")]
    [AllowAnonymous]
    public async Task<IActionResult> Verify(string code)
    {
        var result = await _certificateService.VerifyCertificateAsync(code);
        if (result == null) return NotFound(new { message = "Không tìm thấy chứng nhận hoặc mã không hợp lệ." });
        return Ok(result);
    }

    [HttpGet("{code}/download-pdf")]
    [Authorize]
    public async Task<IActionResult> DownloadPdf(string code)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        // Take the highest role or just check if any role is ADMIN/ORGANIZER
        var priorityRole = roles.Contains("ADMIN") ? "ADMIN" : (roles.Contains("ORGANIZER") ? "ORGANIZER" : "USER");

        var isAuthorized = await _certificateService.IsUserAuthorizedToDownloadAsync(code, userId.Value, priorityRole);
        if (!isAuthorized)
        {
            return Forbid();
        }

        try
        {
            var bytes = await _certificateService.GenerateCertificatePdfAsync(code);
            return File(bytes, "application/pdf", $"certificate-{code}.pdf");
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("user/{userId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetUserCertificates(Guid userId)
    {
        var targetUser = await _userRepository.GetUserByIdAsync(userId);
        if (targetUser == null) return NotFound(new { message = "Không tìm thấy người dùng." });

        var currentUserId = GetUserId();
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var isPrivileged = roles.Contains("ADMIN") || roles.Contains("ORGANIZER");

        // Privacy check: If not owner and not Admin/Organizer, check IsContactPublic
        if (currentUserId != userId && !isPrivileged && !targetUser.IsContactPublic)
        {
            return Forbid();
        }

        var certificates = await _certificateService.GetMyCertificatesAsync(userId);
        return Ok(certificates);
    }

    [HttpGet("my")]
    [Authorize]
    public async Task<IActionResult> GetMyCertificates()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var certificates = await _certificateService.GetMyCertificatesAsync(userId.Value);
        return Ok(certificates);
    }

    [HttpGet("detail/{code}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCertificateDetail(string code)
    {
        var userId = GetUserId();
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var priorityRole = roles.Contains("ADMIN") ? "ADMIN" : (roles.Contains("ORGANIZER") ? "ORGANIZER" : "USER");

        var detail = await _certificateService.GetCertificateDetailAsync(code, userId, priorityRole);
        if (detail == null) return NotFound(new { message = "Không tìm thấy chứng nhận." });
        return Ok(detail);
    }

    // ───────── Helpers ─────────

    private Guid? GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
