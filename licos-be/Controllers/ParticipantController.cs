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
            throw new UnauthorizedAccessException("User is not authenticated.");
        }
    }

    [HttpPost("{competitionId}/register")]
    public async Task<IActionResult> RegisterInCompetition(Guid competitionId)
    {
        try
        {
            await _participantService.RegisterIndividualAsync(competitionId, CurrentUserId);
            return Ok(new { message = "Registered successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound("Competition not found.");
        }
    }

    [HttpPost("{competitionId}/unregister")]
    public async Task<IActionResult> UnregisterFromCompetition(Guid competitionId)
    {
        try
        {
            await _participantService.UnregisterIndividualAsync(competitionId, CurrentUserId);
            return Ok(new { message = "Unregistered successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound("Participant or Competition not found.");
        }
    }

    // Role requirement for organizer can be added using policies or claims, for now we will assume the request has authorization
    [Authorize] // Ideally [Authorize(Roles = "ORGANIZER")] or checking permission within the service/controller
    [HttpPost("{competitionId}/kick/{userId}")]
    public async Task<IActionResult> KickParticipant(Guid competitionId, Guid userId)
    {
        try
        {
            await _participantService.KickParticipantAsync(competitionId, userId);
            return Ok(new { message = "Participant kicked successfully." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound("Participant not found.");
        }
    }
}
