using licos_be.DTOs;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
}
