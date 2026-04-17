using FluentAssertions;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_01_PublicPostServiceGetPublishedPostsTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task GetPublishedPostsAsync_WhenPublishedPostsExist_ReturnsOnlyPublishedPostsOrderedByPublishedAtDesc()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var authorWithNameId = Guid.NewGuid();
        var authorWithoutNameId = Guid.NewGuid();
        var mediaId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.AddRange(
                new User
                {
                    UserId = authorWithNameId,
                    Email = "named.author@example.com",
                    FullName = "Named Author",
                    Status = "Active",
                    CreatedAt = DateTime.UtcNow,
                    RowVersion = new byte[8]
                },
                new User
                {
                    UserId = authorWithoutNameId,
                    Email = "email.only@example.com",
                    FullName = null,
                    Status = "Active",
                    CreatedAt = DateTime.UtcNow,
                    RowVersion = new byte[8]
                });

            seedContext.Media.Add(new Media
            {
                MediaId = mediaId,
                Type = "image",
                Url = "https://cdn.example.com/cover.png"
            });

            seedContext.PublicPosts.AddRange(
                MakePost(
                    Guid.NewGuid(),
                    "Newest Published",
                    "PUBLISHED",
                    authorWithNameId,
                    DateTime.UtcNow.AddHours(-1),
                    mediaId),
                MakePost(
                    Guid.NewGuid(),
                    "Draft Post",
                    "DRAFT",
                    authorWithNameId,
                    null,
                    null),
                MakePost(
                    Guid.NewGuid(),
                    "Older Published",
                    "PUBLISHED",
                    authorWithoutNameId,
                    DateTime.UtcNow.AddHours(-6),
                    null));

            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var service = new PublicPostService(testContext, new Mock<IMediaService>().Object);

        // Act
        var result = await service.GetPublishedPostsAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Select(x => x.Title).Should().ContainInOrder("Newest Published", "Older Published");
        result.Should().OnlyContain(x => x.StatusCode == "PUBLISHED");

        var newest = result[0];
        newest.CreatedByUserName.Should().Be("Named Author");
        newest.CoverMediaId.Should().Be(mediaId);
        newest.CoverMediaUrl.Should().Be("https://cdn.example.com/cover.png");

        var older = result[1];
        older.CreatedByUserName.Should().Be("email.only@example.com");
        older.CoverMediaId.Should().BeNull();
        older.CoverMediaUrl.Should().BeNull();
    }

    [Fact]
    public async Task GetPublishedPostsAsync_WhenNoPublishedPostsExist_ReturnsEmptyList()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(new User
            {
                UserId = userId,
                Email = "draft.author@example.com",
                FullName = "Draft Author",
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            });

            seedContext.PublicPosts.Add(MakePost(
                Guid.NewGuid(),
                "Only Draft",
                "DRAFT",
                userId,
                null,
                null));

            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var service = new PublicPostService(testContext, new Mock<IMediaService>().Object);

        // Act
        var result = await service.GetPublishedPostsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    private static PublicPost MakePost(
        Guid postId,
        string title,
        string statusCode,
        Guid createdByUserId,
        DateTime? publishedAt,
        Guid? coverMediaId)
    {
        var now = DateTime.UtcNow;

        return new PublicPost
        {
            PublicPostId = postId,
            PostCode = $"POST-{postId:N}"[..20],
            Title = title,
            Slug = title.ToLowerInvariant().Replace(" ", "-"),
            Excerpt = $"Excerpt {title}",
            ContentHtml = $"<p>{title} content</p>",
            StatusCode = statusCode,
            CoverMediaId = coverMediaId,
            PublishedAt = publishedAt,
            CreatedByUserId = createdByUserId,
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }
}