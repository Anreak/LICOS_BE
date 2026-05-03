using FluentAssertions;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_12_CertificateServiceGetMyCertificatesTests
{
    private readonly Mock<ICertificateRepository> _certificateRepositoryMock;
    private readonly CertificateService _service;

    public NO_12_CertificateServiceGetMyCertificatesTests()
    {
        _certificateRepositoryMock = new Mock<ICertificateRepository>();
        var mediaServiceMock = new Mock<IMediaService>();
        var prizeRepositoryMock = new Mock<IPrizeRepository>();
        var teamRepositoryMock = new Mock<ITeamRepository>();
        var configurationMock = new Mock<IConfiguration>();
        var notificationServiceMock = new Mock<INotificationService>();
        var competitionRepositoryMock = new Mock<ICompetitionRepository>();

        _service = new CertificateService(
            _certificateRepositoryMock.Object,
            mediaServiceMock.Object,
            prizeRepositoryMock.Object,
            teamRepositoryMock.Object,
            configurationMock.Object,
            notificationServiceMock.Object,
            competitionRepositoryMock.Object);
    }

    [Fact]
    public async Task GetMyCertificatesAsync_RepositoryReturnsCertificates_MapsToCertificateCardDtos()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var issuedAt = new DateTime(2026, 1, 15, 9, 30, 0, DateTimeKind.Utc);

        var certificates = new List<IssuedCertificate>
        {
            new()
            {
                Competition = new Competition { Title = "Innovation Challenge" },
                PrizeAward = new PrizeAward { Prize = new Prize { PrizeName = "Giải Nhất" } },
                IssuedAt = issuedAt,
                FileUrl = "https://cdn/cert-1.jpg",
                CertificateCode = "CERT-001"
            },
            new()
            {
                Competition = new Competition { Title = "Open Contest" },
                PrizeAward = null,
                IssuedAt = issuedAt.AddDays(1),
                FileUrl = "https://cdn/cert-2.jpg",
                CertificateCode = "CERT-002"
            }
        };

        _certificateRepositoryMock
            .Setup(x => x.GetMyCertificatesByUserIdAsync(userId))
            .ReturnsAsync(certificates);

        // Act
        var result = (await _service.GetMyCertificatesAsync(userId)).ToList();

        // Assert
        result.Should().HaveCount(2);

        result[0].CompetitionName.Should().Be("Innovation Challenge");
        result[0].CertificateType.Should().Be("Giải Nhất");
        result[0].IssuedAt.Should().Be(issuedAt);
        result[0].ThumbnailUrl.Should().Be("https://cdn/cert-1.jpg");
        result[0].CertificateCode.Should().Be("CERT-001");

        result[1].CompetitionName.Should().Be("Open Contest");
        result[1].CertificateType.Should().Be("Người tham gia");
        result[1].IssuedAt.Should().Be(issuedAt.AddDays(1));
        result[1].ThumbnailUrl.Should().Be("https://cdn/cert-2.jpg");
        result[1].CertificateCode.Should().Be("CERT-002");

        _certificateRepositoryMock.Verify(x => x.GetMyCertificatesByUserIdAsync(userId), Times.Once);
    }

    [Fact]
    public async Task GetMyCertificatesAsync_PrizeAwardContainsNoPrize_ReturnsParticipantCertificateType()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var issuedAt = new DateTime(2026, 2, 20, 14, 0, 0, DateTimeKind.Utc);
        var certificates = new List<IssuedCertificate>
        {
            new()
            {
                Competition = new Competition { Title = "Community Event" },
                PrizeAward = new PrizeAward { Prize = null! },
                IssuedAt = issuedAt,
                FileUrl = null,
                CertificateCode = "CERT-003"
            }
        };

        _certificateRepositoryMock
            .Setup(x => x.GetMyCertificatesByUserIdAsync(userId))
            .ReturnsAsync(certificates);

        // Act
        var result = (await _service.GetMyCertificatesAsync(userId)).Single();

        // Assert
        result.CompetitionName.Should().Be("Community Event");
        result.CertificateType.Should().Be("Người tham gia");
        result.IssuedAt.Should().Be(issuedAt);
        result.ThumbnailUrl.Should().BeNull();
        result.CertificateCode.Should().Be("CERT-003");
    }

    [Fact]
    public async Task GetMyCertificatesAsync_RepositoryReturnsNoCertificates_ReturnsEmptyCollection()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _certificateRepositoryMock
            .Setup(x => x.GetMyCertificatesByUserIdAsync(userId))
            .ReturnsAsync(new List<IssuedCertificate>());

        // Act
        var result = await _service.GetMyCertificatesAsync(userId);

        // Assert
        result.Should().BeEmpty();
    }
}
