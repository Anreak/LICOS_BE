using FluentAssertions;
using licos_be.Constants;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Licos_BE_Test.Services
{
    public class PrizeServiceTests
    {
        private readonly Mock<IPrizeRepository> _prizeRepoMock;
        private readonly Mock<IOfficialScoreRepository> _officialScoreRepoMock;
        private readonly Mock<ICompetitionRepository> _competitionRepoMock;
        private readonly Mock<ILogger<PrizeService>> _loggerMock;
        private readonly PrizeService _service;

        public PrizeServiceTests()
        {
            _prizeRepoMock = new Mock<IPrizeRepository>();
            _officialScoreRepoMock = new Mock<IOfficialScoreRepository>();
            _competitionRepoMock = new Mock<ICompetitionRepository>();
            _loggerMock = new Mock<ILogger<PrizeService>>();
            _service = new PrizeService(
                _prizeRepoMock.Object, 
                _officialScoreRepoMock.Object, 
                _competitionRepoMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public async Task AddPrizeAsync_EmptyPrizeName_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto { PrizeName = "", CompetitionId = compId };
            _competitionRepoMock.Setup(r => r.GetByIdAsync(compId)).ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Vui lòng điền đầy đủ tên giải thưởng.");
        }

        [Fact]
        public async Task AddPrizeAsync_CompetitionLocked_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto { PrizeName = "New Prize", CompetitionId = compId };
            _competitionRepoMock.Setup(r => r.GetByIdAsync(compId)).ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddMinutes(-5) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Không thể chỉnh sửa hoặc thêm giải thưởng sau khi cuộc thi đã mở đăng ký.");
        }

        [Fact]
        public async Task AddPrizeAsync_TooManyWinnerPrizes_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto { PrizeName = "Grand Prize", CompetitionId = compId, RankFrom = 1 };
            
            _competitionRepoMock.Setup(r => r.GetByIdAsync(compId)).ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });
            var existingPrizes = Enumerable.Range(1, 10).Select(i => TestEntityBuilder.MakePrize(Guid.NewGuid(), compId, $"Prize {i}", i, i)).ToList();
            _prizeRepoMock.Setup(r => r.GetPrizesByCompetitionIdAsync(compId)).ReturnsAsync(existingPrizes);

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Một cuộc thi không được có quá 10 giải thưởng cho người chiến thắng.");
        }

        [Fact]
        public async Task AddPrizeAsync_Success_ReturnsSuccess()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto 
            { 
                PrizeName = "Gold Prize", 
                CompetitionId = compId, 
                RankFrom = 1,
                Rewards = new List<CreatePrizeRewardDto> { new CreatePrizeRewardDto { RewardName = "Trophy" } }
            };
            
            _competitionRepoMock.Setup(r => r.GetByIdAsync(compId)).ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });
            _prizeRepoMock.Setup(r => r.GetPrizesByCompetitionIdAsync(compId)).ReturnsAsync(new List<Prize>());

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeTrue();
            result.Message.Should().Be("Lưu giải thưởng thành công!");
            _prizeRepoMock.Verify(r => r.AddPrizeAsync(It.IsAny<Prize>()), Times.Once);
            _prizeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdatePrizeAsync_NotFound_ReturnsError()
        {
            // Arrange
            var prizeId = Guid.NewGuid();
            _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync((Prize)null);

            // Act
            var result = await _service.UpdatePrizeAsync(prizeId, new UpdatePrizeDto());

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Không tìm thấy giải thưởng.");
        }

        [Fact]
        public async Task UpdatePrizeAsync_CompetitionLocked_ReturnsError()
        {
            // Arrange
            var prizeId = Guid.NewGuid();
            var compId = Guid.NewGuid();
            var prize = new Prize { PrizeId = prizeId, CompetitionId = compId };
            
            _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync(prize);
            _competitionRepoMock.Setup(r => r.GetByIdAsync(compId)).ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddHours(-1) });

            // Act
            var result = await _service.UpdatePrizeAsync(prizeId, new UpdatePrizeDto { PrizeName = "Updated" });

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Không thể chỉnh sửa hoặc thêm giải thưởng sau khi cuộc thi đã mở đăng ký.");
        }

        [Fact]
        public async Task DeletePrizeAsync_CompetitionLocked_ReturnsError()
        {
            // Arrange
            var prizeId = Guid.NewGuid();
            var compId = Guid.NewGuid();
            var prize = new Prize { PrizeId = prizeId, CompetitionId = compId };
            
            _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync(prize);
            _competitionRepoMock.Setup(r => r.GetByIdAsync(compId)).ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddHours(-1) });

            // Act
            var result = await _service.DeletePrizeAsync(prizeId);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Không thể chỉnh sửa hoặc thêm giải thưởng sau khi cuộc thi đã mở đăng ký.");
        }

        [Fact]
        public async Task ConfirmAwardAsync_NoSourceAwards_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            _prizeRepoMock.Setup(r => r.GetPrizeAwardsByCompetitionIdAsync(compId)).ReturnsAsync(new List<PrizeAward>());
            var dto = new ConfirmAwardDto { CompetitionId = compId, UrlImage = "img.jpg" };

            // Act
            var result = await _service.ConfirmAwardAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Chưa có giải thưởng nào được tạo cho cuộc thi này. Vui lòng kiểm tra lại.");
        }

        [Fact]
        public async Task ConfirmAwardAsync_AlreadyConfirmed_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var awards = new List<PrizeAward> { new PrizeAward { CompetitionId = compId, UrlImage = "existing.jpg" } };
            _prizeRepoMock.Setup(r => r.GetPrizeAwardsByCompetitionIdAsync(compId)).ReturnsAsync(awards);
            var dto = new ConfirmAwardDto { CompetitionId = compId, UrlImage = "new.jpg" };

            // Act
            var result = await _service.ConfirmAwardAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Cuộc thi này đã được xác nhận trao giải trước đó.");
        }

        [Fact]
        public async Task ConfirmAwardAsync_MissingImage_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var awards = new List<PrizeAward> { new PrizeAward { CompetitionId = compId } };
            _prizeRepoMock.Setup(r => r.GetPrizeAwardsByCompetitionIdAsync(compId)).ReturnsAsync(awards);
            var dto = new ConfirmAwardDto { CompetitionId = compId, UrlImage = "" };

            // Act
            var result = await _service.ConfirmAwardAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Vui lòng tải lên ít nhất một ảnh minh chứng trao giải.");
        }

        [Fact]
        public async Task ConfirmAwardAsync_Success_ReturnsSuccess()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var awards = new List<PrizeAward> { new PrizeAward { CompetitionId = compId } };
            _prizeRepoMock.Setup(r => r.GetPrizeAwardsByCompetitionIdAsync(compId)).ReturnsAsync(awards);
            var dto = new ConfirmAwardDto { CompetitionId = compId, UrlImage = "img.jpg", AwardedByUserId = Guid.NewGuid() };

            // Act
            var result = await _service.ConfirmAwardAsync(dto);

            // Assert
            result.Success.Should().BeTrue();
            result.Message.Should().Be("Xác nhận trao giải thành công.");
            _prizeRepoMock.Verify(r => r.UpdatePrizeAwardsUrlImageAsync(compId, dto.UrlImage, dto.AwardedByUserId), Times.Once);
            _prizeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task AwardPrizesAsync_AlreadyAwarded_DoesNothing()
        {
            // Arrange
            var compId = Guid.NewGuid();
            _prizeRepoMock.Setup(r => r.GetPrizeAwardsByCompetitionIdAsync(compId)).ReturnsAsync(new List<PrizeAward> { new PrizeAward() });

            // Act
            await _service.AwardPrizesAsync(compId);

            // Assert
            _prizeRepoMock.Verify(r => r.AddPrizeAwardBatchAsync(It.IsAny<IEnumerable<PrizeAward>>()), Times.Never);
        }

        [Fact]
        public async Task AwardPrizesAsync_Success_AwardsPrizesBasedOnRank()
        {
            // Arrange
            var compId = Guid.NewGuid();
            _prizeRepoMock.Setup(r => r.GetPrizeAwardsByCompetitionIdAsync(compId)).ReturnsAsync(new List<PrizeAward>());

            var subId1 = Guid.NewGuid();
            var subId2 = Guid.NewGuid();
            var scores = new List<OfficialScore>
            {
                TestEntityBuilder.MakeOfficialScore(Guid.NewGuid(), compId, subId1, 95, 1),
                TestEntityBuilder.MakeOfficialScore(Guid.NewGuid(), compId, subId2, 85, 2)
            };
            // Mock inclusion of Submission in OfficialScore setup if needed, 
            // but in AwardPrizesAsync it uses recipient.Submission.
            foreach(var s in scores) { 
                s.Submission = new Submission { SubmissionId = s.SubmissionId, TeamId = Guid.NewGuid() }; 
            }

            _officialScoreRepoMock.Setup(r => r.GetByCompetitionIdAsync(compId)).ReturnsAsync(scores);

            var prizes = new List<Prize>
            {
                TestEntityBuilder.MakePrize(Guid.NewGuid(), compId, "Winner", 1, 1),
                TestEntityBuilder.MakePrize(Guid.NewGuid(), compId, "Runner up", 2, 2)
            };
            _prizeRepoMock.Setup(r => r.GetPrizesByCompetitionIdAsync(compId)).ReturnsAsync(prizes);

            // Act
            await _service.AwardPrizesAsync(compId);

            // Assert
            _prizeRepoMock.Verify(r => r.AddPrizeAwardBatchAsync(It.Is<IEnumerable<PrizeAward>>(list => list.Count() == 2)), Times.Once);
            _prizeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
        }
    }
}
