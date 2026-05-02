using licos_be.DTOs.Auth;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly ITeamService _teamService;
    private readonly IProfileService _profileService;
    private readonly LicosDbContext _db;

    public UserController(ITeamService teamService, IProfileService profileService, LicosDbContext db)
    {
        _teamService = teamService;
        _profileService = profileService;
        _db = db;
    }

    // Temporary hardcoded UserId for demonstration/testing since Auth is not fully implemented here
    private Guid CurrentUserId => Guid.Parse("62748B75-B60B-4B5D-A962-60B05E95B00A");

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] Guid competitionId, [FromQuery] string q)
    {
        var results = await _teamService.SearchUsersToInviteAsync(CurrentUserId, competitionId, q);
        return Ok(results);
    }

    [HttpGet("me/invites")]
    public async Task<IActionResult> GetMyInvites()
    {
        var invites = await _teamService.GetMyPendingInvitesAsync(CurrentUserId);
        return Ok(invites);
    }

    // ───────── Profile ─────────

    [HttpGet("profile")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProfile([FromQuery] Guid? id)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (id == null)
        {
            if (userIdClaim == null)
                return Unauthorized(new { message = "Bạn phải đăng nhập để xem hồ sơ của chính mình." });
                
            if (!Guid.TryParse(userIdClaim, out var currentUserId))
                return Unauthorized(new { message = "Mã xác thực không hợp lệ." });
            
            id = currentUserId;
        }

        var targetId = id.Value;

        try
        {
            var profile = await _profileService.GetProfileAsync(targetId);
            
            // Privacy check: If the caller is not the owner, hide contact info if not public
            var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUserRoles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
            
            bool isOwner = targetId.ToString() == currentUserIdStr;
            bool isPrivileged = currentUserRoles.Contains("ADMIN") || currentUserRoles.Contains("ORGANIZER");
            
            // If not the owner and not a privileged role, sanitize private contact info
            if (!isOwner && !isPrivileged && !profile.IsContactPublic)
            {
                profile = profile with { Email = null!, Contact = null };
            }
            
            return Ok(profile);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Mã xác thực không hợp lệ." });

        try
        {
            var profile = await _profileService.UpdateProfileAsync(userId, dto);
            return Ok(profile);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("profile/background")]
    [Authorize]
    public async Task<IActionResult> UploadBackground(IFormFile file)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Mã xác thực không hợp lệ." });

        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Không có tệp tin nào được tải lên." });

        try
        {
            var url = await _profileService.UploadBackgroundAsync(userId, file);
            return Ok(new { BackgroundUrl = url });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Đã xảy ra lỗi khi tải tệp lên.", details = ex.Message });
        }
    }


        // ───────── All Members (public list) ─────────

        /// <summary>
        /// GET /api/user/all-members?search=...&fromDate=...&toDate=...&page=1&pageSize=18
        /// Returns paginated users with online status based on active sessions.
        /// </summary>
        [HttpGet("all-members")]
        [Authorize]
        public async Task<IActionResult> AllMembers(
            [FromQuery] string? search,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 18)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 18;
            if (pageSize > 100) pageSize = 100;

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            _ = Guid.TryParse(userIdClaim, out var currentUserId);

            var query = _db.Users
                .Where(u => u.Status == "ACTIVE" && u.UserId != currentUserId)
                .AsQueryable();

            // Search by name or email
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(u =>
                    (u.FullName != null && u.FullName.ToLower().Contains(term)) ||
                    u.Email.ToLower().Contains(term));
            }

            // Filter by CreatedAt date range
            if (fromDate.HasValue)
            {
                query = query.Where(u => u.CreatedAt >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                // Include the entire "toDate" day
                var toDateEnd = toDate.Value.Date.AddDays(1);
                query = query.Where(u => u.CreatedAt < toDateEnd);
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var now = DateTime.UtcNow;
            var onlineThreshold = now.AddMinutes(-15);

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName,
                    u.Email,
                    u.AvatarUrl,
                    u.CreatedAt,
                    // A user is "online" if they have at least one session that is
                    // not revoked, not expired, AND was active within the last 15 minutes
                    IsOnline = u.Sessions.Any(s =>
                        s.RevokedAt == null && s.ExpiresAt > now
                        && s.LastSeenAt >= onlineThreshold)
                })
                .ToListAsync();

            return Ok(new
            {
                items = users,
                totalCount,
                totalPages,
                currentPage = page,
                pageSize
            });
        }
}
