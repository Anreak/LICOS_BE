using licos_be.DTOs.Auth;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // POST /api/auth/google
    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequestDto dto)
    {
        try
        {
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers.UserAgent.ToString();

            var result = await _authService.LoginWithGoogleAsync(dto.IdToken, clientIp, userAgent, dto.TimeZoneId);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (Exception)
        {
            // Do NOT expose inner exceptions to the client
            return BadRequest(new { message = "Đăng nhập thất bại. Vui lòng thử lại sau." });
        }
    }

    // POST /api/auth/refresh
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequestDto dto)
    {
        try
        {
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers.UserAgent.ToString();

            var result = await _authService.RefreshAsync(dto.RefreshToken, clientIp, userAgent);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception)
        {
            return BadRequest(new { message = "Làm mới mã xác thực thất bại." });
        }
    }

    // POST /api/auth/logout
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequestDto dto)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized(new { message = "Mã xác thực không hợp lệ." });

        await _authService.LogoutAsync(userId, dto.RefreshToken);
        return Ok(new { message = "Đăng xuất thành công." });
    }

    // GET /api/auth/me  (requires Bearer token)
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var timeZoneId = "UTC";
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            try
            {
                timeZoneId = await _authService.GetUserTimeZoneAsync(userId);
            }
            catch (UnauthorizedAccessException)
            {
                // Keep UTC fallback for compatibility.
            }
        }

        return Ok(new
        {
            userId = userIdClaim,
            email = User.FindFirstValue(ClaimTypes.Email),
            roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
            googleSub = User.FindFirst("google_sub")?.Value,
            timeZoneId
        });
    }

    [HttpGet("me/timezone")]
    [Authorize]
    public async Task<IActionResult> GetMyTimeZoneAsync()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Mã xác thực không hợp lệ." });
        }

        try
        {
            var timeZoneId = await _authService.GetUserTimeZoneAsync(userId);
            return Ok(new UserTimeZoneResponseDto { TimeZoneId = timeZoneId });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPut("me/timezone")]
    [Authorize]
    public async Task<IActionResult> UpdateMyTimeZoneAsync([FromBody] UpdateTimeZoneRequestDto request)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Mã xác thực không hợp lệ." });
        }

        try
        {
            var updatedTimeZoneId = await _authService.UpdateUserTimeZoneAsync(userId, request.TimeZoneId);
            return Ok(new UserTimeZoneResponseDto { TimeZoneId = updatedTimeZoneId });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }
}
