using licos_be.DTOs.Admin;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADMIN")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IAdminCompetitionStatusDemoService _adminCompetitionStatusDemoService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IAdminService adminService,
        IAdminCompetitionStatusDemoService adminCompetitionStatusDemoService,
        ILogger<AdminController> logger)
    {
        _adminService = adminService;
        _adminCompetitionStatusDemoService = adminCompetitionStatusDemoService;
        _logger = logger;
    }

    // POST /api/admin/whitelist
    [HttpPost("whitelist")]
    public async Task<IActionResult> AddWhitelist([FromBody] WhitelistEmailsDto dto)
    {
        if (dto?.Emails == null || dto.Emails.Count == 0)
            return BadRequest(new { message = "Danh sách email trống." });

        try
        {
            var result = await _adminService.AddWhitelistAsync(dto);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/admin/pending-users?page=1&pageSize=10
    [HttpGet("pending-users")]
    public async Task<IActionResult> PendingUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminService.GetPendingUsersAsync(page, pageSize);
        return Ok(result);
    }

    // GET /api/admin/dashboard-stats
    [HttpGet("dashboard-stats")]
    public async Task<ActionResult<AdminDashboardStatsResponseDto>> GetDashboardStatsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _adminService.GetDashboardStatsAsync(cancellationToken);
            return Ok(result);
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
            search, status, cancellationToken);
        return Ok(response);
    }

    // POST /api/admin/competition-status-demo/{competitionId}/advance
    [HttpPost("competition-status-demo/{competitionId:guid}/advance")]
    public async Task<ActionResult<AdminCompetitionStatusAdvanceResponseDto>> AdvanceCompetitionStatusForDemoAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return Unauthorized(new { message = "Người dùng chưa xác thực." });

        try
        {
            var response = await _adminCompetitionStatusDemoService.AdvanceCompetitionToNextAutoStatusAsync(
                competitionId, currentUserId, cancellationToken);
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
        try
        {
            var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _adminService.ApproveUserAsync(id, adminId);
            return Ok(new { message = "Đã phê duyệt (ACTIVE)." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // POST /api/admin/users/{id}/reject
    [HttpPost("users/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id)
    {
        try
        {
            var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _adminService.RejectUserAsync(id, adminId);
            return Ok(new { message = "Đã từ chối." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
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
        var result = await _adminService.GetApprovalHistoryAsync(email, dateFrom, dateTo, action, page, pageSize);
        return Ok(result);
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
        var result = await _adminService.GetAllUsersAsync(page, pageSize, search, dateFrom, dateTo, role, status);
        return Ok(result);
    }

    // POST /api/admin/users/{id}/set-status
    [HttpPost("users/{id:guid}/set-status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Status))
            return BadRequest(new { message = "Trạng thái phải là 'REJECTED', 'PROHIBITED', 'ACTIVE', hoặc 'PENDING'." });

        try
        {
            await _adminService.SetUserStatusAsync(id, dto.Status);
            return Ok(new { message = $"Trạng thái đã được thay đổi thành {dto.Status.ToUpperInvariant()}." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    // POST /api/admin/users/{id}/set-roles
    [HttpPost("users/{id:guid}/set-roles")]
    public async Task<IActionResult> SetRoles(Guid id, [FromBody] SetRolesDto dto)
    {
        if (dto?.Roles == null || dto.Roles.Count == 0)
            return BadRequest(new { message = "Người dùng phải có ít nhất 1 vai trò." });

        try
        {
            var normalized = await _adminService.SetUserRolesAsync(id, dto.Roles);
            return Ok(new { message = "Đã cập nhật vai trò.", roles = normalized });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    // POST /api/admin/import-users  (multipart/form-data)
    [HttpPost("import-users")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportUsers([FromForm] ImportUsersFormDto req)
    {
        if (req.File == null || req.File.Length == 0)
            return BadRequest(new { message = "Tệp trống." });

        try
        {
            var result = await _adminService.ImportUsersAsync(req.File, req.DefaultRole);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ───────── Private helpers ─────────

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
}
