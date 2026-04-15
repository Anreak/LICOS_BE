using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FinalizeCompetitionsController : ControllerBase
    {
        private readonly IFinalizeCompetitionService _finalizeCompetitionService;
        private readonly ILogger<FinalizeCompetitionsController> _logger;

        private const string RoleOrganizer = "ORGANIZER";

        public FinalizeCompetitionsController(
            IFinalizeCompetitionService finalizeCompetitionService,
            ILogger<FinalizeCompetitionsController> logger)
        {
            _finalizeCompetitionService = finalizeCompetitionService;
            _logger = logger;
        }

        //GET /api/finalizecompetitions/finalize-competition-preview/{competitionId}
        [HttpGet("finalize-competition-preview/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetFinalizeCompetitionPreview(Guid competitionId)
        {
            var result = await _finalizeCompetitionService.GetFinalizeCompetitionPreviewAsync(competitionId, GetCurrentUserId());
            return Ok(result);
        }

        /// UC-55: Finalize Score and Rank 
        // POST /api/finalizecompetitions/competition/{competitionId}
        [HttpPost("competition/{competitionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> FinalizeCompetition(Guid competitionId)
        {
            try
            {
                if (competitionId == Guid.Empty)
                {
                    return BadRequest(new { message = "ID cuộc thi không hợp lệ" });
                }

                var userId = GetCurrentUserId();

                if (userId == Guid.Empty)
                {
                    return Unauthorized(new { message = "Người dùng chưa xác thực" });
                }

                await _finalizeCompetitionService.FinalizeAsync(competitionId, userId);

                return Ok(new
                {
                    message = "Chốt kết quả cuộc thi thành công",
                    competitionId,
                    finalizedBy = userId,
                    finalizedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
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
