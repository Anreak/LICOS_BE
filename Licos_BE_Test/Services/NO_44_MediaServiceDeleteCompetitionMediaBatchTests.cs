using FluentAssertions;
using licos_be.Configuration;
using licos_be.Models;
using licos_be.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Licos_BE_Test.Services;

public class NO_44_MediaServiceDeleteCompetitionMediaBatchTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task DeleteCompetitionMediaBatchAsync_MediaIdsIsNull_DoesNotDeleteAnyMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();

        await using var context = new LicosDbContext(options);
        context.Media.Add(new Media
        {
            MediaId = Guid.NewGuid(),
            Type = "video",
            Url = "https://example.com/video"
        });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        // Act
        await service.DeleteCompetitionMediaBatchAsync(null!);

        // Assert
        context.Media.Should().HaveCount(1);
    }

    [Fact]
    public async Task DeleteCompetitionMediaBatchAsync_MediaIdsIsEmpty_DoesNotDeleteAnyMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();

        await using var context = new LicosDbContext(options);
        context.Media.Add(new Media
        {
            MediaId = Guid.NewGuid(),
            Type = "video",
            Url = "https://example.com/video"
        });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        // Act
        await service.DeleteCompetitionMediaBatchAsync(Array.Empty<Guid>());

        // Assert
        context.Media.Should().HaveCount(1);
    }

    [Fact]
    public async Task DeleteCompetitionMediaBatchAsync_MediaIdsNotFound_DoesNotDeleteAnyMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var existingMediaId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Media.Add(new Media
        {
            MediaId = existingMediaId,
            Type = "video",
            Url = "https://example.com/video"
        });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        // Act
        await service.DeleteCompetitionMediaBatchAsync(new[] { Guid.NewGuid() });

        // Assert
        context.Media.Select(m => m.MediaId).Should().ContainSingle().Which.Should().Be(existingMediaId);
    }

    [Fact]
    public async Task DeleteCompetitionMediaBatchAsync_MatchingMediaWithDuplicateIds_DeletesOnlyMatchedMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var mediaId1 = Guid.NewGuid();
        var mediaId2 = Guid.NewGuid();
        var mediaIdToKeep = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Media.AddRange(
            new Media
            {
                MediaId = mediaId1,
                Type = "video",
                Url = "https://example.com/video-1"
            },
            new Media
            {
                MediaId = mediaId2,
                Type = "image",
                Url = "https://example.com/image-1",
                CloudinaryPublicId = string.Empty
            },
            new Media
            {
                MediaId = mediaIdToKeep,
                Type = "video",
                Url = "https://example.com/video-2"
            });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        // Act
        await service.DeleteCompetitionMediaBatchAsync(new[] { mediaId1, mediaId1, mediaId2 });

        // Assert
        context.Media.Should().ContainSingle();
        context.Media.Single().MediaId.Should().Be(mediaIdToKeep);
    }

    [Fact]
    public async Task DeleteCompetitionMediaBatchAsync_ImageWithCloudinaryPublicId_DeletesFromDatabaseAfterCloudinaryCall()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var imageMediaId = Guid.NewGuid();
        var mediaToKeepId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Media.AddRange(
            new Media
            {
                MediaId = imageMediaId,
                Type = "image",
                Url = "https://example.com/image-to-delete",
                CloudinaryPublicId = $"test-delete-{Guid.NewGuid():N}"
            },
            new Media
            {
                MediaId = mediaToKeepId,
                Type = "video",
                Url = "https://example.com/video-to-keep"
            });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        // Act
        await service.DeleteCompetitionMediaBatchAsync(new[] { imageMediaId });

        // Assert
        context.Media.Should().ContainSingle();
        context.Media.Single().MediaId.Should().Be(mediaToKeepId);
    }

    private static MediaService CreateService(LicosDbContext context)
    {
        var cloudinaryOptions = Options.Create(new CloudinarySettings
        {
            CloudName = "dde0yrjar",
            ApiKey = "656783767596499",
            ApiSecret = "BoHCqLXclsMMjBb91QoOl7xeHrs"
        });

        return new MediaService(cloudinaryOptions, context);
    }
}
