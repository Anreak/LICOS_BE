using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FinalizeController : ControllerBase
    {
        private readonly IFinalizeCompetitionService _finalizeCompetitionService;
        private readonly ILogger<FinalizeController> _logger;

        private const string RoleOrganizer = "ORGANIZER";

        public FinalizeController(
            IFinalizeCompetitionService finalizeCompetitionService,
            ILogger<FinalizeController> logger)
        {
            _finalizeCompetitionService = finalizeCompetitionService;
            _logger = logger;
        }

        [HttpGet("finalize-preview/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetFinalizePreview(Guid competitionId)
        {
            var result = await _finalizeCompetitionService.GetFinalizePreview(competitionId);
            return Ok(result);
        }

        /// UC-39: Finalize competition 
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

            await _finalizeCompetitionService.FinalizeCompetitionAsync(competitionId, userId);

            return Ok(new
            {
                message = "Competition finalized successfully",
                competitionId,
                finalizedBy = userId,
                finalizedAt = DateTime.UtcNow
            });
        }

        [HttpGet("leaderboard-preview/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetPreview(Guid competitionId, [FromQuery] string? search)
        {
            var result = await _finalizeCompetitionService.GetLeaderboardPreview(competitionId, search);
            return Ok(result);
        }

        /// UC-52: Publish Competition Result
        [HttpPost("competition/{competitionId}/publish")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> PublishResults(Guid competitionId)
        {
            if (competitionId == Guid.Empty)
                return BadRequest(new { message = "Invalid competitionId" });

            var userId = GetCurrentUserId();

            if (userId == Guid.Empty)
                return Unauthorized(new { message = "User not authenticated" });

            await _finalizeCompetitionService.PublishResultsAsync(competitionId, userId);

            return Ok(new
            {
                message = "Competition results published successfully",
                competitionId,
                publishedBy = userId,
                publishedAt = DateTime.UtcNow
            });
        }

        [HttpGet("competition/{competitionId}/leaderboard")]
        public async Task<IActionResult> GetPublicLeaderboard(Guid competitionId, [FromQuery] string? search)
        {
            if (competitionId == Guid.Empty)
                return BadRequest(new { message = "Invalid competitionId" });

            var result = await _finalizeCompetitionService
                .GetPublicLeaderboardAsync(competitionId, search);

            return Ok(result);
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
