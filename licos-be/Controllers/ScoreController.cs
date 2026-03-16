using licos_be.DTOs;
using licos_be.DTOs.Score;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ScoreController : ControllerBase
    {
        private readonly IScoreService _scoreService;

        public ScoreController(IScoreService scoreService)
        {
            _scoreService = scoreService;
        }


        [HttpPost("{submissionId}")]
        public async Task<IActionResult> GradeSubmission(
        Guid submissionId,
        [FromBody] ScoreRequestDto request)
        {
            var judgeId = Guid.Parse(User.FindFirst("UserId")!.Value);

            await _scoreService.GradeSubmission(submissionId, judgeId, request);

            return Ok("Graded successfully");
        }
    }
}
