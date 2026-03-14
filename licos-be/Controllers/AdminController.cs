using System.Net.Mail;
using System.Text;
using ClosedXML.Excel;
using licos_be.DTOs.Admin;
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
                continue;
            }

            _db.Users.Add(new User
            {
                UserId = Guid.NewGuid(),
                Email = email,
                FullName = email,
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

    // POST /api/admin/import-users  (multipart/form-data)
    [HttpPost("import-users")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportUsers([FromForm] ImportUsersFormDto req)
    {
        if (req.File == null || req.File.Length == 0)
            return BadRequest(new { message = "File is empty." });

        var defaultRole = NormalizeRole(req.DefaultRole);

        List<(string Email, string Role)> rows;

        var ext = Path.GetExtension(req.File.FileName).ToLowerInvariant();
        if (ext == ".csv")
        {
            using var stream = req.File.OpenReadStream();
            rows = ReadUsersFromCsv(stream, defaultRole);
        }
        else if (ext == ".xlsx")
        {
            using var stream = req.File.OpenReadStream();
            rows = ReadUsersFromXlsx(stream, defaultRole);
        }
        else
        {
            return BadRequest(new { message = "Only .csv or .xlsx is supported." });
        }

        if (rows.Count == 0)
            return BadRequest(new { message = "No valid rows found. Required columns: Email, Role (Role optional)." });

        var emails = rows.Select(r => r.Email).Distinct().ToList();

        var existing = await _db.Users
            .Where(u => emails.Contains(u.Email.ToLower()))
            .ToListAsync();

        var existingMap = existing.ToDictionary(
            u => u.Email.Trim().ToLowerInvariant(),
            u => u
        );

        var now = DateTime.UtcNow;
        int created = 0, updated = 0;

        foreach (var (email, role) in rows)
        {
            if (existingMap.TryGetValue(email, out var u))
            {
                u.Role = role;
                u.Status = "Active";
                if (u.CreatedAt == null) u.CreatedAt = now;
                updated++;
            }
            else
            {
                _db.Users.Add(new User
                {
                    UserId = Guid.NewGuid(),
                    Email = email,
                    FullName = email,
                    AvatarUrl = null,
                    PhoneNumber = null,
                    Status = "Active",
                    CreatedAt = now,
                    GoogleSub = null,
                    Role = role
                });
                created++;
            }
        }

        await _db.SaveChangesAsync();

        return Ok(new { totalRows = rows.Count, created, updated });
    }

    private static bool IsValidEmail(string email)
    {
        try { _ = new MailAddress(email); return true; }
        catch { return false; }
    }

    // ---------------- Helpers for Import ----------------

    private static string NormalizeEmail(string email)
        => email.Trim().ToLowerInvariant();

    private static string NormalizeRole(string? role)
    {
        role = (role ?? "").Trim();
        if (string.IsNullOrWhiteSpace(role)) return "Member";

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Member"] = "Member",
            ["TeamLeader"] = "TeamLeader",
            ["Organizer"] = "Organizer",
            ["Mentor"] = "Mentor",
            ["Admin"] = "Admin"
        };

        return map.TryGetValue(role, out var normalized) ? normalized : "Member";
    }

    private static List<(string Email, string Role)> ReadUsersFromCsv(Stream stream, string defaultRole)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var lines = new List<string>();
        while (!reader.EndOfStream)
            lines.Add(reader.ReadLine() ?? "");

        if (lines.Count == 0) return new();

        char delim = lines[0].Contains(';') && !lines[0].Contains(',') ? ';' : ',';

        var header = SplitCsvLine(lines[0], delim);
        int emailIdx = IndexOfHeader(header, "email");
        int roleIdx = IndexOfHeader(header, "role");

        if (emailIdx < 0) return new();

        var result = new List<(string Email, string Role)>();
        for (int i = 1; i < lines.Count; i++)
        {
            var cols = SplitCsvLine(lines[i], delim);
            if (emailIdx >= cols.Count) continue;

            var email = cols[emailIdx]?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(email)) continue;

            var role = (roleIdx >= 0 && roleIdx < cols.Count) ? cols[roleIdx]?.Trim() : null;
            var finalRole = string.IsNullOrWhiteSpace(role) ? defaultRole : role;

            result.Add((NormalizeEmail(email), NormalizeRole(finalRole)));
        }

        return result.DistinctBy(x => x.Email).ToList();
    }

    private static List<(string Email, string Role)> ReadUsersFromXlsx(Stream stream, string defaultRole)
    {
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.First();

        var headerRow = ws.Row(1);
        var headers = headerRow.CellsUsed().Select(c => (c.GetString() ?? "").Trim()).ToList();

        int emailCol = IndexOfHeader(headers, "email") + 1; 
        int roleCol = IndexOfHeader(headers, "role") + 1;

        if (emailCol <= 0) return new();

        var result = new List<(string Email, string Role)>();
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;

        for (int r = 2; r <= lastRow; r++)
        {
            var email = ws.Cell(r, emailCol).GetString().Trim();
            if (string.IsNullOrWhiteSpace(email)) continue;

            string? role = null;
            if (roleCol > 0) role = ws.Cell(r, roleCol).GetString().Trim();

            var finalRole = string.IsNullOrWhiteSpace(role) ? defaultRole : role;
            result.Add((NormalizeEmail(email), NormalizeRole(finalRole)));
        }

        return result.DistinctBy(x => x.Email).ToList();
    }

    private static int IndexOfHeader(List<string> headers, string name)
    {
        for (int i = 0; i < headers.Count; i++)
            if (string.Equals(headers[i], name, StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    private static List<string> SplitCsvLine(string line, char delim)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (c == delim && !inQuotes)
            {
                res.Add(sb.ToString());
                sb.Clear();
            }
            else sb.Append(c);
        }

        res.Add(sb.ToString());
        return res;
    }
}