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
    public class NO_41_PrizeServiceAddPrizeTests
    {
        private readonly Mock<IPrizeRepository> _prizeRepoMock;
        private readonly Mock<IOfficialScoreRepository> _officialScoreRepoMock;
        private readonly Mock<ICompetitionRepository> _competitionRepoMock;
        private readonly Mock<ILogger<PrizeService>> _loggerMock;
        private readonly PrizeService _service;

        public NO_41_PrizeServiceAddPrizeTests()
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
        public async Task AddPrizeAsync_RankToLessThanRankFrom_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = "Prize",
                RankFrom = 5,
                RankTo = 4,
                Rewards = new List<CreatePrizeRewardDto>()
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Hạng kết thúc phải lớn hơn hoặc bằng hạng bắt đầu.");
        }

        [Fact]
        public async Task AddPrizeAsync_PrizeNameLengthGreaterThan200_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = new string('a', 201),
                Rewards = new List<CreatePrizeRewardDto>()
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Tên giải thưởng không được vượt quá 200 ký tự.");
        }

        [Fact]
        public async Task AddPrizeAsync_PrizeDescriptionLengthGreaterThan1000_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = "Prize",
                PrizeDescription = new string('d', 1001),
                Rewards = new List<CreatePrizeRewardDto>()
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Mô tả giải thưởng không được vượt quá 1000 ký tự.");
        }

        [Fact]
        public async Task AddPrizeAsync_RewardNameLengthGreaterThan200_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = "Prize",
                Rewards = new List<CreatePrizeRewardDto>
                {
                    new() { RewardName = new string('r', 201) }
                }
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Tên phần thưởng không được vượt quá 200 ký tự.");
        }

        [Fact]
        public async Task AddPrizeAsync_RewardDescriptionLengthGreaterThan1000_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = "Prize",
                Rewards = new List<CreatePrizeRewardDto>
                {
                    new() { RewardName = "Reward", Description = new string('x', 1001) }
                }
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Mô tả phần thưởng không được vượt quá 1000 ký tự.");
        }

        [Fact]
        public async Task AddPrizeAsync_RepositoryThrowsException_ReturnsErrorMessage()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = "Prize",
                Rewards = new List<CreatePrizeRewardDto>()
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });
            _prizeRepoMock
                .Setup(r => r.AddPrizeAsync(It.IsAny<Prize>()))
                .ThrowsAsync(new Exception("db failure"));

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Lỗi khi thêm phần thưởng: db failure");
        }


        [Fact]
        public async Task AddPrizeAsync_RewardsCountGreaterThanFive_ReturnsError()
        {
            // Arrange
            var compId = Guid.NewGuid();
            var dto = new CreatePrizeDto
            {
                CompetitionId = compId,
                PrizeName = "Prize",
                Rewards = new List<CreatePrizeRewardDto>
                {
                    new(), new(), new(), new(), new(), new()
                }
            };

            _competitionRepoMock
                .Setup(r => r.GetByIdAsync(compId))
                .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddDays(1) });

            // Act
            var result = await _service.AddPrizeAsync(dto);

            // Assert
            result.Success.Should().BeFalse();
            result.Message.Should().Be("Một giải thưởng không được có quá 5 vật phẩm.");
        }

    }
}
