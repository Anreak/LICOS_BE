using FluentAssertions;
using licos_be.Configuration;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Licos_BE_Test.Services;

public class NO_42_MediaServiceUploadCompetitionMediaBatchTests
{
    private static DbContextOptions<LicosDbContext> CreateNewContextOptions()
    {
        return new DbContextOptionsBuilder<LicosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
    }

    [Fact]
    public async Task UploadCompetitionMediaBatchAsync_FilesIsNull_ReturnsEmptyResult()
    {
        // Arrange
        var options = CreateNewContextOptions();

        await using var context = new LicosDbContext(options);
        var service = CreateService(context);

        // Act
        var result = await service.UploadCompetitionMediaBatchAsync(Guid.NewGuid(), null!);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task UploadCompetitionMediaBatchAsync_FilesIsEmpty_ReturnsEmptyResult()
    {
        // Arrange
        var options = CreateNewContextOptions();

        await using var context = new LicosDbContext(options);
        var service = CreateService(context);

        // Act
        var result = await service.UploadCompetitionMediaBatchAsync(Guid.NewGuid(), Array.Empty<IFormFile>());

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task UploadCompetitionMediaBatchAsync_FileCountExceedsMaximum_ThrowsArgumentException()
    {
        // Arrange
        var options = CreateNewContextOptions();

        await using var context = new LicosDbContext(options);
        var service = CreateService(context);
        var files = Enumerable.Range(0, 56).Select(i => CreateImageFormFile($"img-{i}.png")).ToList();

        // Act
        Func<Task> act = async () => await service.UploadCompetitionMediaBatchAsync(Guid.NewGuid(), files);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Contain("Tối đa 55 tập tin cho mỗi yêu cầu.");
    }

    [Fact]
    public async Task UploadCompetitionMediaBatchAsync_CompetitionNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        var options = CreateNewContextOptions();

        await using var context = new LicosDbContext(options);
        var service = CreateService(context);
        var files = new[] { CreateImageFormFile("img.png") };

        // Act
        Func<Task> act = async () => await service.UploadCompetitionMediaBatchAsync(Guid.NewGuid(), files);

        // Assert
        var exception = await act.Should().ThrowAsync<KeyNotFoundException>();
        exception.Which.Message.Should().Be("Không tìm thấy cuộc thi.");
    }

    [Fact]
    public async Task UploadCompetitionMediaBatchAsync_AllFileUploadsFail_ReturnsEmptyAndDoesNotSaveMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Competitions.Add(TestEntityBuilder.MakeCompetition(competitionId));
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var invalidFiles = new[] { CreateTextFormFile("invalid-1.txt"), CreateTextFormFile("invalid-2.txt") };

        // Act
        var result = await service.UploadCompetitionMediaBatchAsync(competitionId, invalidFiles);

        // Assert
        result.Should().BeEmpty();
        context.Media.Should().BeEmpty();
    }

    [Fact]
    public async Task UploadCompetitionMediaBatchAsync_ValidFilesWithTypeProvided_ReturnsDtosAndPersistsMedia()
    {
        // Arrange
        var options = CreateNewContextOptions();
        var competitionId = Guid.NewGuid();

        await using var context = new LicosDbContext(options);
        context.Competitions.Add(TestEntityBuilder.MakeCompetition(competitionId));
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var files = new[]
        {
            CreateImageFormFile("one.png"),
            CreateImageFormFile("two.png")
        };

        // Act
        var result = (await service.UploadCompetitionMediaBatchAsync(competitionId, files, "image")).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Select(x => x.OriginalFileName).Should().BeEquivalentTo(new[] { "one.png", "two.png" });
        result.Should().OnlyContain(x => x.Type == "image");
        result.Should().OnlyContain(x => !string.IsNullOrWhiteSpace(x.Url));
        result.Should().OnlyContain(x => x.UploadedAt != default);
        result.Should().OnlyContain(x => x.ThumbnailUrl.Contains("c_thumb,w_400,h_400/") || x.ThumbnailUrl == x.Url);

        context.Media.Should().HaveCount(2);
        context.Media.Should().OnlyContain(x => x.CompetitionId == competitionId && x.Type == "image");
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

    private static IFormFile CreateImageFormFile(string fileName)
    {
        var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8Xw8AAoMBgAF0p9sAAAAASUVORK5CYII=");
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, stream.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };
    }

    private static IFormFile CreateTextFormFile(string fileName)
    {
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("not-image"));
        return new FormFile(stream, 0, stream.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/plain"
        };
    }
}
