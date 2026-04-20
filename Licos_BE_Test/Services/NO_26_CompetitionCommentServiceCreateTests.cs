using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_26_CompetitionCommentServiceCreateTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task CreateAsync_ValidParticipant_ReturnsCreatedComment()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Users.Add(TestEntityBuilder.MakeUser(userId, "Comment User", "comment-user@example.com"));
            context.Competitions.Add(TestEntityBuilder.MakeCompetition(competitionId, teamOnly: false));
            context.CompetitionParticipants.Add(MakeParticipant(competitionId, userId, ParticipantRegistrationStatus.Registered));
            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var service = new CompetitionCommentService(context);

            // Act
            var result = await service.CreateAsync(
                competitionId,
                userId,
                new CompetitionCommentCreateRequest { Body = "  Great competition!  " },
                CancellationToken.None);

            // Assert
            result.CompetitionId.Should().Be(competitionId);
            result.UserId.Should().Be(userId);
            result.Body.Should().Be("Great competition!");
            result.UserDisplayName.Should().Be("Comment User");

            var saved = await context.CompetitionComments.SingleAsync();
            saved.Body.Should().Be("Great competition!");
            saved.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        }
    }

    [Fact]
    public async Task CreateAsync_NotJoinedParticipant_ThrowsForbidden()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Users.Add(TestEntityBuilder.MakeUser(userId, "Not Joined", "not-joined@example.com"));
            context.Competitions.Add(TestEntityBuilder.MakeCompetition(competitionId, teamOnly: false));
            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var service = new CompetitionCommentService(context);

            // Act
            Func<Task> act = async () => await service.CreateAsync(
                competitionId,
                userId,
                new CompetitionCommentCreateRequest { Body = "I should not be allowed." },
                CancellationToken.None);

            // Assert
            var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
            exception.Which.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        }
    }

    [Fact]
    public async Task CreateAsync_EmptyBody_ThrowsBadRequest()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        using (var context = new LicosDbContext(options))
        {
            context.Users.Add(TestEntityBuilder.MakeUser(userId, "Comment User", "comment-user@example.com"));
            context.Competitions.Add(TestEntityBuilder.MakeCompetition(competitionId, teamOnly: false));
            context.CompetitionParticipants.Add(MakeParticipant(competitionId, userId, ParticipantRegistrationStatus.Registered));
            await context.SaveChangesAsync();
        }

        using (var context = new LicosDbContext(options))
        {
            var service = new CompetitionCommentService(context);

            // Act
            Func<Task> act = async () => await service.CreateAsync(
                competitionId,
                userId,
                new CompetitionCommentCreateRequest { Body = "   " },
                CancellationToken.None);

            // Assert
            var exception = await act.Should().ThrowAsync<CompetitionServiceException>();
            exception.Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        }
    }

    private static CompetitionParticipant MakeParticipant(Guid competitionId, Guid userId, string statusCode)
    {
        return new CompetitionParticipant
        {
            ParticipantId = Guid.NewGuid(),
            CompetitionId = competitionId,
            UserId = userId,
            RegistrationStatusCode = statusCode,
            RegisteredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }
}
