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
    public async Task<IActionResult> UploadMedia(Guid competitionId, IFormFile file)
    {
        try
        {
            // Optional: verify that the user is the organizer (based on typical systems)
            // if (competition.OrganizerId != CurrentUserId) return Forbid();

            var result = await _mediaService.UploadCompetitionMediaAsync(competitionId, file);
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
    public async Task<IActionResult> UploadMediaBatch(Guid competitionId, [FromForm] IEnumerable<IFormFile> files)
    {
        try
        {
            var result = await _mediaService.UploadCompetitionMediaBatchAsync(competitionId, files);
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
}
