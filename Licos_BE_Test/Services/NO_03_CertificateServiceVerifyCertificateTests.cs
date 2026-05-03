using FluentAssertions;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Services;
using licos_be.Models;
using Microsoft.Extensions.Configuration;
using Moq;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.IRepositories;

namespace Licos_BE_Test.Services
{
    public class NO_03_CertificateServiceVerifyCertificateTests
    {
        private readonly Mock<ICertificateRepository> _certificateRepositoryMock;
        private readonly Mock<IMediaService> _mediaServiceMock;
        private readonly Mock<IPrizeRepository> _prizeRepositoryMock;
        private readonly Mock<ITeamRepository> _teamRepositoryMock;
        private readonly Mock<IConfiguration> _configurationMock;
        private readonly Mock<INotificationService> _notificationMock;
        private readonly Mock<ICompetitionRepository> _competitionRepositoryMock;
        private readonly CertificateService _service;

        public NO_03_CertificateServiceVerifyCertificateTests()
        {
            _certificateRepositoryMock = new Mock<ICertificateRepository>();
            _mediaServiceMock = new Mock<IMediaService>();
            _prizeRepositoryMock = new Mock<IPrizeRepository>();
            _teamRepositoryMock = new Mock<ITeamRepository>();
            _configurationMock = new Mock<IConfiguration>();
            _notificationMock = new Mock<INotificationService>();
            _competitionRepositoryMock = new Mock<ICompetitionRepository>();

            _service = new CertificateService(
                _certificateRepositoryMock.Object,
                _mediaServiceMock.Object,
                _prizeRepositoryMock.Object,
                _teamRepositoryMock.Object,
                _configurationMock.Object,
                _notificationMock.Object,
                _competitionRepositoryMock.Object);
        }

        [Fact]
        public async Task VerifyCertificateAsync_IssuedCertificateNotFound_ReturnsNull()
        {
            // Arrange
            const string certificateCode = "CERT-001";
            _certificateRepositoryMock
                .Setup(x => x.GetIssuedCertificateByUuidAsync(certificateCode))
                .ReturnsAsync((IssuedCertificate?)null);

            // Act
            var result = await _service.VerifyCertificateAsync(certificateCode);

            // Assert
            result.Should().BeNull();
            _certificateRepositoryMock.Verify(
                x => x.GetIssuedCertificateByUuidAsync(certificateCode),
                Times.Once);
        }

        [Fact]
        public async Task VerifyCertificateAsync_IndividualRecipient_ReturnsMappedVerificationDataWithoutTeamMembers()
        {
            // Arrange
            const string certificateCode = "CERT-IND";
            var issuedAt = new DateTime(2025, 1, 1, 10, 30, 0, DateTimeKind.Utc);
            var issuedCertificate = new IssuedCertificate
            {
                IssuedToName = "John Doe",
                User = new User { Email = "john@example.com" },
                IssuedAt = issuedAt,
                Competition = new Competition { Title = "Innovation Contest" },
                CertificateTemplate = new CertificateTemplate { TemplateName = "Gold Template" },
                FileUrl = "https://example.com/certificates/CERT-IND.pdf",
                RecipientTypeCode = "INDIVIDUAL"
            };

            _certificateRepositoryMock
                .Setup(x => x.GetIssuedCertificateByUuidAsync(certificateCode))
                .ReturnsAsync(issuedCertificate);

            // Act
            var result = await _service.VerifyCertificateAsync(certificateCode);

            // Assert
            result.Should().NotBeNull();

            var json = JsonSerializer.Serialize(result);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            root.GetProperty("IssuedToName").GetString().Should().Be("John Doe");
            root.GetProperty("RecipientEmail").GetString().Should().Be("john@example.com");
            root.GetProperty("IssuedAt").GetDateTime().Should().Be(issuedAt);
            root.GetProperty("CompetitionTitle").GetString().Should().Be("Innovation Contest");
            root.GetProperty("TemplateName").GetString().Should().Be("Gold Template");
            root.GetProperty("FileUrl").GetString().Should().Be("https://example.com/certificates/CERT-IND.pdf");
            root.GetProperty("RecipientTypeCode").GetString().Should().Be("INDIVIDUAL");
            root.GetProperty("TeamMembers").ValueKind.Should().Be(JsonValueKind.Null);
        }

        [Fact]
        public async Task VerifyCertificateAsync_TeamRecipientWithTeamMembers_ReturnsMappedVerificationDataWithTeamMembers()
        {
            // Arrange
            const string certificateCode = "CERT-TEAM";
            var issuedAt = new DateTime(2025, 2, 15, 8, 0, 0, DateTimeKind.Utc);

            var teamMembers = new List<TeamMember>
            {
                new TeamMember
                {
                    User = new User
                    {
                        FullName = "Alice Nguyen",
                        Email = "alice@example.com"
                    }
                },
                new TeamMember
                {
                    User = new User
                    {
                        FullName = "Bob Tran",
                        Email = "bob@example.com"
                    }
                }
            };

            var issuedCertificate = new IssuedCertificate
            {
                IssuedToName = "Team Alpha",
                User = null,
                IssuedAt = issuedAt,
                Competition = new Competition { Title = "Team Hackathon" },
                CertificateTemplate = new CertificateTemplate { TemplateName = "Team Winner Template" },
                FileUrl = "https://example.com/certificates/CERT-TEAM.pdf",
                RecipientTypeCode = "TEAM",
                Team = new Team
                {
                    TeamMembers = teamMembers
                }
            };

            _certificateRepositoryMock
                .Setup(x => x.GetIssuedCertificateByUuidAsync(certificateCode))
                .ReturnsAsync(issuedCertificate);

            // Act
            var result = await _service.VerifyCertificateAsync(certificateCode);

            // Assert
            result.Should().NotBeNull();

            var json = JsonSerializer.Serialize(result);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            root.GetProperty("IssuedToName").GetString().Should().Be("Team Alpha");
            root.GetProperty("RecipientEmail").ValueKind.Should().Be(JsonValueKind.Null);
            root.GetProperty("IssuedAt").GetDateTime().Should().Be(issuedAt);
            root.GetProperty("CompetitionTitle").GetString().Should().Be("Team Hackathon");
            root.GetProperty("TemplateName").GetString().Should().Be("Team Winner Template");
            root.GetProperty("FileUrl").GetString().Should().Be("https://example.com/certificates/CERT-TEAM.pdf");
            root.GetProperty("RecipientTypeCode").GetString().Should().Be("TEAM");

            var teamMembersElement = root.GetProperty("TeamMembers");
            teamMembersElement.ValueKind.Should().Be(JsonValueKind.Array);
            teamMembersElement.GetArrayLength().Should().Be(2);
            teamMembersElement[0].GetProperty("FullName").GetString().Should().Be("Alice Nguyen");
            teamMembersElement[0].GetProperty("Email").GetString().Should().Be("alice@example.com");
            teamMembersElement[1].GetProperty("FullName").GetString().Should().Be("Bob Tran");
            teamMembersElement[1].GetProperty("Email").GetString().Should().Be("bob@example.com");
        }

        [Fact]
        public async Task VerifyCertificateAsync_TeamRecipientWithoutTeam_ReturnsNullTeamMembers()
        {
            // Arrange
            const string certificateCode = "CERT-TEAM-NO-TEAM";
            var issuedCertificate = new IssuedCertificate
            {
                IssuedToName = "Team Missing",
                User = new User { Email = "contact@teammissing.org" },
                IssuedAt = DateTime.UtcNow,
                Competition = new Competition { Title = "Contest" },
                CertificateTemplate = new CertificateTemplate { TemplateName = "Template" },
                FileUrl = "https://example.com/certificates/CERT-TEAM-NO-TEAM.pdf",
                RecipientTypeCode = "TEAM",
                Team = null
            };

            _certificateRepositoryMock
                .Setup(x => x.GetIssuedCertificateByUuidAsync(certificateCode))
                .ReturnsAsync(issuedCertificate);

            // Act
            var result = await _service.VerifyCertificateAsync(certificateCode);

            // Assert
            result.Should().NotBeNull();

            var json = JsonSerializer.Serialize(result);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            root.GetProperty("TeamMembers").ValueKind.Should().Be(JsonValueKind.Null);
            root.GetProperty("RecipientEmail").GetString().Should().Be("contact@teammissing.org");
        }
    }
}
