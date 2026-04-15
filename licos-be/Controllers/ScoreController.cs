using licos_be.DTOs;
using licos_be.DTOs.Score;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ScoreController : ControllerBase
    {
        private readonly IScoreService _scoreService;
        private const string RoleOrganizer = "ORGANIZER";
        private const string RoleMember = "MEMBER";

        public ScoreController(IScoreService scoreService)
        {
            _scoreService = scoreService;
        }

        //GET: api/score/{submissionId}
        [HttpGet("{submissionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetScore(Guid submissionId)
        {
            var judgeId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var result = await _scoreService.GetScorePage(submissionId, judgeId);

            return Ok(result);
        }

        // GET: api/score/submission/{submissionId}/judges
        [HttpGet("submission/{submissionId}/judges")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GetJudgeStatus(Guid submissionId)
        {
            var competitionId = await _scoreService.GetCompetitionIdBySubmission(submissionId);
            var data = await _scoreService.GetJudgeGradingStatus(submissionId);
            return Ok(data);
        }

        // POST: api/score/{submissionId}
        [HttpPost("{submissionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> GradeSubmission(
        Guid submissionId,
        [FromBody] ScoreRequestDto request)
        {
            try
            {
                var judgeId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
                var result = await _scoreService.GradeSubmission(submissionId, judgeId, request);
                return Ok(new { message = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        // PUT: api/score/{submissionId}
        [HttpPut("{submissionId}")]
        [Authorize(Roles = RoleOrganizer)]
        public async Task<IActionResult> UpdateScore(Guid submissionId, [FromBody] ScoreRequestDto request)
        {          
            try
            {
                var judgeId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

                var result = await _scoreService.UpdateScoreAsync(submissionId, judgeId, request);
                return Ok(new { message = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        //UC-53: View My Competition Score Detail
        // GET: api/score/me
        [HttpGet("me")]
        [Authorize]
        public IActionResult GetMe()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Ok(new { userId });
        }

        // GET: api/score/my-competitions
        [HttpGet("my-competitions")]
        [Authorize]
        public async Task<IActionResult> GetMyCompetitions([FromQuery] Guid? userId = null)
        {
            var targetUserId = userId ?? Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var result = await _scoreService.GetMyCompetitions(targetUserId);

            return Ok(result);
        }

        // GET: api/score/my-competitions/{competitionId}
        [HttpGet("my-competitions/{competitionId}")]
        [Authorize]
        public async Task<IActionResult> GetMyCompetitionScore(Guid competitionId, [FromQuery] Guid? userId = null)
        {
            var targetUserId = userId ?? Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var result = await _scoreService.GetMyCompetitionScore(competitionId, targetUserId);

            if (result == null)
                return NotFound("Bạn không có bài nộp nào trong cuộc thi này");

            return Ok(result);
        }
    }
}
