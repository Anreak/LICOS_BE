using licos_be.Interfaces.IRepositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubmissionController : ControllerBase
    {
        private readonly ISubmissionRepository _submissionRepository;

        public SubmissionController(ISubmissionRepository submissionRepository)
        {
            _submissionRepository = submissionRepository;
        }

        [HttpGet("competition/{competitionId}")]
        public async Task<IActionResult> GetSubmissionList(Guid competitionId)
        {
            var result = await _submissionRepository.GetSubmissionList(competitionId);

            return Ok(result);
        }

        [HttpGet("{submissionId}")]
        public async Task<IActionResult> GetSubmissionDetail(Guid submissionId)
        {
            var result = await _submissionRepository.GetSubmissionDetail(submissionId);

            return Ok(result);
        }
    }
}
