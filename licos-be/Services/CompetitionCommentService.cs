using licos_be.DTOs;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Services;

public sealed class CompetitionCommentService(
    LicosDbContext dbContext) : ICompetitionCommentService
{
    private const string StatusClosed = "CLOSED";
    private const string StatusCancelled = "CANCELLED";
    private const string ParticipantRegistered = "REGISTERED";
    private const string ParticipantLegacyApproved = "APPROVED";
    private const int CommentMaxLength = 2000;

    private readonly LicosDbContext _dbContext = dbContext;

    public async Task<IReadOnlyCollection<CompetitionCommentResponse>> ListAsync(
        Guid competitionId,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        var competitionExists = await _dbContext.Competitions
            .AsNoTracking()
            .AnyAsync(c => c.CompetitionId == competitionId, cancellationToken);

        if (!competitionExists)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy cuộc thi.");
        }

        var comments = await _dbContext.CompetitionComments
            .AsNoTracking()
            .Where(c => c.CompetitionId == competitionId && c.DeletedAt == null)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CompetitionCommentResponse
            {
                CommentId = c.CommentId,
                CompetitionId = c.CompetitionId,
                UserId = c.UserId,
                UserDisplayName = string.IsNullOrWhiteSpace(c.User.FullName) ? c.User.Email : c.User.FullName!,
                UserAvatarUrl = c.User.AvatarUrl,
                Body = c.Body,
                CreatedAt = c.CreatedAt,
                EditedAt = c.EditedAt,
                IsCurrentUserAuthor = currentUserId.HasValue && c.UserId == currentUserId.Value
            })
            .ToListAsync(cancellationToken);

        return comments;
    }

    public async Task<CompetitionCommentResponse> CreateAsync(
        Guid competitionId,
        Guid currentUserId,
        CompetitionCommentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedBody = NormalizeBody(request.Body);
        if (normalizedBody is null)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Nội dung bình luận là bắt buộc.");
        }

        if (normalizedBody.Length > CommentMaxLength)
        {
            throw new CompetitionServiceException(
                StatusCodes.Status400BadRequest,
                "Nội dung bình luận không được vượt quá 2000 ký tự.");
        }

        var competition = await _dbContext.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompetitionId == competitionId, cancellationToken);

        if (competition is null)
        {
            throw new CompetitionServiceException(StatusCodes.Status404NotFound, "Không tìm thấy cuộc thi.");
        }

        if (string.Equals(competition.StatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(competition.StatusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status409Conflict,
                "Không thể bình luận khi cuộc thi ở trạng thái CLOSED hoặc CANCELLED.");
        }

        var participantStatus = await _dbContext.CompetitionParticipants
            .AsNoTracking()
            .Where(p => p.CompetitionId == competitionId && p.UserId == currentUserId)
            .Select(p => p.RegistrationStatusCode)
            .FirstOrDefaultAsync(cancellationToken);

        var normalizedParticipantStatus = NormalizeParticipantStatus(participantStatus);
        if (!string.Equals(normalizedParticipantStatus, ParticipantRegistered, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(normalizedParticipantStatus, ParticipantLegacyApproved, StringComparison.OrdinalIgnoreCase))
        {
            throw new CompetitionServiceException(
                StatusCodes.Status403Forbidden,
                "Chỉ người tham gia đã tham gia cuộc thi mới có thể bình luận.");
        }

        var comment = new CompetitionComment
        {
            CommentId = Guid.NewGuid(),
            CompetitionId = competitionId,
            UserId = currentUserId,
            Body = normalizedBody,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.CompetitionComments.Add(comment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var userSnapshot = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.UserId == currentUserId)
            .Select(u => new
            {
                u.FullName,
                u.Email,
                u.AvatarUrl
            })
            .FirstOrDefaultAsync(cancellationToken);

        return new CompetitionCommentResponse
        {
            CommentId = comment.CommentId,
            CompetitionId = comment.CompetitionId,
            UserId = comment.UserId,
            UserDisplayName = userSnapshot is null
                ? "Người dùng không xác định"
                : (string.IsNullOrWhiteSpace(userSnapshot.FullName) ? userSnapshot.Email : userSnapshot.FullName!),
            UserAvatarUrl = userSnapshot?.AvatarUrl,
            Body = comment.Body,
            CreatedAt = comment.CreatedAt,
            EditedAt = comment.EditedAt,
            IsCurrentUserAuthor = true
        };
    }

    private static string? NormalizeBody(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        return body.Trim();
    }

    private static string NormalizeParticipantStatus(string? statusCode)
    {
        return string.IsNullOrWhiteSpace(statusCode)
            ? string.Empty
            : statusCode.Trim().ToUpperInvariant();
    }
}
