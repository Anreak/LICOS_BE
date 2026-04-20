using licos_be.Interfaces.IServices;
using licos_be.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PublishResultController : ControllerBase
    {
        private readonly IPublishResultService _publishResultService;
        private readonly ILogger<PublishResultController> _logger;

        private const string RoleOrganizer = "ORGANIZER";

        public PublishResultController(
            IPublishResultService publishResultService,
            ILogger<PublishResultController> logger)
        {
            _publishResultService = publishResultService;
            _logger = logger;
        }

        // UC-52: Publish Competition Result
        // POST /api/publishresult/competition/{competitionId}/publish
        [HttpPost("competition/{competitionId}/publish")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> PublishResults(Guid competitionId)
        {
            if (competitionId == Guid.Empty)
                return BadRequest(new { message = "Invalid competitionId" });

            var userId = GetCurrentUserId();

            if (userId == Guid.Empty)
                return Unauthorized(new { message = "User not authenticated" });

            await _publishResultService.PublishResultsAsync(competitionId, userId);

            return Ok(new
            {
                message = "Competition results published successfully",
                competitionId,
                publishedBy = userId,
                publishedAt = DateTime.UtcNow
            });
        }

        //GET /api/publishresult/competition/{competitionId}/leaderboard?search={search}&page={page}&pageSize={pageSize}
        [HttpGet("competition/{competitionId}/leaderboard")]
        public async Task<IActionResult> GetPublicLeaderboard(Guid competitionId, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            try
            {
                    if (competitionId == Guid.Empty)
                    return BadRequest(new { message = "Invalid competitionId" });

                var result = await _publishResultService
                    .GetPublicLeaderboardAsync(competitionId, search, page, pageSize);

                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    error = true,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    error = true,
                    message = ex.Message
                });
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
