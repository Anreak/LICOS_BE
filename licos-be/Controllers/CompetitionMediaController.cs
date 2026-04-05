using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace licos_be.Controllers;

[Authorize]
[ApiController]
[Route("api/Competition/{competitionId}/media")]
public class CompetitionMediaController : ControllerBase
{
    private readonly IMediaService _mediaService;

    public CompetitionMediaController(IMediaService mediaService)
    {
        _mediaService = mediaService;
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

    [HttpPost]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> UploadMedia(Guid competitionId, IFormFile file, [FromQuery] string? type = null)
    {
        try
        {

            var result = await _mediaService.UploadCompetitionMediaAsync(competitionId, file, type);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred while uploading the file.", details = msg });
        }
    }

    [HttpPost("batch")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> UploadMediaBatch(Guid competitionId, [FromForm] IEnumerable<IFormFile> files, [FromQuery] string? type = null)
    {
        try
        {
            var result = await _mediaService.UploadCompetitionMediaBatchAsync(competitionId, files, type);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred while uploading the files.", details = msg });
        }
    }

    [HttpPost("video")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> UploadVideoLink(Guid competitionId, [FromBody] licos_be.DTOs.VideoLinkUploadDto dto)
    {
        try
        {
            var result = await _mediaService.UploadCompetitionVideoLinkAsync(competitionId, dto.YoutubeUrl);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred while linking the video.", details = msg });
        }
    }

    [HttpPost("video/batch")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> UploadVideoLinkBatch(Guid competitionId, [FromBody] licos_be.DTOs.VideoLinkBatchUploadDto dto)
    {
        try
        {
            var result = await _mediaService.UploadCompetitionVideoLinkBatchAsync(competitionId, dto.YoutubeUrls);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred while linking video batch.", details = msg });
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetCompetitionMedia(Guid competitionId)
    {
        try
        {
            var result = await _mediaService.GetCompetitionMediaAsync(competitionId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred fetching media.", details = msg });
        }
    }

    [HttpDelete("{mediaId:guid}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> DeleteMedia(Guid competitionId, Guid mediaId)
    {
        try
        {
            await _mediaService.DeleteCompetitionMediaAsync(mediaId);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred deleting media.", details = msg });
        }
    }

    [HttpDelete("batch")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> DeleteMediaBatch(Guid competitionId, [FromBody] IEnumerable<Guid> mediaIds)
    {
        try
        {
            await _mediaService.DeleteCompetitionMediaBatchAsync(mediaIds);
            return NoContent();
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new { message = "An error occurred deleting media batch.", details = msg });
        }
    }
}
