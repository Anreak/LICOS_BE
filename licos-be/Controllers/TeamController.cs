using licos_be.DTOs;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace licos_be.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TeamController : ControllerBase
{
    private readonly ITeamService _teamService;

    public TeamController(ITeamService teamService)
    {
        _teamService = teamService;
    }

    // Temporary hardcoded UserId for demonstration/testing
    private Guid CurrentUserId 
    {
        get 
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                               ?? User.FindFirst("id")?.Value; // Adjust scheme based on TaiNA's TokenService

            if (Guid.TryParse(userIdString, out Guid userId))
            {
                return userId;
            }
            throw new UnauthorizedAccessException("User is not authenticated.");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTeam(Guid id)
    {
        try
        {
            var team = await _teamService.GetTeamAsync(CurrentUserId, id);
            if (team == null) return NotFound();
            return Ok(team);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateTeam([FromBody] TeamCreateDto dto)
    {
        try
        {
            var team = await _teamService.CreateTeamAsync(CurrentUserId, dto);
            return CreatedAtAction(nameof(GetTeam), new { id = team.TeamId }, team);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTeam(Guid id, [FromBody] TeamUpdateDto dto)
    {
        try
        {
            await _teamService.UpdateTeamAsync(CurrentUserId, id, dto);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return Forbid(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("The team was modified by another user. Please refresh."); }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTeam(Guid id)
    {
        try
        {
            await _teamService.DeleteTeamAsync(CurrentUserId, id);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return Forbid(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Conflict detected while deleting."); }
    }

    [HttpPost("{id}/invite")]
    public async Task<IActionResult> InviteMember(Guid id, [FromBody] InviteMemberDto dto)
    {
        try
        {
            await _teamService.InviteMemberAsync(CurrentUserId, id, dto);
            return Ok(new { message = "Invitation sent." });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return Forbid(ex.Message); }
        catch (DbUpdateConcurrencyException ex) 
        { 
            if (ex.Message.Contains("previously declined")) return Conflict(ex.Message);
            return Conflict("A race condition occurred. The team state has changed. Please try again."); 
        }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
    }

    [HttpDelete("{id}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId)
    {
        try
        {
            await _teamService.RemoveMemberAsync(CurrentUserId, id, userId);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return Forbid(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Conflict detected while removing member."); }
    }

    [HttpPost("invites/{id}/respond")]
    public async Task<IActionResult> RespondInvite(Guid id, [FromBody] RespondInviteDto dto)
    {
        try
        {
            await _teamService.RespondInviteAsync(CurrentUserId, id, dto);
            return Ok(new { message = "Response recorded." });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Conflict detected while responding to invite."); }
    }

    [HttpPost("{id}/leave")]
    public async Task<IActionResult> LeaveTeam(Guid id)
    {
        try
        {
            await _teamService.LeaveTeamAsync(CurrentUserId, id);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Conflict detected while leaving team."); }
    }

    [HttpPut("{id}/transfer-leader/{newUserId}")]
    public async Task<IActionResult> TransferLeadership(Guid id, Guid newUserId)
    {
        try
        {
            await _teamService.TransferLeadershipAsync(CurrentUserId, id, new TransferLeadershipDto { NewUserId = newUserId });
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return Forbid(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Conflict detected while transferring leadership."); }
    }
}
