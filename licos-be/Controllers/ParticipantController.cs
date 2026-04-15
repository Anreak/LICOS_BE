using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ParticipantController : ControllerBase
{
    private readonly IParticipantService _participantService;

    public ParticipantController(IParticipantService participantService)
    {
        _participantService = participantService;
    }

    private Guid CurrentUserId
    {
        get
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                               ?? User.FindFirst("id")?.Value;

            if (Guid.TryParse(userIdString, out Guid userId))
            {
                return userId;
            }
            throw new UnauthorizedAccessException("Người dùng chưa được xác thực.");
        }
    }

    [HttpPost("{competitionId}/register")]
    public async Task<IActionResult> RegisterInCompetition(Guid competitionId)
    {
        try
        {
            await _participantService.RegisterIndividualAsync(competitionId, CurrentUserId);
            return Ok(new { message = "Đăng ký tham gia thành công." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpPost("{competitionId}/unregister")]
    public async Task<IActionResult> UnregisterFromCompetition(Guid competitionId)
    {
        try
        {
            await _participantService.UnregisterIndividualAsync(competitionId, CurrentUserId);
            return Ok(new { message = "Hủy đăng ký tham gia thành công." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [Authorize(Roles = "ORGANIZER")]
    [HttpPost("{competitionId}/kick/{userId}")]
    public async Task<IActionResult> KickParticipant(Guid competitionId, Guid userId)
    {
        try
        {
            await _participantService.KickParticipantAsync(competitionId, userId);
            return Ok(new { message = "Đã xóa người tham gia khỏi cuộc thi." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
