using FluentAssertions;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test.Services;

public class NO_57_PublicPostServiceDeletePostTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task DeletePostAsync_WhenPostExistsAndUserOwnsPostAndHasCoverMedia_DeletesMediaAndRemovesPost()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var mediaId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(BuildUser(userId));
            seedContext.Media.Add(BuildMedia(mediaId));
            seedContext.PublicPosts.Add(BuildPost(postId, userId, mediaId));
            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        mediaServiceMock
            .Setup(x => x.DeleteCompetitionMediaAsync(mediaId))
            .Returns(Task.CompletedTask);

        var service = new PublicPostService(testContext, mediaServiceMock.Object);

        // Act
        await service.DeletePostAsync(userId, postId);

        // Assert
        mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(mediaId), Times.Once);

        var deletedPost = await testContext.PublicPosts.SingleOrDefaultAsync(x => x.PublicPostId == postId);
        deletedPost.Should().BeNull();
    }

    [Fact]
    public async Task DeletePostAsync_WhenPostExistsAndUserOwnsPostAndHasNoCoverMedia_RemovesPostWithoutMediaDeletion()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(BuildUser(userId));
            seedContext.PublicPosts.Add(BuildPost(postId, userId, null));
            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        var service = new PublicPostService(testContext, mediaServiceMock.Object);

        // Act
        await service.DeletePostAsync(userId, postId);

        // Assert
        mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(It.IsAny<Guid>()), Times.Never);

        var deletedPost = await testContext.PublicPosts.SingleOrDefaultAsync(x => x.PublicPostId == postId);
        deletedPost.Should().BeNull();
    }

    [Fact]
    public async Task DeletePostAsync_WhenMediaDeletionThrowsKeyNotFoundException_RemovesPostAndIgnoresMissingMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var mediaId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(BuildUser(userId));
            seedContext.Media.Add(BuildMedia(mediaId));
            seedContext.PublicPosts.Add(BuildPost(postId, userId, mediaId));
            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        mediaServiceMock
            .Setup(x => x.DeleteCompetitionMediaAsync(mediaId))
            .ThrowsAsync(new KeyNotFoundException("Không tìm thấy media."));

        var service = new PublicPostService(testContext, mediaServiceMock.Object);

        // Act
        await service.DeletePostAsync(userId, postId);

        // Assert
        mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(mediaId), Times.Once);

        var deletedPost = await testContext.PublicPosts.SingleOrDefaultAsync(x => x.PublicPostId == postId);
        deletedPost.Should().BeNull();
    }

    [Fact]
    public async Task DeletePostAsync_WhenPostDoesNotExist_ThrowsKeyNotFoundException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var postId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(BuildUser(userId));
            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        var service = new PublicPostService(testContext, mediaServiceMock.Object);

        // Act
        Func<Task> act = async () => await service.DeletePostAsync(userId, postId);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("Không tìm thấy bài viết.");
        mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task DeletePostAsync_WhenPostIsOwnedByAnotherUser_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var ownerUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var postId = Guid.NewGuid();
        var mediaId = Guid.NewGuid();

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.AddRange(BuildUser(ownerUserId), BuildUser(otherUserId));
            seedContext.Media.Add(BuildMedia(mediaId));
            seedContext.PublicPosts.Add(BuildPost(postId, ownerUserId, mediaId));
            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        var service = new PublicPostService(testContext, mediaServiceMock.Object);

        // Act
        Func<Task> act = async () => await service.DeletePostAsync(otherUserId, postId);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Bạn chỉ có thể xóa bài viết của chính mình.");
        mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(It.IsAny<Guid>()), Times.Never);

        var existingPost = await testContext.PublicPosts.SingleAsync(x => x.PublicPostId == postId);
        existingPost.CreatedByUserId.Should().Be(ownerUserId);
    }

    private static User BuildUser(Guid userId)
    {
        return new User
        {
            UserId = userId,
            Email = $"{userId:N}@example.com",
            FullName = "Test User",
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }

    private static Media BuildMedia(Guid mediaId)
    {
        return new Media
        {
            MediaId = mediaId,
            Type = "image",
            Url = $"https://cdn.example.com/{mediaId:N}.png"
        };
    }

    private static PublicPost BuildPost(Guid postId, Guid userId, Guid? coverMediaId)
    {
        var now = DateTime.UtcNow;

        return new PublicPost
        {
            PublicPostId = postId,
            PostCode = $"POST-{postId:N}"[..20],
            Title = "Test Post",
            Slug = "test-post",
            Excerpt = "Test excerpt",
            ContentHtml = "<p>Test content</p>",
            StatusCode = "PUBLISHED",
            CoverMediaId = coverMediaId,
            PublishedAt = now,
            CreatedByUserId = userId,
            CreatedAt = now,
            UpdatedAt = now,
            RowVersion = new byte[8]
        };
    }
}
