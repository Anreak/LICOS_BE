using System.Net.Mail;
using licos_be.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly LicosDbContext _db;

    public AdminController(LicosDbContext db)
    {
        _db = db;
    }

    // POST /api/admin/whitelist
    // Body: { "emails": ["a@gmail.com", "b@gmail.com"] }
    [HttpPost("whitelist")]
    public async Task<IActionResult> AddWhitelist([FromBody] WhitelistEmailsDto dto)
    {
        if (dto?.Emails == null || dto.Emails.Count == 0)
            return BadRequest(new { message = "Emails is empty." });

        var emails = dto.Emails
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        var invalid = emails.Where(e => !IsValidEmail(e)).ToList();
        if (invalid.Count > 0)
            return BadRequest(new { message = "Invalid email(s).", invalid });

        var existing = await _db.Users
            .Where(u => emails.Contains(u.Email.ToLower()))
            .ToListAsync();

        var existingSet = existing.Select(u => u.Email.Trim().ToLowerInvariant()).ToHashSet();

        var now = DateTime.UtcNow;
        var created = new List<string>();
        var existed = new List<object>();

        foreach (var email in emails)
        {
            if (existingSet.Contains(email))
            {
                var u = existing.First(x => x.Email.Trim().ToLowerInvariant() == email);
                existed.Add(new { u.Email, u.Status });
                continue; // ❗ không tự Active ở đây (đúng nghiệp vụ)
            }

            // Create whitelisted user: Active ngay
            _db.Users.Add(new User
            {
                UserId = Guid.NewGuid(),
                Email = email,
                FullName = email,      // placeholder
                AvatarUrl = null,
                PhoneNumber = null,
                Status = "Active",
                CreatedAt = now,
                GoogleSub = null,
                Role = "Member"
            });

            created.Add(email);
        }

        await _db.SaveChangesAsync();

        return Ok(new
        {
            totalInput = emails.Count,
            createdCount = created.Count,
            createdEmails = created,
            existedCount = existed.Count,
            existed
        });
    }

    // GET /api/admin/pending-users
    [HttpGet("pending-users")]
    public async Task<IActionResult> PendingUsers()
    {
        var users = await _db.Users
            .Where(u => u.Status == "Pending")
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new
            {
                u.UserId,
                u.Email,
                u.FullName,
                u.GoogleSub,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    // POST /api/admin/users/{id}/approve
    [HttpPost("users/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound(new { message = "User not found." });

        user.Status = "Active";
        await _db.SaveChangesAsync();

        return Ok(new { message = "Approved (Active)." });
    }

    // POST /api/admin/users/{id}/reject
    [HttpPost("users/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound(new { message = "User not found." });

        user.Status = "Rejected";
        await _db.SaveChangesAsync();

        return Ok(new { message = "Rejected." });
    }

    private static bool IsValidEmail(string email)
    {
        try { _ = new MailAddress(email); return true; }
        catch { return false; }
    }
}

public record WhitelistEmailsDto(List<string> Emails);