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
            throw new UnauthorizedAccessException("Người dùng chưa được xác thực.");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTeam(string id)
    {
        try
        {
            if (!Guid.TryParse(id, out var parsedId))
            {
                return NotFound(new { message = "Không tìm thấy đội." });
            }
            var team = await _teamService.GetTeamAsync(CurrentUserId, parsedId);
            if (team == null) return NotFound(new { message = "Không tìm thấy đội." });
            return Ok(team);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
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
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (DbUpdateConcurrencyException) { return Conflict("Thông tin đội đã bị thay đổi bởi người dùng khác. Vui lòng tải lại trang."); }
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
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (DbUpdateConcurrencyException) { return Conflict("Phát hiện xung đột khi xóa đội."); }
    }

    [HttpPost("{id}/invite")]
    public async Task<IActionResult> InviteMember(Guid id, [FromBody] InviteMemberDto dto)
    {
        try
        {
            await _teamService.InviteMemberAsync(CurrentUserId, id, dto);
            return Ok(new { message = "Lời mời gia nhập đội đã được gửi." });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (DbUpdateConcurrencyException ex) 
        { 
            if (ex.Message.Contains("từ chối") || ex.Message.Contains("Force=true")) return Conflict(ex.Message);
            return Conflict("Có lỗi xảy ra do trạng thái đội đã thay đổi. Vui lòng thử lại."); 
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
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Phát hiện xung đột khi xóa thành viên."); }
    }

    [HttpPost("invites/{id}/respond")]
    public async Task<IActionResult> RespondInvite(Guid id, [FromBody] RespondInviteDto dto)
    {
        try
        {
            await _teamService.RespondInviteAsync(CurrentUserId, id, dto);
            return Ok(new { message = "Phản hồi của bạn đã được ghi nhận." });
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Phát hiện xung đột khi xử lý lời mời."); }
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
        catch (DbUpdateConcurrencyException) { return Conflict("Phát hiện xung đột khi rời đội."); }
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
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        catch (DbUpdateConcurrencyException) { return Conflict("Phát hiện xung đột khi chuyển nhượng quyền trưởng đội."); }
    }
}
