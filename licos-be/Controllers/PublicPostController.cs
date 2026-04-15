using licos_be.DTOs;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PublicPostController : ControllerBase
{
    private readonly IPublicPostService _publicPostService;

    public PublicPostController(IPublicPostService publicPostService)
    {
        _publicPostService = publicPostService;
    }

    // ───────── Public Endpoints (Guest accessible) ─────────

    /// <summary>
    /// Get all published posts (no authentication required)
    /// </summary>
    [HttpGet("published")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublishedPosts()
    {
        var posts = await _publicPostService.GetPublishedPostsAsync();
        return Ok(posts);
    }

    /// <summary>
    /// Get a single post by ID (no authentication required)
    /// </summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id)
    {
        var post = await _publicPostService.GetPostByIdAsync(id);
        if (post == null)
            return NotFound(new { message = "Không tìm thấy bài viết." });

        return Ok(post);
    }

    // ───────── Organizer Endpoints ─────────

    /// <summary>
    /// Get all posts created by the current organizer
    /// </summary>
    [HttpGet("my")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> GetMyPosts()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        var posts = await _publicPostService.GetPostsByUserAsync(userId.Value);
        return Ok(posts);
    }

    /// <summary>
    /// Create a new post (Organizer only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Create([FromForm] CreatePublicPostDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        try
        {
            var result = await _publicPostService.CreatePostAsync(userId.Value, dto);
            return CreatedAtAction(nameof(GetById), new { id = result.PublicPostId }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Update an existing post (Organizer only)
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Update(Guid id, [FromForm] UpdatePublicPostDto dto)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        dto.PublicPostId = id;

        try
        {
            var result = await _publicPostService.UpdatePostAsync(userId.Value, dto);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Delete a post (Organizer only)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized(new { message = "Token không hợp lệ." });

        try
        {
            await _publicPostService.DeletePostAsync(userId.Value, id);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    // ───────── Helper ─────────
    private Guid? GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : null;
    }
}
