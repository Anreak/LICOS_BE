using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.Services;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Licos_BE_Test;

public class NO_34_PublicPostServiceCreatePostTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task CreatePostAsync_WhenCoverImageIsNull_CreatesDraftPostWithoutMediaUpload()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(BuildUser(userId, "draft.author@example.com", "Draft Author"));
            await seedContext.SaveChangesAsync();
        }

        await using var testContext = new LicosDbContext(options);
        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        var service = new PublicPostService(testContext, mediaServiceMock.Object);
        var dto = new CreatePublicPostDto
        {
            Title = "!!!",
            Excerpt = "Draft excerpt",
            ContentHtml = "<p>Draft content</p>",
            StatusCode = "draft",
            CoverImage = null
        };

        // Act
        var result = await service.CreatePostAsync(userId, dto);
        var after = DateTime.UtcNow;

        // Assert
        mediaServiceMock.Verify(x => x.UploadImageAsync(It.IsAny<IFormFile>()), Times.Never);
        result.Title.Should().Be(dto.Title);
        result.Excerpt.Should().Be(dto.Excerpt);
        result.ContentHtml.Should().Be(dto.ContentHtml);
        result.StatusCode.Should().Be("DRAFT");
        result.CoverMediaId.Should().BeNull();
        result.CoverMediaUrl.Should().BeNull();
        result.CreatedByUserName.Should().Be("Draft Author");
        result.PublishedAt.Should().BeNull();
        result.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        result.UpdatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        result.PostCode.Should().StartWith("POST-");
        result.Slug.Should().StartWith("post-");

        var savedPost = await testContext.PublicPosts.Include(p => p.CoverMedia).SingleAsync();
        savedPost.CreatedByUserId.Should().Be(userId);
        savedPost.CoverMediaId.Should().BeNull();
        savedPost.StatusCode.Should().Be("DRAFT");
        savedPost.PublishedAt.Should().BeNull();
        savedPost.Slug.Should().StartWith("post-");
        savedPost.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        savedPost.UpdatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task CreatePostAsync_WhenCoverImageIsProvided_CreatesPostWithMediaAndPublishedTimestamp()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var userId = Guid.NewGuid();
        var before = DateTime.UtcNow;
        var coverImageMock = new Mock<IFormFile>();
        var uploadedUrl = "https://cdn.example.com/covers/post.png";
        var uploadedPublicId = "public-id-123";

        await using (var seedContext = new LicosDbContext(options))
        {
            seedContext.Users.Add(BuildUser(userId, "published.author@example.com", "Published Author"));
            await seedContext.SaveChangesAsync();
        }

        var mediaServiceMock = new Mock<IMediaService>(MockBehavior.Strict);
        mediaServiceMock
            .Setup(x => x.UploadImageAsync(coverImageMock.Object))
            .ReturnsAsync(new CloudinaryUploadResultDto
            {
                Url = uploadedUrl,
                PublicId = uploadedPublicId
            });

        await using var testContext = new LicosDbContext(options);
        var service = new PublicPostService(testContext, mediaServiceMock.Object);
        var dto = new CreatePublicPostDto
        {
            Title = "Published Post",
            Excerpt = "Published excerpt",
            ContentHtml = "<p>Published content</p>",
            StatusCode = "published",
            CoverImage = coverImageMock.Object
        };

        // Act
        var result = await service.CreatePostAsync(userId, dto);
        var after = DateTime.UtcNow;

        // Assert
        mediaServiceMock.Verify(x => x.UploadImageAsync(coverImageMock.Object), Times.Once);
        result.Title.Should().Be(dto.Title);
        result.Excerpt.Should().Be(dto.Excerpt);
        result.ContentHtml.Should().Be(dto.ContentHtml);
        result.StatusCode.Should().Be("PUBLISHED");
        result.CoverMediaId.Should().NotBeNull();
        result.CoverMediaId.Should().NotBe(Guid.Empty);
        result.CoverMediaUrl.Should().Be(uploadedUrl);
        result.CreatedByUserName.Should().Be("Published Author");
        result.PublishedAt.Should().NotBeNull();
        result.PublishedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        result.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        result.UpdatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        result.Slug.Should().StartWith("published-post-");

        var savedPost = await testContext.PublicPosts.Include(p => p.CoverMedia).SingleAsync();
        savedPost.CreatedByUserId.Should().Be(userId);
        savedPost.CoverMediaId.Should().NotBeNull();
        savedPost.CoverMedia.Should().NotBeNull();
        savedPost.CoverMedia!.Url.Should().Be(uploadedUrl);
        savedPost.CoverMedia.Type.Should().Be("image");
        savedPost.CoverMedia.CloudinaryPublicId.Should().Be(uploadedPublicId);
        savedPost.StatusCode.Should().Be("PUBLISHED");
        savedPost.PublishedAt.Should().NotBeNull();
        savedPost.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        savedPost.UpdatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    private static User BuildUser(Guid userId, string email, string fullName)
    {
        return new User
        {
            UserId = userId,
            Email = email,
            FullName = fullName,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8]
        };
    }
}
