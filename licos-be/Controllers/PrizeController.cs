using licos_be.DTOs;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrizeController : ControllerBase
{
    private readonly IPrizeService _prizeService;

    public PrizeController(IPrizeService prizeService)
    {
        _prizeService = prizeService;
    }

    private Guid CurrentUserId
    {
        get
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                               ?? User.FindFirst("id")?.Value;
            if (Guid.TryParse(userIdString, out Guid userId))
                return userId;
            throw new UnauthorizedAccessException("Người dùng chưa xác thực.");
        }
    }

    [HttpGet("competition/{competitionId}")]
    [Authorize(Roles = "ORGANIZER,MENTOR,MEMBER")]
    public async Task<IActionResult> GetPrizes(Guid competitionId)
    {
        var prizes = await _prizeService.GetPrizesForCompetitionAsync(competitionId);
        return Ok(new BaseResponse<IEnumerable<PrizeDto>> { Success = true, Data = prizes });
    }

    [HttpPost]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> AddPrize([FromBody] CreatePrizeDto dto)
    {
        var result = await _prizeService.AddPrizeAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPut("{prizeId}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> UpdatePrize(Guid prizeId, [FromBody] UpdatePrizeDto dto)
    {
        var result = await _prizeService.UpdatePrizeAsync(prizeId, dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpDelete("{prizeId}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> DeletePrize(Guid prizeId)
    {
        var result = await _prizeService.DeletePrizeAsync(prizeId);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpGet("awards/{competitionId}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> GetPrizeAwards(Guid competitionId)
    {
        var awards = await _prizeService.GetPrizeAwardsForCompetitionAsync(competitionId);
        return Ok(new BaseResponse<IEnumerable<PrizeAwardDto>> { Success = true, Data = awards });
    }

    [HttpGet("participants/{competitionId}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> GetCompetitionParticipants(Guid competitionId)
    {
        var participants = await _prizeService.GetParticipantsFromOfficialScoreAsync(competitionId);
        return Ok(new BaseResponse<IEnumerable<ParticipantSubmissionDto>> { Success = true, Data = participants });
    }

    [HttpPost("awards/confirm")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> ConfirmAward([FromBody] ConfirmAwardDto dto)
    {
        dto.AwardedByUserId = CurrentUserId;
        var result = await _prizeService.ConfirmAwardAsync(dto);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPut("awards/{prizeAwardId}/media")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> UpdatePrizeAwardMedia(Guid prizeAwardId, [FromBody] UpdatePrizeAwardMediaDto dto)
    {
        var result = await _prizeService.UpdatePrizeAwardMediaAsync(prizeAwardId, dto.MediaId);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }
}
