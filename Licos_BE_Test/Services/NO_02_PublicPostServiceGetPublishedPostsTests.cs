using FluentAssertions;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test;

public class NO_02_PublicPostServiceGetPublishedPostsTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task GetPostByIdAsync_WhenPostDoesNotExist_ReturnsNull()
    {
        // Arrange
        var options = CreateNewContextOptions();
        await using var context = new LicosDbContext(options);
        var service = new PublicPostService(context, new Mock<IMediaService>().Object);

        // Act
        var result = await service.GetPostByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetPostByIdAsync_WhenPostExistsWithCoverMedia_ReturnsMappedPostDetails()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var postId = Guid.NewGuid();
        var coverMediaId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow.AddDays(-3);
        var updatedAt = DateTime.UtcNow.AddDays(-1);
        var publishedAt = DateTime.UtcNow.AddDays(-2);

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(new User
            {
                UserId = userId,
                Email = "cover.author@example.com",
                FullName = "Cover Author",
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            seedContext.Media.Add(new Media
            {
                MediaId = coverMediaId,
                Type = "image",
                Url = "https://cdn.example.com/post-cover.png"
            });

            seedContext.PublicPosts.Add(new PublicPost
            {
                PublicPostId = postId,
                PostCode = "POST-DETAIL-001",
                Title = "Detailed Post",
                Slug = "detailed-post",
                Excerpt = "Post excerpt",
                ContentHtml = "<p>Detailed content</p>",
                StatusCode = "PUBLISHED",
                CoverMediaId = coverMediaId,
                PublishedAt = publishedAt,
                CreatedByUserId = userId,
                CreatedAt = createdAt,
                UpdatedAt = updatedAt,
                RowVersion = new byte[8]
            });

            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var service = new PublicPostService(testContext, new Mock<IMediaService>().Object);

        // Act
        var result = await service.GetPostByIdAsync(postId);

        // Assert
        result.Should().NotBeNull();
        result!.PublicPostId.Should().Be(postId);
        result.PostCode.Should().Be("POST-DETAIL-001");
        result.Title.Should().Be("Detailed Post");
        result.Slug.Should().Be("detailed-post");
        result.Excerpt.Should().Be("Post excerpt");
        result.ContentHtml.Should().Be("<p>Detailed content</p>");
        result.StatusCode.Should().Be("PUBLISHED");
        result.CoverMediaId.Should().Be(coverMediaId);
        result.CoverMediaUrl.Should().Be("https://cdn.example.com/post-cover.png");
        result.PublishedAt.Should().Be(publishedAt);
        result.CreatedAt.Should().Be(createdAt);
        result.UpdatedAt.Should().Be(updatedAt);
        result.CreatedByUserName.Should().Be("Cover Author");
        result.Author.Should().NotBeNull();
        result.Author!.OrganizedCompetitions.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPostByIdAsync_WhenAuthorHasNoFullName_ReturnsAuthorUsingEmailAndMappedMetadata()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(new User
            {
                UserId = userId,
                Email = "author@example.com",
                FullName = null,
                AvatarUrl = "https://cdn.example.com/avatar.png",
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            seedContext.SystemRoles.Add(new SystemRole
            {
                RoleId = roleId,
                RoleCode = "ORGANIZER",
                RoleName = "Organizer",
                IsAssignable = true,
                CreatedAt = DateTime.UtcNow
            });

            seedContext.UserSystemRoles.Add(new UserSystemRole
            {
                UserSystemRoleId = Guid.NewGuid(),
                UserId = userId,
                RoleId = roleId,
                GrantedAt = DateTime.UtcNow,
                IsActive = true
            });

            seedContext.Competitions.Add(new Competition
            {
                CompetitionId = Guid.NewGuid(),
                CompetitionCode = "CMP-001",
                Title = "First Competition",
                CreatedByUserId = userId,
                SubmissionDriveUrl = "https://example.com/drive",
                StatusCode = "DRAFT",
                ParticipationModeCode = "TEAM",
                EvaluationModeCode = "SCORE",
                FundingSourceCode = "PRIVATE",
                MentorReviewStatusCode = "NONE",
                RegistrationOpenAt = DateTime.UtcNow,
                RegistrationCloseAt = DateTime.UtcNow.AddDays(1),
                SubmissionOpenAt = DateTime.UtcNow,
                SubmissionCloseAt = DateTime.UtcNow.AddDays(2),
                ExpectedResultsPublishedAt = DateTime.UtcNow.AddDays(3),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            seedContext.PublicPosts.Add(new PublicPost
            {
                PublicPostId = postId,
                PostCode = "POST-DETAIL-002",
                Title = "Post with Author",
                Slug = "post-with-author",
                Excerpt = "excerpt",
                ContentHtml = "<p>author content</p>",
                StatusCode = "PUBLISHED",
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var service = new PublicPostService(testContext, new Mock<IMediaService>().Object);

        // Act
        var result = await service.GetPostByIdAsync(postId);

        // Assert
        result.Should().NotBeNull();
        result!.CreatedByUserName.Should().Be("author@example.com");
        result.Author.Should().NotBeNull();
        result.Author!.UserId.Should().Be(userId);
        result.Author.FullName.Should().Be("author@example.com");
        result.Author.AvatarUrl.Should().Be("https://cdn.example.com/avatar.png");
        result.Author.Role.Should().Be("Organizer");
        result.Author.OrganizedCompetitions.Should().ContainSingle();
        result.Author.OrganizedCompetitions[0].CompetitionCode.Should().Be("CMP-001");
        result.Author.OrganizedCompetitions[0].Title.Should().Be("First Competition");
    }

    [Fact]
    public async Task GetPostByIdAsync_WhenAuthorHasFullName_UsesFullNameAndHandlesMissingRoleAndCompetitions()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var postId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(new User
            {
                UserId = userId,
                Email = "named.author@example.com",
                FullName = "Named Author",
                AvatarUrl = null,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            seedContext.PublicPosts.Add(new PublicPost
            {
                PublicPostId = postId,
                PostCode = "POST-DETAIL-003",
                Title = "Post with Named Author",
                Slug = "post-with-named-author",
                Excerpt = null,
                ContentHtml = "<p>content</p>",
                StatusCode = "DRAFT",
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var service = new PublicPostService(testContext, new Mock<IMediaService>().Object);

        // Act
        var result = await service.GetPostByIdAsync(postId);

        // Assert
        result.Should().NotBeNull();
        result!.CreatedByUserName.Should().Be("Named Author");
        result.Author.Should().NotBeNull();
        result.Author!.FullName.Should().Be("Named Author");
        result.Author.Role.Should().BeNull();
        result.Author.OrganizedCompetitions.Should().BeEmpty();
    }
}
