using System.Security.Claims;
using licos_be.DTOs;
using licos_be.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace licos_be.Controllers;

[ApiController]
[Route("api/competitions/{competitionId:guid}/comments")]
[Authorize]
public sealed class CompetitionCommentsController(
    ICompetitionCommentService competitionCommentService) : ControllerBase
{
    private readonly ICompetitionCommentService _competitionCommentService = competitionCommentService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<CompetitionCommentResponse>>> ListAsync(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = TryGetCurrentUserId(out var parsedUserId) ? parsedUserId : (Guid?)null;
            var comments = await _competitionCommentService.ListAsync(competitionId, currentUserId, cancellationToken);
            return Ok(comments);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    [HttpPost]
    public async Task<ActionResult<CompetitionCommentResponse>> CreateAsync(
        Guid competitionId,
        [FromBody] CompetitionCommentCreateRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            return Unauthorized();
        }

        try
        {
            var comment = await _competitionCommentService.CreateAsync(
                competitionId,
                currentUserId,
                request,
                cancellationToken);

            return Ok(comment);
        }
        catch (CompetitionServiceException ex)
        {
            return HandleServiceException(ex);
        }
    }

    private ActionResult HandleServiceException(CompetitionServiceException ex)
    {
        return ex.StatusCode switch
        {
            StatusCodes.Status400BadRequest => BadRequest(ex.Message),
            StatusCodes.Status403Forbidden => Forbid(),
            StatusCodes.Status404NotFound => NotFound(ex.Message),
            StatusCodes.Status409Conflict => Conflict(ex.Message),
            _ => StatusCode(ex.StatusCode, ex.Message)
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdClaim, out userId);
    }
}
