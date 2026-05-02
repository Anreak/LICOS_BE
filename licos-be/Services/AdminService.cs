using ClosedXML.Excel;
using licos_be.DTOs.Admin;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Text;

namespace licos_be.Services;

public class AdminService : IAdminService
{
    private readonly LicosDbContext _db;
    private readonly INotificationService _notificationService;

    public AdminService(LicosDbContext db, INotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    public async Task<AdminWhitelistResultDto> AddWhitelistAsync(WhitelistEmailsDto dto)
    {
        var emails = dto.Emails
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        var invalid = emails.Where(e => !IsValidEmail(e)).ToList();
        if (invalid.Count > 0)
            throw new ArgumentException($"Email không hợp lệ: {string.Join(", ", invalid)}");

        var existing = await _db.Users
            .Where(u => emails.Contains(u.Email.ToLower()))
            .ToListAsync();

        var existingSet = existing.Select(u => u.Email.Trim().ToLowerInvariant()).ToHashSet();
        var memberRole = await GetOrCreateMemberRoleAsync();
        var now = DateTime.UtcNow;
        var created = new List<string>();
        var existed = new List<AdminExistedEmailDto>();

        foreach (var email in emails)
        {
            if (existingSet.Contains(email))
            {
                var u = existing.First(x => x.Email.Trim().ToLowerInvariant() == email);
                existed.Add(new AdminExistedEmailDto { Email = u.Email, Status = u.Status });
                continue;
            }

            var userId = Guid.NewGuid();
            _db.Users.Add(new User
            {
                UserId = userId, Email = email, FullName = "User",
                AvatarUrl = null, Status = "ACTIVE", CreatedAt = now, GoogleSub = null,
            });
            _db.UserSystemRoles.Add(new UserSystemRole
            {
                UserSystemRoleId = Guid.NewGuid(), UserId = userId,
                RoleId = memberRole.RoleId, GrantedAt = now, IsActive = true,
            });
            created.Add(email);
        }

        await _db.SaveChangesAsync();

        return new AdminWhitelistResultDto
        {
            TotalInput = emails.Count, CreatedCount = created.Count,
            CreatedEmails = created, ExistedCount = existed.Count, Existed = existed
        };
    }

    public async Task<AdminPagedResultDto<AdminPendingUserDto>> GetPendingUsersAsync(int page, int pageSize)
    {
        NormalizePaging(ref page, ref pageSize);
        var query = _db.Users.Where(u => u.Status == "PENDING");
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new AdminPendingUserDto
            {
                UserId = u.UserId, Email = u.Email, FullName = u.FullName,
                GoogleSub = u.GoogleSub, CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return new AdminPagedResultDto<AdminPendingUserDto>
        { Items = items, TotalCount = totalCount, TotalPages = totalPages, CurrentPage = page, PageSize = pageSize };
    }

    public async Task<AdminDashboardStatsResponseDto> GetDashboardStatsAsync(CancellationToken ct)
    {
        var generatedAtUtc = DateTime.UtcNow;
        var currentWeekStartUtc = StartOfUtcWeek(generatedAtUtc);
        var firstWeekStartUtc = currentWeekStartUtc.AddDays(-7 * 11);
        var trendWindowEndUtcExclusive = currentWeekStartUtc.AddDays(7);

        var totalUsers = await _db.Users.AsNoTracking().CountAsync(ct);
        var activeUsers = await _db.Users.AsNoTracking().CountAsync(x => x.Status == "ACTIVE", ct);
        var pendingUsers = await _db.Users.AsNoTracking().CountAsync(x => x.Status == "PENDING", ct);
        var prohibitedUsers = await _db.Users.AsNoTracking().CountAsync(x => x.Status == "PROHIBITED", ct);
        var totalCompetitions = await _db.Competitions.AsNoTracking().CountAsync(ct);
        var totalSubmissions = await _db.Submissions.AsNoTracking().CountAsync(ct);
        var openAppeals = await _db.AppealCases.AsNoTracking()
            .CountAsync(x => x.StatusCode == "OPEN" || x.StatusCode == "UNDER_REVIEW", ct);
        var pendingMentorReviews = await _db.Competitions.AsNoTracking()
            .CountAsync(x => x.MentorReviewStatusCode == "PENDING", ct);

        var userStatusBreakdown = await _db.Users.AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new AdminDashboardStatusCountDto
            { Status = string.IsNullOrWhiteSpace(g.Key) ? "UNKNOWN" : g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Status)
            .ToListAsync(ct);

        var competitionStatusBreakdown = await _db.Competitions.AsNoTracking()
            .GroupBy(x => x.StatusCode)
            .Select(g => new AdminDashboardStatusCountDto
            { Status = string.IsNullOrWhiteSpace(g.Key) ? "UNKNOWN" : g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Status)
            .ToListAsync(ct);

        var userTrendRaw = await _db.Users.AsNoTracking()
            .Where(x => x.CreatedAt >= firstWeekStartUtc && x.CreatedAt < trendWindowEndUtcExclusive)
            .Select(x => x.CreatedAt).ToListAsync(ct);

        var competitionTrendRaw = await _db.Competitions.AsNoTracking()
            .Where(x => x.CreatedAt >= firstWeekStartUtc && x.CreatedAt < trendWindowEndUtcExclusive)
            .Select(x => x.CreatedAt).ToListAsync(ct);

        var topCompetitions = await _db.Competitions.AsNoTracking()
            .Select(x => new AdminDashboardTopCompetitionDto
            {
                CompetitionId = x.CompetitionId, CompetitionCode = x.CompetitionCode,
                Title = x.Title, StatusCode = x.StatusCode,
                SubmissionCount = x.Submissions.Count, ParticipantCount = x.CompetitionParticipants.Count
            })
            .OrderByDescending(x => x.SubmissionCount).ThenBy(x => x.CompetitionCode)
            .Take(10).ToListAsync(ct);

        var weeklyTrend = BuildWeeklyTrend(firstWeekStartUtc, userTrendRaw, competitionTrendRaw);

        return new AdminDashboardStatsResponseDto
        {
            GeneratedAtUtc = generatedAtUtc,
            Summary = new AdminDashboardSummaryDto
            {
                TotalUsers = totalUsers, ActiveUsers = activeUsers, PendingUsers = pendingUsers,
                ProhibitedUsers = prohibitedUsers, TotalCompetitions = totalCompetitions,
                TotalSubmissions = totalSubmissions, OpenAppeals = openAppeals,
                PendingMentorReviews = pendingMentorReviews
            },
            UserStatusBreakdown = userStatusBreakdown,
            CompetitionStatusBreakdown = competitionStatusBreakdown,
            WeeklyTrend = weeklyTrend,
            TopCompetitions = topCompetitions
        };
    }

    public async Task ApproveUserAsync(Guid userId, Guid adminId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new KeyNotFoundException("Không tìm thấy người dùng.");

        user.Status = "ACTIVE";
        _db.UserAccessAudits.Add(new UserAccessAudit
        {
            UserAccessAuditId = Guid.NewGuid(), UserId = userId,
            Action = "APPROVED", ActionAt = DateTime.UtcNow, ActionByUserId = adminId
        });
        await _db.SaveChangesAsync();

        // UC-46
        await _notificationService.NotifyUserAccessApprovedAsync(user);
    }

    public async Task RejectUserAsync(Guid userId, Guid adminId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new KeyNotFoundException("Không tìm thấy người dùng.");

        user.Status = "REJECTED";
        _db.UserAccessAudits.Add(new UserAccessAudit
        {
            UserAccessAuditId = Guid.NewGuid(), UserId = userId,
            Action = "REJECTED", ActionAt = DateTime.UtcNow, ActionByUserId = adminId
        });
        await _db.SaveChangesAsync();
    }

    public async Task<AdminPagedResultDto<AdminApprovalHistoryItemDto>> GetApprovalHistoryAsync(
        string? email, DateTime? dateFrom, DateTime? dateTo, string? action, int page, int pageSize)
    {
        NormalizePaging(ref page, ref pageSize);

        IQueryable<UserAccessAudit> query = _db.UserAccessAudits
            .Include(a => a.User).Include(a => a.ActionByUser);

        if (!string.IsNullOrWhiteSpace(email))
        {
            var e = email.Trim().ToLower();
            query = query.Where(a => a.User.Email.ToLower().Contains(e));
        }
        if (dateFrom.HasValue)
            query = query.Where(a => a.ActionAt >= dateFrom.Value);
        if (dateTo.HasValue)
            query = query.Where(a => a.ActionAt < dateTo.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action.ToUpper());

        var ordered = query.OrderByDescending(a => a.ActionAt);
        var totalCount = await ordered.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new AdminApprovalHistoryItemDto
            {
                UserAccessAuditId = a.UserAccessAuditId, UserEmail = a.User.Email,
                Action = a.Action, ActionAt = a.ActionAt,
                UserCreatedAt = a.User.CreatedAt, ActionByAdminEmail = a.ActionByUser.Email
            })
            .ToListAsync();

        return new AdminPagedResultDto<AdminApprovalHistoryItemDto>
        { Items = items, TotalCount = totalCount, TotalPages = totalPages, CurrentPage = page, PageSize = pageSize };
    }

    public async Task<AdminPagedResultDto<AdminUserDto>> GetAllUsersAsync(
        int page, int pageSize, string? search, DateTime? dateFrom, DateTime? dateTo, string? role, string? status)
    {
        NormalizePaging(ref page, ref pageSize);
        IQueryable<User> query = _db.Users;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => (u.FullName != null && u.FullName.ToLower().Contains(s))
                                     || u.Email.ToLower().Contains(s));
        }
        if (dateFrom.HasValue)
            query = query.Where(u => u.CreatedAt >= dateFrom.Value);
        if (dateTo.HasValue)
            query = query.Where(u => u.CreatedAt < dateTo.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(u => u.Status == status.ToUpper());
        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.UserSystemRoleUsers.Any(ur => ur.IsActive && ur.Role.RoleCode == role.ToUpper()));

        var ordered = query.OrderByDescending(u => u.CreatedAt);
        var totalCount = await ordered.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var users = await ordered.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new AdminUserDto
            {
                UserId = u.UserId, Email = u.Email, FullName = u.FullName,
                Status = u.Status, CreatedAt = u.CreatedAt,
                Roles = u.UserSystemRoleUsers.Where(ur => ur.IsActive).Select(ur => ur.Role.RoleCode).ToList()
            })
            .ToListAsync();

        return new AdminPagedResultDto<AdminUserDto>
        { Items = users, TotalCount = totalCount, TotalPages = totalPages, CurrentPage = page, PageSize = pageSize };
    }

    public async Task SetUserStatusAsync(Guid userId, string newStatus)
    {
        var allowed = new[] { "REJECTED", "PROHIBITED", "ACTIVE", "PENDING" };
        var normalized = newStatus?.ToUpperInvariant() ?? "";
        if (!allowed.Contains(normalized))
            throw new ArgumentException("Trạng thái phải là 'REJECTED', 'PROHIBITED', 'ACTIVE', hoặc 'PENDING'.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new KeyNotFoundException("Không tìm thấy người dùng.");

        if (normalized != "ACTIVE")
        {
            var isAdmin = await _db.UserSystemRoles
                .AnyAsync(ur => ur.UserId == userId && ur.IsActive && ur.Role.RoleCode == "ADMIN");
            if (isAdmin)
            {
                var activeAdminCount = await _db.UserSystemRoles
                    .CountAsync(ur => ur.IsActive && ur.Role.RoleCode == "ADMIN" && ur.User.Status == "ACTIVE");
                if (activeAdminCount <= 1)
                    throw new InvalidOperationException("Không thể thay đổi trạng thái. Phải có ít nhất một ADMIN duy trì trạng thái ACTIVE trong hệ thống.");
            }
        }

        user.Status = normalized;
        await _db.SaveChangesAsync();
    }

    public async Task<List<string>> SetUserRolesAsync(Guid userId, List<string> roles)
    {
        var validRoles = new[] { "ADMIN", "ORGANIZER", "MENTOR", "MEMBER" };

        var normalized = roles
            .Select(r => r.Trim().ToUpperInvariant())
            .Where(r => validRoles.Contains(r))
            .Distinct().ToList();

        if (normalized.Count == 0)
            throw new ArgumentException("Không có vai trò hợp lệ nào được cung cấp. Các vai trò hợp lệ: ADMIN, ORGANIZER, MENTOR, MEMBER.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new KeyNotFoundException("Không tìm thấy người dùng.");

        var currentRoles = await _db.UserSystemRoles
            .Where(ur => ur.UserId == userId && ur.IsActive)
            .Include(ur => ur.Role).ToListAsync();

        var hadAdmin = currentRoles.Any(ur => ur.Role.RoleCode == "ADMIN");
        var willHaveAdmin = normalized.Contains("ADMIN");

        if (hadAdmin && !willHaveAdmin)
        {
            var activeAdminCount = await _db.UserSystemRoles
                .CountAsync(ur => ur.IsActive && ur.Role.RoleCode == "ADMIN" && ur.User.Status == "ACTIVE");
            if (activeAdminCount <= 1 && user.Status == "ACTIVE")
                throw new InvalidOperationException("Không thể xóa vai trò ADMIN. Phải có ít nhất một ADMIN duy trì trạng thái ACTIVE trong hệ thống.");
        }

        var roleMap = await GetOrCreateRolesAsync(normalized);

        foreach (var ur in currentRoles)
        {
            if (!normalized.Contains(ur.Role.RoleCode))
                ur.IsActive = false;
        }

        var existingUserRoles = await _db.UserSystemRoles
            .Where(ur => ur.UserId == userId).Include(ur => ur.Role).ToListAsync();

        foreach (var roleCode in normalized)
        {
            var existing = existingUserRoles.FirstOrDefault(ur => ur.Role.RoleCode == roleCode);
            if (existing != null) { existing.IsActive = true; }
            else
            {
                _db.UserSystemRoles.Add(new UserSystemRole
                {
                    UserSystemRoleId = Guid.NewGuid(), UserId = userId,
                    RoleId = roleMap[roleCode].RoleId, GrantedAt = DateTime.UtcNow, IsActive = true,
                });
            }
        }

        await _db.SaveChangesAsync();
        return normalized;
    }

    public async Task<AdminImportResultDto> ImportUsersAsync(IFormFile file, string? defaultRole)
    {
        var normalizedDefaultRole = NormalizeRole(defaultRole);
        List<(string email, string role)> rows;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext == ".csv")
        {
            using var stream = file.OpenReadStream();
            rows = ReadUsersFromCsv(stream, normalizedDefaultRole);
        }
        else if (ext == ".xlsx")
        {
            using var stream = file.OpenReadStream();
            rows = ReadUsersFromXlsx(stream, normalizedDefaultRole);
        }
        else
            throw new ArgumentException("Chỉ hỗ trợ tệp .csv hoặc .xlsx.");

        if (rows.Count == 0)
            throw new ArgumentException("Không tìm thấy hàng hợp lệ. Các cột bắt buộc: Email, Role (vai trò không bắt buộc).");

        var emails = rows.Select(r => r.email).Distinct().ToList();
        var existing = await _db.Users.Where(u => emails.Contains(u.Email.ToLower())).ToListAsync();
        var existingMap = existing.ToDictionary(u => u.Email.Trim().ToLowerInvariant(), u => u);

        var roleCodes = rows.Select(r => r.role).Distinct().ToList();
        var roleMap = await GetOrCreateRolesAsync(roleCodes);

        var now = DateTime.UtcNow;
        int created = 0, updated = 0;

        foreach (var (email, role) in rows)
        {
            if (existingMap.TryGetValue(email, out var u))
            {
                u.Status = "ACTIVE";
                var hasRole = await _db.UserSystemRoles
                    .AnyAsync(ur => ur.UserId == u.UserId && ur.RoleId == roleMap[role].RoleId && ur.IsActive);
                if (!hasRole && roleMap.ContainsKey(role))
                {
                    _db.UserSystemRoles.Add(new UserSystemRole
                    {
                        UserSystemRoleId = Guid.NewGuid(), UserId = u.UserId,
                        RoleId = roleMap[role].RoleId, GrantedAt = now, IsActive = true,
                    });
                }
                updated++;
            }
            else
            {
                var userId = Guid.NewGuid();
                _db.Users.Add(new User
                {
                    UserId = userId, Email = email, FullName = "User",
                    AvatarUrl = null, Status = "ACTIVE", CreatedAt = now, GoogleSub = null,
                });
                if (roleMap.ContainsKey(role))
                {
                    _db.UserSystemRoles.Add(new UserSystemRole
                    {
                        UserSystemRoleId = Guid.NewGuid(), UserId = userId,
                        RoleId = roleMap[role].RoleId, GrantedAt = now, IsActive = true,
                    });
                }
                created++;
            }
        }

        await _db.SaveChangesAsync();
        return new AdminImportResultDto { TotalRows = rows.Count, Created = created, Updated = updated };
    }

    // ───────── Private helpers ─────────

    private static void NormalizePaging(ref int page, ref int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;
    }

    private static bool IsValidEmail(string email)
    {
        try { _ = new MailAddress(email); return true; }
        catch { return false; }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string NormalizeRole(string? role)
    {
        role = (role ?? "").Trim();
        if (string.IsNullOrWhiteSpace(role)) return "MEMBER";
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["member"] = "MEMBER", ["teamleader"] = "TEAMLEADER",
            ["organizer"] = "ORGANIZER", ["mentor"] = "MENTOR", ["admin"] = "ADMIN"
        };
        return map.TryGetValue(role, out var normalized) ? normalized : "MEMBER";
    }

    private async Task<SystemRole> GetOrCreateMemberRoleAsync()
    {
        var role = await _db.SystemRoles.FirstOrDefaultAsync(r => r.RoleCode == "MEMBER");
        if (role != null) return role;
        role = new SystemRole
        {
            RoleId = Guid.NewGuid(), RoleCode = "MEMBER", RoleName = "Member",
            IsAssignable = true, CreatedAt = DateTime.UtcNow,
        };
        _db.SystemRoles.Add(role);
        return role;
    }

    private async Task<Dictionary<string, SystemRole>> GetOrCreateRolesAsync(List<string> roleCodes)
    {
        var existingRoles = await _db.SystemRoles
            .Where(r => roleCodes.Contains(r.RoleCode))
            .ToDictionaryAsync(r => r.RoleCode, r => r);

        foreach (var code in roleCodes)
        {
            if (!existingRoles.ContainsKey(code))
            {
                var newRole = new SystemRole
                {
                    RoleId = Guid.NewGuid(), RoleCode = code,
                    RoleName = code.Substring(0, 1).ToUpper() + code.Substring(1).ToLower(),
                    IsAssignable = true, CreatedAt = DateTime.UtcNow,
                };
                _db.SystemRoles.Add(newRole);
                existingRoles[code] = newRole;
            }
        }
        return existingRoles;
    }

    // ───────── CSV / XLSX Readers ─────────

    private static List<(string email, string role)> ReadUsersFromCsv(Stream stream, string defaultRole)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var lines = new List<string>();
        while (!reader.EndOfStream) lines.Add(reader.ReadLine() ?? "");
        if (lines.Count == 0) return new();

        char delim = lines[0].Contains(';') && !lines[0].Contains(',') ? ';' : ',';
        var header = SplitCsvLine(lines[0], delim);
        int emailIdx = IndexOfHeader(header, "email");
        int roleIdx = IndexOfHeader(header, "role");
        if (emailIdx < 0) return new();

        var result = new List<(string email, string role)>();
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
        return result.DistinctBy(x => x.email).ToList();
    }

    private static List<(string email, string role)> ReadUsersFromXlsx(Stream stream, string defaultRole)
    {
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.First();
        var headerRow = ws.Row(1);
        var headers = headerRow.CellsUsed().Select(c => (c.GetString() ?? "").Trim()).ToList();
        int emailCol = IndexOfHeader(headers, "email") + 1;
        int roleCol = IndexOfHeader(headers, "role") + 1;
        if (emailCol <= 0) return new();

        var result = new List<(string email, string role)>();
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
        return result.DistinctBy(x => x.email).ToList();
    }

    private static int IndexOfHeader(List<string> headers, string name)
    {
        for (int i = 0; i < headers.Count; i++)
            if (string.Equals(headers[i], name, StringComparison.OrdinalIgnoreCase)) return i;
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
            if (c == '"') { inQuotes = !inQuotes; continue; }
            if (c == delim && !inQuotes) { res.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        res.Add(sb.ToString());
        return res;
    }

    private static DateTime StartOfUtcWeek(DateTime valueUtc)
    {
        var utcDate = valueUtc.Date;
        var delta = ((int)utcDate.DayOfWeek + 6) % 7;
        return utcDate.AddDays(-delta);
    }

    private static IReadOnlyCollection<AdminDashboardWeeklyTrendDto> BuildWeeklyTrend(
        DateTime firstWeekStartUtc,
        IReadOnlyCollection<DateTime> userCreatedAts,
        IReadOnlyCollection<DateTime> competitionCreatedAts)
    {
        var userCounts = BuildCountLookupByWeek(firstWeekStartUtc, userCreatedAts);
        var compCounts = BuildCountLookupByWeek(firstWeekStartUtc, competitionCreatedAts);
        var trend = new List<AdminDashboardWeeklyTrendDto>(capacity: 12);
        for (var i = 0; i < 12; i++)
        {
            var ws = firstWeekStartUtc.AddDays(i * 7);
            trend.Add(new AdminDashboardWeeklyTrendDto
            {
                WeekStartUtc = ws, WeekEndUtc = ws.AddDays(7),
                NewUsers = userCounts.TryGetValue(i, out var uc) ? uc : 0,
                NewCompetitions = compCounts.TryGetValue(i, out var cc) ? cc : 0
            });
        }
        return trend;
    }

    private static Dictionary<int, int> BuildCountLookupByWeek(
        DateTime firstWeekStartUtc, IReadOnlyCollection<DateTime> timestamps)
    {
        return timestamps
            .Select(x => (int)((x - firstWeekStartUtc).TotalDays / 7))
            .Where(x => x >= 0 && x < 12)
            .GroupBy(x => x)
            .ToDictionary(g => g.Key, g => g.Count());
    }
}
