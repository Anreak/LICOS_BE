using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ScoreFinalizationController : ControllerBase
    {
        private readonly IScoreFinalizationService _scoreFinalizationService;
        private readonly ILogger<ScoreFinalizationController> _logger;

        private const string RoleOrganizer = "ORGANIZER";

        public ScoreFinalizationController (
            IScoreFinalizationService scoreFinalizationService,
            ILogger<ScoreFinalizationController> logger)
        {
            _scoreFinalizationService = scoreFinalizationService;
            _logger = logger;
        }

        //GET /api/scorefinalization/finalize-preview/{competitionId}
        [HttpGet("finalize-preview/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetFinalizePreview(Guid competitionId)
        {
            var result = await _scoreFinalizationService.GetFinalizePreviewAsync(competitionId);
            return Ok(result);
        }

        /// UC-55: Finalize Score and Rank 
        // POST /api/scorefinalization/competition/{competitionId}
        [HttpPost("competition/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> FinalizeCompetition(Guid competitionId)
        {
            if (competitionId == Guid.Empty)
            {
                return BadRequest(new { message = "Invalid competitionId" });
            }

            var userId = GetCurrentUserId();

            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "User not authenticated" });
            }

            await _scoreFinalizationService.FinalizeScoreAndRankAsync(competitionId, userId);

            return Ok(new
            {
                message = "Competition finalized successfully",
                competitionId,
                finalizedBy = userId,
                finalizedAt = DateTime.UtcNow
            });
        }

        // GET /api/scorefinalization/leaderboard-preview/{competitionId}?search={search}
        [HttpGet("leaderboard-preview/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetPreview(Guid competitionId, [FromQuery] string? search)
        {
            var result = await _scoreFinalizationService.GetLeaderboardPreviewAsync(competitionId, search);
            return Ok(result);
        }

        [HttpGet("submission-score/{submissionId}")]
        public async Task<IActionResult> GetSubmissionScore(Guid submissionId)
        {
            try
            {
                var result = await _scoreFinalizationService.GetSubmissionDetailScore(submissionId);

                if (result == null)
                    return NotFound();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting submission score");
                return StatusCode(500, ex.Message);
            }
        }
        private Guid GetCurrentUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(claim))
                return Guid.Empty;

            return Guid.Parse(claim);
        }
    }
}
