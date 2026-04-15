using licos_be.DTOs.Appeal;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppealCaseController : ControllerBase
{
    private readonly IAppealCaseService _appealCaseService;

    public AppealCaseController(IAppealCaseService appealCaseService)
    {
        _appealCaseService = appealCaseService;
    }

    /// <summary>
    /// Submit a new appeal case for a competition score
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAppealCaseDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã token không hợp lệ." });

        try
        {
            var result = await _appealCaseService.CreateAppealAsync(userId.Value, dto);
            return CreatedAtAction(nameof(GetById), new { id = result.AppealCaseId }, result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get all my appeal cases for a specific competition
    /// </summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMyAppeals([FromQuery] Guid competitionId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã token không hợp lệ." });

        var result = await _appealCaseService.GetMyAppealsAsync(userId.Value, competitionId);
        return Ok(result);
    }

    /// <summary>
    /// Get detail of a specific appeal case
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã token không hợp lệ." });

        try
        {
            var result = await _appealCaseService.GetAppealByIdAsync(userId.Value, id);
            if (result == null)
                return NotFound(new { message = "Không tìm thấy trường hợp khiếu nại." });

            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    // ───────── Organizer Endpoints ─────────

    /// <summary>
    /// Get all appeal cases across all competitions owned by the organizer
    /// </summary>
    [HttpGet("organizer/all")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> GetAllForOrganizer()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã token không hợp lệ." });

        try
        {
            var result = await _appealCaseService.GetAllAppealsForOrganizerAsync(userId.Value);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get all appeal cases for a specific competition (Organizer only)
    /// </summary>
    [HttpGet("competition/{competitionId}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> GetByCompetition(Guid competitionId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã token không hợp lệ." });

        try
        {
            var result = await _appealCaseService.GetAppealsByCompetitionAsync(userId.Value, competitionId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Resolve an appeal case (Organizer only)
    /// </summary>
    [HttpPost("{id}/resolve")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] ResolveAppealCaseDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã token không hợp lệ." });

        try
        {
            var result = await _appealCaseService.ResolveAppealAsync(userId.Value, id, dto);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    // ───────── Helper ─────────
    private Guid? GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
