using FluentAssertions;
using licos_be.DTOs;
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

public class NO_45_CertificateServiceUpdateTemplateTests
{
    private readonly Mock<ICertificateRepository> _certificateRepositoryMock;
    private readonly Mock<IMediaService> _mediaServiceMock;
    private readonly CertificateService _service;

    public NO_45_CertificateServiceUpdateTemplateTests()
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
    public async Task UpdateTemplateAsync_TemplateNotFound_ThrowsException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var templateDto = CreateTemplate("Updated");
        var fields = new List<CertTemplateField>();

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync((CertificateTemplate?)null);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, fields, null);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be("Không tìm thấy mẫu");
    }

    [Fact]
    public async Task UpdateTemplateAsync_TemplateLockedByIssuedCertificate_ThrowsInvalidOperationException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateTemplate("Existing");
        existing.IssuedCertificates.Add(new IssuedCertificate());
        var templateDto = CreateTemplate("Updated");

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, [], null);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _certificateRepositoryMock.Verify(x => x.TemplateNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTemplateAsync_TemplateNameTooLong_ThrowsArgumentException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateUnlockedExistingTemplate();
        var templateDto = CreateTemplate(new string('n', 201));

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, [], null);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Tên mẫu không được vượt quá 200 ký tự.");
    }

    [Fact]
    public async Task UpdateTemplateAsync_DescriptionTooLong_ThrowsArgumentException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateUnlockedExistingTemplate();
        var templateDto = CreateTemplate("Updated");
        templateDto.Description = new string('d', 1001);

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, [], null);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Mô tả không được vượt quá 1000 ký tự.");
    }

    [Fact]
    public async Task UpdateTemplateAsync_FieldNameTooLong_ThrowsArgumentException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateUnlockedExistingTemplate();
        var templateDto = CreateTemplate("Updated");
        var fields = new List<CertTemplateField>
        {
            new() { FieldName = new string('f', 51), Style = "font-size:12px;" }
        };

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, fields, null);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be($"Tên trường '{fields[0].FieldName}' vượt quá 50 ký tự.");
    }

    [Fact]
    public async Task UpdateTemplateAsync_FieldStyleTooLong_ThrowsArgumentException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateUnlockedExistingTemplate();
        var templateDto = CreateTemplate("Updated");
        var fields = new List<CertTemplateField>
        {
            new() { FieldName = "RecipientName", Style = new string('s', 501) }
        };

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, fields, null);

        // Assert
        var exception = await act.Should().ThrowAsync<ArgumentException>();
        exception.Which.Message.Should().Be("Kiểu hiển thị của trường 'RecipientName' vượt quá 500 ký tự.");
    }

    [Fact]
    public async Task UpdateTemplateAsync_TemplateNameAlreadyExists_ThrowsException()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateUnlockedExistingTemplate();
        var templateDto = CreateTemplate("Duplicated");

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        _certificateRepositoryMock
            .Setup(x => x.TemplateNameExistsAsync(existing.CreatedByUserId, templateDto.TemplateName, templateId))
            .ReturnsAsync(true);

        // Act
        Func<Task> act = async () => await _service.UpdateTemplateAsync(templateId, templateDto, [], null);

        // Assert
        var exception = await act.Should().ThrowAsync<Exception>();
        exception.Which.Message.Should().Be($"Mẫu có tên '{templateDto.TemplateName}' đã tồn tại.");
    }

    [Fact]
    public async Task UpdateTemplateAsync_BackgroundFileIsNull_UpdatesTemplateWithoutMediaOperations()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var existing = CreateUnlockedExistingTemplate();
        existing.BackgroundMediaId = Guid.NewGuid();
        var originalBackgroundMediaId = existing.BackgroundMediaId;

        var templateDto = CreateTemplate("Updated Name");
        templateDto.Description = "Updated Description";
        templateDto.IsActive = false;

        var fields = new List<CertTemplateField>
        {
            new() { FieldName = "Winner", Style = "font-size:12px;" },
            new() { FieldName = "Prize", Style = "font-size:10px;" }
        };

        var beforeUpdate = DateTime.UtcNow;

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        _certificateRepositoryMock
            .Setup(x => x.TemplateNameExistsAsync(existing.CreatedByUserId, templateDto.TemplateName, templateId))
            .ReturnsAsync(false);

        // Act
        await _service.UpdateTemplateAsync(templateId, templateDto, fields, null);

        // Assert
        existing.TemplateName.Should().Be(templateDto.TemplateName);
        existing.Description.Should().Be(templateDto.Description);
        existing.IsActive.Should().BeFalse();
        existing.BackgroundMediaId.Should().Be(originalBackgroundMediaId);
        existing.UpdatedAt.Should().BeOnOrAfter(beforeUpdate);

        fields.Should().OnlyContain(x => x.TemplateId == templateId);

        _mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(It.IsAny<Guid>()), Times.Never);
        _mediaServiceMock.Verify(x => x.UploadImageStreamAsync(It.IsAny<Guid>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
        _certificateRepositoryMock.Verify(x => x.RemoveFieldsByTemplateIdAsync(templateId), Times.Once);
        _certificateRepositoryMock.Verify(x => x.AddFieldsBatchAsync(It.Is<IEnumerable<CertTemplateField>>(x => x.Count() == 2)), Times.Once);
        _certificateRepositoryMock.Verify(x => x.UpdateTemplateAsync(existing), Times.Once);
        _certificateRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateTemplateAsync_BackgroundFileProvidedWithExistingBackground_DeletesOldMediaAndUploadsNewBackground()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var oldMediaId = Guid.NewGuid();
        var newMediaId = Guid.NewGuid();

        var existing = CreateUnlockedExistingTemplate();
        existing.BackgroundMediaId = oldMediaId;

        var templateDto = CreateTemplate("Updated Name");
        var fields = new List<CertTemplateField>
        {
            new() { FieldName = "Winner", Style = "font-size:12px;" }
        };

        using var stream = new MemoryStream([1, 2, 3]);
        var backgroundFileMock = new Mock<IFormFile>();
        backgroundFileMock.Setup(x => x.OpenReadStream()).Returns(stream);
        backgroundFileMock.Setup(x => x.FileName).Returns("background.jpg");

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        _certificateRepositoryMock
            .Setup(x => x.TemplateNameExistsAsync(existing.CreatedByUserId, templateDto.TemplateName, templateId))
            .ReturnsAsync(false);

        _mediaServiceMock
            .Setup(x => x.UploadImageStreamAsync(Guid.Empty, stream, "background.jpg", "CERT_BACKGROUND"))
            .ReturnsAsync(new CompetitionMediaUploadResultDto { MediaId = newMediaId });

        // Act
        await _service.UpdateTemplateAsync(templateId, templateDto, fields, backgroundFileMock.Object);

        // Assert
        existing.BackgroundMediaId.Should().Be(newMediaId);
        fields.Should().OnlyContain(x => x.TemplateId == templateId);

        _mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(oldMediaId), Times.Once);
        _mediaServiceMock.Verify(x => x.UploadImageStreamAsync(Guid.Empty, stream, "background.jpg", "CERT_BACKGROUND"), Times.Once);
        _certificateRepositoryMock.Verify(x => x.RemoveFieldsByTemplateIdAsync(templateId), Times.Once);
        _certificateRepositoryMock.Verify(x => x.AddFieldsBatchAsync(It.Is<IEnumerable<CertTemplateField>>(x => x.Count() == 1)), Times.Once);
        _certificateRepositoryMock.Verify(x => x.UpdateTemplateAsync(existing), Times.Once);
        _certificateRepositoryMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateTemplateAsync_BackgroundFileProvidedWithoutExistingBackground_UploadsNewBackgroundWithoutDelete()
    {
        // Arrange
        var templateId = Guid.NewGuid();
        var newMediaId = Guid.NewGuid();

        var existing = CreateUnlockedExistingTemplate();
        existing.BackgroundMediaId = null;

        var templateDto = CreateTemplate("Updated Name");

        using var stream = new MemoryStream([10, 20, 30]);
        var backgroundFileMock = new Mock<IFormFile>();
        backgroundFileMock.Setup(x => x.OpenReadStream()).Returns(stream);
        backgroundFileMock.Setup(x => x.FileName).Returns("new-background.jpg");

        _certificateRepositoryMock
            .Setup(x => x.GetTemplateByIdAsync(templateId))
            .ReturnsAsync(existing);

        _certificateRepositoryMock
            .Setup(x => x.TemplateNameExistsAsync(existing.CreatedByUserId, templateDto.TemplateName, templateId))
            .ReturnsAsync(false);

        _mediaServiceMock
            .Setup(x => x.UploadImageStreamAsync(Guid.Empty, stream, "new-background.jpg", "CERT_BACKGROUND"))
            .ReturnsAsync(new CompetitionMediaUploadResultDto { MediaId = newMediaId });

        // Act
        await _service.UpdateTemplateAsync(templateId, templateDto, [], backgroundFileMock.Object);

        // Assert
        existing.BackgroundMediaId.Should().Be(newMediaId);
        _mediaServiceMock.Verify(x => x.DeleteCompetitionMediaAsync(It.IsAny<Guid>()), Times.Never);
        _mediaServiceMock.Verify(x => x.UploadImageStreamAsync(Guid.Empty, stream, "new-background.jpg", "CERT_BACKGROUND"), Times.Once);
    }

    private static CertificateTemplate CreateUnlockedExistingTemplate()
    {
        return new CertificateTemplate
        {
            CertificateTemplateId = Guid.NewGuid(),
            TemplateCode = "TPL-EXISTING",
            TemplateName = "Existing",
            Description = "Existing description",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            UpdatedAt = DateTime.UtcNow.AddDays(-1),
            IsActive = true,
            IssuedCertificates = new List<IssuedCertificate>(),
            Prizes = new List<Prize>()
        };
    }

    private static CertificateTemplate CreateTemplate(string templateName)
    {
        return new CertificateTemplate
        {
            CertificateTemplateId = Guid.NewGuid(),
            TemplateCode = "TPL-001",
            TemplateName = templateName,
            Description = "Description",
            CreatedByUserId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }
}
