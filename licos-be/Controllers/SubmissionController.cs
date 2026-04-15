using licos_be.DTOs.Submission;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

    [ApiController]
[Route("api/[controller]")]
[Authorize]
    public class SubmissionController : ControllerBase
    {

    private readonly ISubmissionRepository _submissionRepository;
    private readonly ISubmissionService _submissionService;

    public SubmissionController(ISubmissionService submissionService, ISubmissionRepository submissionRepository)
    {
        _submissionService = submissionService;
        _submissionRepository = submissionRepository;
    }

    [HttpGet("competition/{competitionId}")]
    public async Task<IActionResult> GetSubmissionList(Guid competitionId)
    {
        var userId = GetUserId();
        if (userId == null)
            return Unauthorized("Không tìm thấy người dùng");

        var result = await _submissionRepository.GetSubmissionList(competitionId, userId.Value);
        return Ok(result);
    }

    [HttpGet("team-role")]
    public async Task<IActionResult> GetTeamRole([FromQuery] Guid competitionId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Mã xác thực không hợp lệ." });

        try
        {
            var result = await _submissionService.GetUserTeamRoleAsync(userId.Value, competitionId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{submissionId}")]
    public async Task<IActionResult> GetSubmissionDetail(Guid submissionId)
    {
        var result = await _submissionRepository.GetSubmissionDetail(submissionId);
        return Ok(result);
    }

    /// <summary>
    /// Create a new submission (first time submitting for a competition)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubmissionDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        try
        {
            var result = await _submissionService.CreateSubmissionAsync(userId.Value, dto);
            return CreatedAtAction(nameof(GetMySubmission),
                new { competitionId = result.CompetitionId }, result);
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
    /// Update submission / submit a new version
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSubmissionDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        try
        {
            var result = await _submissionService.UpdateSubmissionAsync(userId.Value, id, dto);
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
    /// Get my submission for a specific competition
    /// </summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMySubmission([FromQuery] Guid competitionId)
        {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        var result = await _submissionService.GetMySubmissionAsync(userId.Value, competitionId);
        if (result == null)
            return NotFound(new { message = "Bạn vẫn chưa nộp bài cho cuộc thi này." });

            return Ok(result);
        }

    /// <summary>
    /// Get all versions of a submission
    /// </summary>
    [HttpGet("{id}/versions")]
    public async Task<IActionResult> GetVersions(Guid id)
        {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        try
        {
            var result = await _submissionService.GetSubmissionVersionsAsync(userId.Value, id);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    /// <summary>
    /// Get competition submissions for voting.
    /// </summary>
    [HttpGet("competition/{competitionId:guid}/voting-submissions")]
    public async Task<IActionResult> GetVotingSubmissions(Guid competitionId)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        try
        {
            var result = await _submissionService.GetVotingSubmissionsAsync(userId.Value, competitionId);
            return Ok(result);
        }
        catch (CompetitionServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Lỗi không xác định khi tải danh sách bài dự thi để bình chọn." });
        }
    }

    /// <summary>
    /// Like/vote (or unlike) a submission.
    /// </summary>
    [HttpPost("{id:guid}/vote")]
    public async Task<IActionResult> VoteSubmission(Guid id, [FromBody] VoteSubmissionRequestDto? dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Invalid token." });

        try
        {
            var result = await _submissionService.VoteSubmissionAsync(
                userId.Value,
                id,
                dto ?? new VoteSubmissionRequestDto());
            return Ok(result);
        }
        catch (CompetitionServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Lỗi không xác định khi bình chọn bài dự thi." });
        }
    }

    // ───────── Helper ─────────
    private Guid? GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
