using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly ITeamService _teamService;

    public UserController(ITeamService teamService)
    {
        _teamService = teamService;
    }

    // Temporary hardcoded UserId for demonstration/testing since Auth is not fully implemented here
    private Guid CurrentUserId => Guid.Parse("00000000-0000-0000-0000-000000000001");

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] Guid competitionId, [FromQuery] string q)
    {
        var results = await _teamService.SearchUsersToInviteAsync(CurrentUserId, competitionId, q);
        return Ok(results);
    }

    [HttpGet("me/invites")]
    public async Task<IActionResult> GetMyInvites()
    {
        var invites = await _teamService.GetMyPendingInvitesAsync(CurrentUserId);
        return Ok(invites);
    }
}
