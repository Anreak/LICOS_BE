using ClosedXML.Excel;
using licos_be.DTOs.Admin;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADMIN")]
public class AdminController : ControllerBase
{
    private readonly LicosDbContext _db;
    private readonly IAdminCompetitionStatusDemoService _adminCompetitionStatusDemoService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        LicosDbContext db,
        IAdminCompetitionStatusDemoService adminCompetitionStatusDemoService,
        INotificationService notificationService,
        ILogger<AdminController> logger)
    {
        _db = db;
        _adminCompetitionStatusDemoService = adminCompetitionStatusDemoService;
        _notificationService = notificationService;
        _logger = logger;
    }

    // POST /api/admin/whitelist
    [HttpPost("whitelist")]
    public async Task<IActionResult> AddWhitelist([FromBody] WhitelistEmailsDto dto)
    {
        if (dto?.Emails == null || dto.Emails.Count == 0)
            return BadRequest(new { message = "Danh sách email trống." });

        var emails = dto.Emails
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        var invalid = emails.Where(e => !IsValidEmail(e)).ToList();
        if (invalid.Count > 0)
            return BadRequest(new { message = "Email không hợp lệ.", invalid });

        var existing = await _db.Users
            .Where(u => emails.Contains(u.Email.ToLower()))
            .ToListAsync();

        var existingSet = existing.Select(u => u.Email.Trim().ToLowerInvariant()).ToHashSet();

        // Ensure MEMBER role exists
        var memberRole = await GetOrCreateMemberRoleAsync();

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

            var userId = Guid.NewGuid();

            _db.Users.Add(new User
            {
                UserId = userId,
                Email = email,
                FullName = email,
                AvatarUrl = null,
                Status = "ACTIVE",
                CreatedAt = now,
                GoogleSub = null,
            });

            _db.UserSystemRoles.Add(new UserSystemRole
            {
                UserSystemRoleId = Guid.NewGuid(),
                UserId = userId,
                RoleId = memberRole.RoleId,
                GrantedAt = now,
                IsActive = true,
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

    // GET /api/admin/pending-users?page=1&pageSize=10
    [HttpGet("pending-users")]
    public async Task<IActionResult> PendingUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        var query = _db.Users.Where(u => u.Status == "PENDING");

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.UserId,
                u.Email,
                u.FullName,
                u.GoogleSub,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(new { items, totalCount, totalPages, currentPage = page, pageSize });
    }

    // GET /api/admin/dashboard-stats
    [HttpGet("dashboard-stats")]
    public async Task<ActionResult<AdminDashboardStatsResponseDto>> GetDashboardStatsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var generatedAtUtc = DateTime.UtcNow;
            var currentWeekStartUtc = StartOfUtcWeek(generatedAtUtc);
            var firstWeekStartUtc = currentWeekStartUtc.AddDays(-7 * 11);
            var trendWindowEndUtcExclusive = currentWeekStartUtc.AddDays(7);

            var totalUsers = await _db.Users.AsNoTracking().CountAsync(cancellationToken);
            var activeUsers = await _db.Users.AsNoTracking().CountAsync(x => x.Status == "ACTIVE", cancellationToken);
            var pendingUsers = await _db.Users.AsNoTracking().CountAsync(x => x.Status == "PENDING", cancellationToken);
            var prohibitedUsers = await _db.Users.AsNoTracking().CountAsync(x => x.Status == "PROHIBITED", cancellationToken);
            var totalCompetitions = await _db.Competitions.AsNoTracking().CountAsync(cancellationToken);
            var totalSubmissions = await _db.Submissions.AsNoTracking().CountAsync(cancellationToken);
            var openAppeals = await _db.AppealCases
                .AsNoTracking()
                .CountAsync(x => x.StatusCode == "OPEN" || x.StatusCode == "UNDER_REVIEW", cancellationToken);
            var pendingMentorReviews = await _db.Competitions
                .AsNoTracking()
                .CountAsync(x => x.MentorReviewStatusCode == "PENDING", cancellationToken);

            var userStatusBreakdown = await _db.Users
                .AsNoTracking()
                .GroupBy(x => x.Status)
                .Select(group => new AdminDashboardStatusCountDto
                {
                    Status = string.IsNullOrWhiteSpace(group.Key) ? "UNKNOWN" : group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Status)
                .ToListAsync(cancellationToken);

            var competitionStatusBreakdown = await _db.Competitions
                .AsNoTracking()
                .GroupBy(x => x.StatusCode)
                .Select(group => new AdminDashboardStatusCountDto
                {
                    Status = string.IsNullOrWhiteSpace(group.Key) ? "UNKNOWN" : group.Key,
                    Count = group.Count()
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Status)
                .ToListAsync(cancellationToken);

            var userTrendRaw = await _db.Users
                .AsNoTracking()
                .Where(x => x.CreatedAt >= firstWeekStartUtc && x.CreatedAt < trendWindowEndUtcExclusive)
                .Select(x => x.CreatedAt)
                .ToListAsync(cancellationToken);

            var competitionTrendRaw = await _db.Competitions
                .AsNoTracking()
                .Where(x => x.CreatedAt >= firstWeekStartUtc && x.CreatedAt < trendWindowEndUtcExclusive)
                .Select(x => x.CreatedAt)
                .ToListAsync(cancellationToken);

            var topCompetitions = await _db.Competitions
                .AsNoTracking()
                .Select(x => new AdminDashboardTopCompetitionDto
                {
                    CompetitionId = x.CompetitionId,
                    CompetitionCode = x.CompetitionCode,
                    Title = x.Title,
                    StatusCode = x.StatusCode,
                    SubmissionCount = x.Submissions.Count,
                    ParticipantCount = x.CompetitionParticipants.Count
                })
                .OrderByDescending(x => x.SubmissionCount)
                .ThenBy(x => x.CompetitionCode)
                .Take(10)
                .ToListAsync(cancellationToken);

            var weeklyTrend = BuildWeeklyTrend(
                firstWeekStartUtc,
                userTrendRaw,
                competitionTrendRaw);

            var response = new AdminDashboardStatsResponseDto
            {
                GeneratedAtUtc = generatedAtUtc,
                Summary = new AdminDashboardSummaryDto
                {
                    TotalUsers = totalUsers,
                    ActiveUsers = activeUsers,
                    PendingUsers = pendingUsers,
                    ProhibitedUsers = prohibitedUsers,
                    TotalCompetitions = totalCompetitions,
                    TotalSubmissions = totalSubmissions,
                    OpenAppeals = openAppeals,
                    PendingMentorReviews = pendingMentorReviews
                },
                UserStatusBreakdown = userStatusBreakdown,
                CompetitionStatusBreakdown = competitionStatusBreakdown,
                WeeklyTrend = weeklyTrend,
                TopCompetitions = topCompetitions
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to aggregate admin dashboard stats.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                message = "Không thể tải thống kê bảng điều khiển quản trị ngay lúc này."
            });
        }
    }

    // GET /api/admin/competition-status-demo/competitions?search=...&status=...
    [HttpGet("competition-status-demo/competitions")]
    public async Task<ActionResult<AdminCompetitionStatusDemoListResponseDto>> GetCompetitionStatusDemoCompetitionsAsync(
        [FromQuery] string? search,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var response = await _adminCompetitionStatusDemoService.GetDemoCompetitionsAsync(
            search,
            status,
            cancellationToken);
        return Ok(response);
    }

    // POST /api/admin/competition-status-demo/{competitionId}/advance
    [HttpPost("competition-status-demo/{competitionId:guid}/advance")]
    public async Task<ActionResult<AdminCompetitionStatusAdvanceResponseDto>> AdvanceCompetitionStatusForDemoAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized(new { message = "Người dùng chưa xác thực." });
        }

        try
        {
            var response = await _adminCompetitionStatusDemoService.AdvanceCompetitionToNextAutoStatusAsync(
                competitionId,
                currentUserId,
                cancellationToken);
            return Ok(response);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleCompetitionServiceException(ex);
        }
    }

    // POST /api/admin/users/{id}/approve
    [HttpPost("users/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng." });

        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        user.Status = "ACTIVE";

        _db.UserAccessAudits.Add(new UserAccessAudit
        {
            UserAccessAuditId = Guid.NewGuid(),
            UserId = id,
            Action = "APPROVED",
            ActionAt = DateTime.UtcNow,
            ActionByUserId = adminId
        });

        await _db.SaveChangesAsync();

        // UC-46
        await _notificationService.NotifyUserAccessApprovedAsync(user);

        return Ok(new { message = "Đã phê duyệt (ACTIVE)." });
    }

    // POST /api/admin/users/{id}/reject
    [HttpPost("users/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng." });

        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        user.Status = "REJECTED";

        _db.UserAccessAudits.Add(new UserAccessAudit
        {
            UserAccessAuditId = Guid.NewGuid(),
            UserId = id,
            Action = "REJECTED",
            ActionAt = DateTime.UtcNow,
            ActionByUserId = adminId
        });

        await _db.SaveChangesAsync();

        return Ok(new { message = "Đã từ chối." });
    }

    // GET /api/admin/approval-history?email=...&dateFrom=...&dateTo=...&action=...&page=1&pageSize=10
    [HttpGet("approval-history")]
    public async Task<IActionResult> ApprovalHistory(
        [FromQuery] string? email = null,
        [FromQuery] DateTime? dateFrom = null,
        [FromQuery] DateTime? dateTo = null,
        [FromQuery] string? action = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        IQueryable<UserAccessAudit> query = _db.UserAccessAudits
            .Include(a => a.User)
            .Include(a => a.ActionByUser);

        // Filter by email
        if (!string.IsNullOrWhiteSpace(email))
        {
            var e = email.Trim().ToLower();
            query = query.Where(a => a.User.Email.ToLower().Contains(e));
        }

        // Filter by action date range
        if (dateFrom.HasValue)
            query = query.Where(a => a.ActionAt >= dateFrom.Value);
        if (dateTo.HasValue)
        {
            var endOfDay = dateTo.Value.Date.AddDays(1);
            query = query.Where(a => a.ActionAt < endOfDay);
        }

        // Filter by action type (APPROVED / REJECTED)
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action == action.ToUpper());

        var ordered = query.OrderByDescending(a => a.ActionAt);

        var totalCount = await ordered.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.UserAccessAuditId,
                UserEmail = a.User.Email,
                a.Action,
                a.ActionAt,
                UserCreatedAt = a.User.CreatedAt,
                ActionByAdminEmail = a.ActionByUser.Email
            })
            .ToListAsync();

        return Ok(new { items, totalCount, totalPages, currentPage = page, pageSize });
    }

    // GET /api/admin/all-users?page=1&pageSize=10&search=...&dateFrom=...&dateTo=...&role=...&status=...
    [HttpGet("all-users")]
    public async Task<IActionResult> AllUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] DateTime? dateFrom = null,
        [FromQuery] DateTime? dateTo = null,
        [FromQuery] string? role = null,
        [FromQuery] string? status = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        IQueryable<User> query = _db.Users;

        // Filter by search (name or email)
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => (u.FullName != null && u.FullName.ToLower().Contains(s))
                                     || u.Email.ToLower().Contains(s));
        }

        // Filter by date range
        if (dateFrom.HasValue)
            query = query.Where(u => u.CreatedAt >= dateFrom.Value);
        if (dateTo.HasValue)
        {
            var endOfDay = dateTo.Value.Date.AddDays(1);
            query = query.Where(u => u.CreatedAt < endOfDay);
        }

        // Filter by status
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(u => u.Status == status.ToUpper());

        // Filter by role
        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.UserSystemRoleUsers.Any(ur => ur.IsActive && ur.Role.RoleCode == role.ToUpper()));

        var ordered = query.OrderByDescending(u => u.CreatedAt);

        var totalCount = await ordered.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var users = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.UserId,
                u.Email,
                u.FullName,
                u.Status,
                u.CreatedAt,
                Roles = u.UserSystemRoleUsers
                    .Where(ur => ur.IsActive)
                    .Select(ur => ur.Role.RoleCode)
                    .ToList()
            })
            .ToListAsync();

        return Ok(new { items = users, totalCount, totalPages, currentPage = page, pageSize });
    }

    // POST /api/admin/users/{id}/set-status
    [HttpPost("users/{id:guid}/set-status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusDto dto)
    {
        var allowed = new[] { "REJECTED", "PROHIBITED", "ACTIVE", "PENDING" };
        if (dto == null || !allowed.Contains(dto.Status?.ToUpperInvariant()))
            return BadRequest(new { message = "Trạng thái phải là 'REJECTED', 'PROHIBITED', 'ACTIVE', hoặc 'PENDING'." });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng." });

        var newStatus = dto.Status!.ToUpperInvariant();

        // If target user is ADMIN and new status is not ACTIVE,
        // ensure at least 1 other ACTIVE admin remains in the system
        if (newStatus != "ACTIVE")
        {
            var isAdmin = await _db.UserSystemRoles
                .AnyAsync(ur => ur.UserId == id && ur.IsActive && ur.Role.RoleCode == "ADMIN");

            if (isAdmin)
            {
                var activeAdminCount = await _db.UserSystemRoles
                    .CountAsync(ur => ur.IsActive
                        && ur.Role.RoleCode == "ADMIN"
                        && ur.User.Status == "ACTIVE");

                if (activeAdminCount <= 1)
                    return StatusCode(403, new { message = "Không thể thay đổi trạng thái. Phải có ít nhất một ADMIN duy trì trạng thái ACTIVE trong hệ thống." });
            }
        }

        user.Status = newStatus;
        await _db.SaveChangesAsync();

        return Ok(new { message = $"Trạng thái đã được thay đổi thành {user.Status}." });
    }

    // POST /api/admin/users/{id}/set-roles
    [HttpPost("users/{id:guid}/set-roles")]
    public async Task<IActionResult> SetRoles(Guid id, [FromBody] SetRolesDto dto)
    {
        var validRoles = new[] { "ADMIN", "ORGANIZER", "MENTOR", "MEMBER" };

        if (dto?.Roles == null || dto.Roles.Count == 0)
            return BadRequest(new { message = "Người dùng phải có ít nhất 1 vai trò." });

        var normalized = dto.Roles
            .Select(r => r.Trim().ToUpperInvariant())
            .Where(r => validRoles.Contains(r))
            .Distinct()
            .ToList();

        if (normalized.Count == 0)
            return BadRequest(new { message = "Không có vai trò hợp lệ nào được cung cấp. Các vai trò hợp lệ: ADMIN, ORGANIZER, MENTOR, MEMBER." });

        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng." });

        // Safety: if removing ADMIN role, ensure at least 1 other active admin remains
        var currentRoles = await _db.UserSystemRoles
            .Where(ur => ur.UserId == id && ur.IsActive)
            .Include(ur => ur.Role)
            .ToListAsync();

        var hadAdmin = currentRoles.Any(ur => ur.Role.RoleCode == "ADMIN");
        var willHaveAdmin = normalized.Contains("ADMIN");

        if (hadAdmin && !willHaveAdmin)
        {
            var activeAdminCount = await _db.UserSystemRoles
                .CountAsync(ur => ur.IsActive
                    && ur.Role.RoleCode == "ADMIN"
                    && ur.User.Status == "ACTIVE");

            if (activeAdminCount <= 1 && user.Status == "ACTIVE")
                return StatusCode(403, new { message = "Không thể xóa vai trò ADMIN. Phải có ít nhất một ADMIN duy trì trạng thái ACTIVE trong hệ thống." });
        }

        // Get or create all needed roles
        var roleMap = await GetOrCreateRolesAsync(normalized);

        // Deactivate roles that are no longer assigned
        foreach (var ur in currentRoles)
        {
            if (!normalized.Contains(ur.Role.RoleCode))
                ur.IsActive = false;
        }

        // Add or reactivate roles
        var existingUserRoles = await _db.UserSystemRoles
            .Where(ur => ur.UserId == id)
            .Include(ur => ur.Role)
            .ToListAsync();

        foreach (var roleCode in normalized)
        {
            var existing = existingUserRoles.FirstOrDefault(ur => ur.Role.RoleCode == roleCode);
            if (existing != null)
            {
                existing.IsActive = true;
            }
            else
            {
                _db.UserSystemRoles.Add(new UserSystemRole
                {
                    UserSystemRoleId = Guid.NewGuid(),
                    UserId = id,
                    RoleId = roleMap[roleCode].RoleId,
                    GrantedAt = DateTime.UtcNow,
                    IsActive = true,
                });
            }
        }

        await _db.SaveChangesAsync();

        return Ok(new { message = "Đã cập nhật vai trò.", roles = normalized });
    }

    // POST /api/admin/import-users  (multipart/form-data)
    [HttpPost("import-users")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportUsers([FromForm] ImportUsersFormDto req)
    {
        if (req.File == null || req.File.Length == 0)
            return BadRequest(new { message = "Tệp trống." });

        var defaultRole = NormalizeRole(req.DefaultRole);

        List<(string email, string role)> rows;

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
            return BadRequest(new { message = "Chỉ hỗ trợ tệp .csv hoặc .xlsx." });
        }

        if (rows.Count == 0)
            return BadRequest(new { message = "Không tìm thấy hàng hợp lệ. Các cột bắt buộc: Email, Role (vai trò không bắt buộc)." });

        var emails = rows.Select(r => r.email).Distinct().ToList();

        var existing = await _db.Users
            .Where(u => emails.Contains(u.Email.ToLower()))
            .ToListAsync();

        var existingMap = existing.ToDictionary(
            u => u.Email.Trim().ToLowerInvariant(),
            u => u
        );

        // Pre-load all referenced role codes
        var roleCodes = rows.Select(r => r.role).Distinct().ToList();
        var roleMap = await GetOrCreateRolesAsync(roleCodes);

        var now = DateTime.UtcNow;
        int created = 0, updated = 0;

        foreach (var (email, role) in rows)
        {
            if (existingMap.TryGetValue(email, out var u))
            {
                // Update existing user: set status to ACTIVE, update role
                u.Status = "ACTIVE";

                // Ensure user has this role
                var hasRole = await _db.UserSystemRoles
                    .AnyAsync(ur => ur.UserId == u.UserId && ur.RoleId == roleMap[role].RoleId && ur.IsActive);

                if (!hasRole && roleMap.ContainsKey(role))
                {
                    _db.UserSystemRoles.Add(new UserSystemRole
                    {
                        UserSystemRoleId = Guid.NewGuid(),
                        UserId = u.UserId,
                        RoleId = roleMap[role].RoleId,
                        GrantedAt = now,
                        IsActive = true,
                    });
                }

                updated++;
            }
            else
            {
                var userId = Guid.NewGuid();

                _db.Users.Add(new User
                {
                    UserId = userId,
                    Email = email,
                    FullName = email,
                    AvatarUrl = null,
                    Status = "ACTIVE",
                    CreatedAt = now,
                    GoogleSub = null,
                });

                if (roleMap.ContainsKey(role))
                {
                    _db.UserSystemRoles.Add(new UserSystemRole
                    {
                        UserSystemRoleId = Guid.NewGuid(),
                        UserId = userId,
                        RoleId = roleMap[role].RoleId,
                        GrantedAt = now,
                        IsActive = true,
                    });
                }

                created++;
            }
        }

        await _db.SaveChangesAsync();

        return Ok(new { totalRows = rows.Count, created, updated });
    }

    // ───────── Helpers ─────────

    private static bool IsValidEmail(string email)
    {
        try { _ = new MailAddress(email); return true; }
        catch { return false; }
    }

    private static string NormalizeEmail(string email)
        => email.Trim().ToLowerInvariant();

    private static string NormalizeRole(string? role)
    {
        role = (role ?? "").Trim();
        if (string.IsNullOrWhiteSpace(role)) return "MEMBER";

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["member"] = "MEMBER",
            ["teamleader"] = "TEAMLEADER",
            ["organizer"] = "ORGANIZER",
            ["mentor"] = "MENTOR",
            ["admin"] = "ADMIN"
        };

        return map.TryGetValue(role, out var normalized) ? normalized : "MEMBER";
    }

    private async Task<SystemRole> GetOrCreateMemberRoleAsync()
    {
        var role = await _db.SystemRoles.FirstOrDefaultAsync(r => r.RoleCode == "MEMBER");
        if (role != null) return role;

        role = new SystemRole
        {
            RoleId = Guid.NewGuid(),
            RoleCode = "MEMBER",
            RoleName = "Member",
            IsAssignable = true,
            CreatedAt = DateTime.UtcNow,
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
                    RoleId = Guid.NewGuid(),
                    RoleCode = code,
                    RoleName = code.Substring(0, 1).ToUpper() + code.Substring(1).ToLower(),
                    IsAssignable = true,
                    CreatedAt = DateTime.UtcNow,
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
        while (!reader.EndOfStream)
            lines.Add(reader.ReadLine() ?? "");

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

    private ActionResult HandleCompetitionServiceException(CompetitionServiceException ex)
    {
        return ex.StatusCode switch
        {
            StatusCodes.Status400BadRequest => BadRequest(new { message = ex.Message }),
            StatusCodes.Status403Forbidden => Forbid(),
            StatusCodes.Status404NotFound => NotFound(new { message = ex.Message }),
            StatusCodes.Status409Conflict => Conflict(new { message = ex.Message }),
            _ => StatusCode(ex.StatusCode, new { message = ex.Message })
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdClaim, out userId);
    }

    private static DateTime StartOfUtcWeek(DateTime valueUtc)
    {
        var utcDate = valueUtc.Date;
        var delta = ((int)utcDate.DayOfWeek + 6) % 7; // Monday = 0
        return utcDate.AddDays(-delta);
    }

    private static IReadOnlyCollection<AdminDashboardWeeklyTrendDto> BuildWeeklyTrend(
        DateTime firstWeekStartUtc,
        IReadOnlyCollection<DateTime> userCreatedAts,
        IReadOnlyCollection<DateTime> competitionCreatedAts)
    {
        var userCountsByWeek = BuildCountLookupByWeek(firstWeekStartUtc, userCreatedAts);
        var competitionCountsByWeek = BuildCountLookupByWeek(firstWeekStartUtc, competitionCreatedAts);

        var trend = new List<AdminDashboardWeeklyTrendDto>(capacity: 12);
        for (var weekIndex = 0; weekIndex < 12; weekIndex++)
        {
            var weekStartUtc = firstWeekStartUtc.AddDays(weekIndex * 7);
            trend.Add(new AdminDashboardWeeklyTrendDto
            {
                WeekStartUtc = weekStartUtc,
                WeekEndUtc = weekStartUtc.AddDays(7),
                NewUsers = userCountsByWeek.TryGetValue(weekIndex, out var userCount) ? userCount : 0,
                NewCompetitions = competitionCountsByWeek.TryGetValue(weekIndex, out var competitionCount) ? competitionCount : 0
            });
        }

        return trend;
    }

    private static Dictionary<int, int> BuildCountLookupByWeek(
        DateTime firstWeekStartUtc,
        IReadOnlyCollection<DateTime> timestamps)
    {
        return timestamps
            .Select(x => (int)((x - firstWeekStartUtc).TotalDays / 7))
            .Where(x => x >= 0 && x < 12)
            .GroupBy(x => x)
            .ToDictionary(group => group.Key, group => group.Count());
    }
}
