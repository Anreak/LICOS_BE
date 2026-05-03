using FluentAssertions;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_45_CertificateServiceTests
{
    private readonly Mock<ICertificateRepository> _certificateRepositoryMock;
    private readonly Mock<IMediaService> _mediaServiceMock;
    private readonly CertificateService _service;

    public NO_45_CertificateServiceTests()
    {
        _certificateRepositoryMock = new Mock<ICertificateRepository>();
        _mediaServiceMock = new Mock<IMediaService>();
        var prizeRepositoryMock = new Mock<IPrizeRepository>();
        var teamRepositoryMock = new Mock<ITeamRepository>();
        var configurationMock = new Mock<IConfiguration>();
        var notificationServiceMock = new Mock<INotificationService>();
        var competitionRepositoryMock = new Mock<ICompetitionRepository>();

        _service = new CertificateService(
            _certificateRepositoryMock.Object,
            _mediaServiceMock.Object,
            prizeRepositoryMock.Object,
            teamRepositoryMock.Object,
            configurationMock.Object,
            notificationServiceMock.Object,
            competitionRepositoryMock.Object);
    }

    [Fact]
    public async Task CreateTemplateAsync_BackgroundFileIsNull_ThrowsArgumentException()
    {
        // Arrange
        var template = CreateTemplate();
        var fields = new List<CertTemplateField>();

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, null);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Cần có ảnh nền để tạo mẫu chứng chỉ.");
        _mediaServiceMock.Verify(x => x.UploadMediaAsync(It.IsAny<IFormFile>()), Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_BackgroundFileLengthIsZero_ThrowsArgumentException()
    {
        // Arrange
        var template = CreateTemplate();
        var fields = new List<CertTemplateField>();
        var backgroundFile = CreateBackgroundFile(0);

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Cần có ảnh nền để tạo mẫu chứng chỉ.");
        _mediaServiceMock.Verify(x => x.UploadMediaAsync(It.IsAny<IFormFile>()), Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_TemplateNameExceeds200Characters_ThrowsArgumentException()
    {
        // Arrange
        var template = CreateTemplate();
        template.TemplateName = new string('a', 201);
        var fields = new List<CertTemplateField>();
        var backgroundFile = CreateBackgroundFile();

        _mediaServiceMock
            .Setup(x => x.UploadMediaAsync(backgroundFile.Object))
            .ReturnsAsync(new licos_be.DTOs.CompetitionMediaUploadResultDto { MediaId = Guid.NewGuid() });

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Tên mẫu không được vượt quá 200 ký tự.");
        _mediaServiceMock.Verify(x => x.UploadMediaAsync(backgroundFile.Object), Times.Once);
        _certificateRepositoryMock.Verify(
            x => x.TemplateNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_DescriptionExceeds1000Characters_ThrowsArgumentException()
    {
        // Arrange
        var template = CreateTemplate();
        template.Description = new string('d', 1001);
        var fields = new List<CertTemplateField>();
        var backgroundFile = CreateBackgroundFile();

        _mediaServiceMock
            .Setup(x => x.UploadMediaAsync(backgroundFile.Object))
            .ReturnsAsync(new licos_be.DTOs.CompetitionMediaUploadResultDto { MediaId = Guid.NewGuid() });

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Mô tả không được vượt quá 1000 ký tự.");
        _mediaServiceMock.Verify(x => x.UploadMediaAsync(backgroundFile.Object), Times.Once);
        _certificateRepositoryMock.Verify(
            x => x.TemplateNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_FieldNameExceeds50Characters_ThrowsArgumentException()
    {
        // Arrange
        var template = CreateTemplate();
        var fields = new List<CertTemplateField>
        {
            new() { FieldName = new string('f', 51), Style = "font-size:12px;" }
        };
        var backgroundFile = CreateBackgroundFile();

        _mediaServiceMock
            .Setup(x => x.UploadMediaAsync(backgroundFile.Object))
            .ReturnsAsync(new licos_be.DTOs.CompetitionMediaUploadResultDto { MediaId = Guid.NewGuid() });

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be($"Tên trường '{fields[0].FieldName}' vượt quá 50 ký tự.");
        _certificateRepositoryMock.Verify(
            x => x.TemplateNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_FieldStyleExceeds500Characters_ThrowsArgumentException()
    {
        // Arrange
        var template = CreateTemplate();
        var fields = new List<CertTemplateField>
        {
            new() { FieldName = "RecipientName", Style = new string('s', 501) }
        };
        var backgroundFile = CreateBackgroundFile();

        _mediaServiceMock
            .Setup(x => x.UploadMediaAsync(backgroundFile.Object))
            .ReturnsAsync(new licos_be.DTOs.CompetitionMediaUploadResultDto { MediaId = Guid.NewGuid() });

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Kiểu hiển thị của trường 'RecipientName' vượt quá 500 ký tự.");
        _certificateRepositoryMock.Verify(
            x => x.TemplateNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_TemplateNameAlreadyExists_ThrowsException()
    {
        // Arrange
        var template = CreateTemplate();
        var fields = new List<CertTemplateField>();
        var backgroundFile = CreateBackgroundFile();

        _mediaServiceMock
            .Setup(x => x.UploadMediaAsync(backgroundFile.Object))
            .ReturnsAsync(new licos_be.DTOs.CompetitionMediaUploadResultDto { MediaId = Guid.NewGuid() });

        _certificateRepositoryMock
            .Setup(x => x.TemplateNameExistsAsync(template.CreatedByUserId, template.TemplateName, null))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be($"Mẫu có tên '{template.TemplateName}' đã tồn tại.");
        _certificateRepositoryMock.Verify(x => x.AddTemplateAsync(It.IsAny<CertificateTemplate>()), Times.Never);
        _certificateRepositoryMock.Verify(x => x.AddFieldsBatchAsync(It.IsAny<IEnumerable<CertTemplateField>>()), Times.Never);
    }

    [Fact]
    public async Task CreateTemplateAsync_ValidInput_CreatesTemplateAndFieldsAndReturnsTemplateId()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var template = CreateTemplate();
        template.CertificateTemplateId = templateId;

        var fields = new List<CertTemplateField>
        {
            new() { FieldName = "RecipientName", Style = "font-size:24px;" },
            new() { FieldName = "PrizeName", Style = "font-weight:bold;" }
        };

        var uploadedMediaId = Guid.NewGuid();
        var backgroundFile = CreateBackgroundFile();

        _mediaServiceMock
            .Setup(x => x.UploadMediaAsync(backgroundFile.Object))
            .ReturnsAsync(new licos_be.DTOs.CompetitionMediaUploadResultDto { MediaId = uploadedMediaId });

        _certificateRepositoryMock
            .Setup(x => x.TemplateNameExistsAsync(template.CreatedByUserId, template.TemplateName, null))
            .ReturnsAsync(false);

        // Act
        var result = await _service.CreateTemplateAsync(template, fields, backgroundFile.Object);

        // Assert
        result.Should().Be(templateId);
        template.BackgroundMediaId.Should().Be(uploadedMediaId);
        fields.Should().OnlyContain(x => x.TemplateId == templateId);

        _certificateRepositoryMock.Verify(x => x.AddTemplateAsync(template), Times.Once);
        _certificateRepositoryMock.Verify(x => x.AddFieldsBatchAsync(It.Is<IEnumerable<CertTemplateField>>(x => x.Count() == 2)), Times.Once);
        _certificateRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Exactly(2));
    }

    private static Mock<IFormFile> CreateBackgroundFile(long length = 10)
    {
        var backgroundFileMock = new Mock<IFormFile>();
        backgroundFileMock.Setup(x => x.Length).Returns(length);
        return backgroundFileMock;
    }

    private static CertificateTemplate CreateTemplate()
    {
        return new CertificateTemplate
        {
            CertificateTemplateId = Guid.NewGuid(),
            TemplateCode = "TPL-001",
            TemplateName = "Template",
            Description = "Description",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }
}
