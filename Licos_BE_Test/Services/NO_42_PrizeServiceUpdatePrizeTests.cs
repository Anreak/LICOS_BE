using FluentAssertions;
using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using licos_be.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Licos_BE_Test.Services;

public class NO_42_PrizeServiceUpdatePrizeTests
{
    private readonly Mock<IPrizeRepository> _prizeRepoMock;
    private readonly Mock<IOfficialScoreRepository> _officialScoreRepoMock;
    private readonly Mock<ICompetitionRepository> _competitionRepoMock;
    private readonly Mock<ILogger<PrizeService>> _loggerMock;
    private readonly PrizeService _service;

    public NO_42_PrizeServiceUpdatePrizeTests()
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
    public async Task UpdatePrizeAsync_PrizeNotFound_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var dto = new UpdatePrizeDto
        {
            PrizeName = "Updated",
            Rewards = new List<CreatePrizeRewardDto>()
        };

        _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync((Prize?)null);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Không tìm thấy giải thưởng.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_CompetitionNotFound_ReturnsLockCheckMessage()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        var prize = CreatePrize(prizeId, competitionId);

        _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync(prize);
        _competitionRepoMock.Setup(r => r.GetByIdAsync(competitionId)).ReturnsAsync((Competition?)null);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Không tìm thấy cuộc thi.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_CompetitionAlreadyOpen_ReturnsLockCheckMessage()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        var prize = CreatePrize(prizeId, competitionId);

        _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync(prize);
        _competitionRepoMock
            .Setup(r => r.GetByIdAsync(competitionId))
            .ReturnsAsync(new Competition { RegistrationOpenAt = DateTime.UtcNow.AddMinutes(-1) });

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Không thể chỉnh sửa hoặc thêm giải thưởng sau khi cuộc thi đã mở đăng ký.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_PrizeNameIsWhitespace_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.PrizeName = "   ";

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Vui lòng điền đầy đủ tên giải thưởng.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_RewardsCountGreaterThanFive_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.Rewards = new List<CreatePrizeRewardDto> { new(), new(), new(), new(), new(), new() };

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Một giải thưởng không được có quá 5 vật phẩm.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_RankToLessThanRankFrom_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.RankFrom = 5;
        dto.RankTo = 4;

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Hạng kết thúc phải lớn hơn hoặc bằng hạng bắt đầu.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_PrizeNameLengthGreaterThan200_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.PrizeName = new string('a', 201);

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Tên giải thưởng không được vượt quá 200 ký tự.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_PrizeDescriptionLengthGreaterThan1000_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.PrizeDescription = new string('d', 1001);

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Mô tả giải thưởng không được vượt quá 1000 ký tự.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_RewardNameLengthGreaterThan200_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.Rewards =
        [
            new CreatePrizeRewardDto
            {
                RewardName = new string('r', 201)
            }
        ];

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Tên phần thưởng không được vượt quá 200 ký tự.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_RewardDescriptionLengthGreaterThan1000_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();
        dto.Rewards =
        [
            new CreatePrizeRewardDto
            {
                RewardName = "Reward",
                Description = new string('x', 1001)
            }
        ];

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Mô tả phần thưởng không được vượt quá 1000 ký tự.");
    }

    [Fact]
    public async Task UpdatePrizeAsync_ValidData_UpdatesPrizeAndReturnsSuccess()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var oldRewardId = Guid.NewGuid();
        var imageId = Guid.NewGuid();

        var prize = CreatePrize(prizeId, competitionId);
        prize.Rewards.Add(new PrizeReward { PrizeRewardId = oldRewardId, PrizeId = prizeId, RewardName = "Old", Quantity = 2 });

        var dto = new UpdatePrizeDto
        {
            PrizeName = "Updated Prize",
            PrizeDescription = "Updated Description",
            MonetaryValue = 1000000,
            CertificateTemplateId = Guid.NewGuid(),
            RankFrom = 1,
            RankTo = 2,
            Rewards =
            [
                new CreatePrizeRewardDto
                {
                    RewardName = " ",
                    Description = "Default name reward",
                    ImageId = imageId
                },
                new CreatePrizeRewardDto
                {
                    RewardName = "Custom Reward",
                    Description = "Custom description"
                }
            ]
        };

        _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync(prize);
        _competitionRepoMock.Setup(r => r.GetByIdAsync(competitionId)).ReturnsAsync(CreateUnlockedCompetition());

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeTrue();
        result.Message.Should().Be("Lưu giải thưởng thành công!");

        prize.PrizeName.Should().Be(dto.PrizeName);
        prize.PrizeDescription.Should().Be(dto.PrizeDescription);
        prize.MonetaryValue.Should().Be(dto.MonetaryValue);
        prize.CertificateTemplateId.Should().Be(dto.CertificateTemplateId);
        prize.RankFrom.Should().Be(dto.RankFrom);
        prize.RankTo.Should().Be(dto.RankTo);

        prize.Rewards.Should().HaveCount(2);
        prize.Rewards.Should().ContainSingle(r => r.RewardName == "Phần thưởng 1" && r.Description == "Default name reward" && r.Quantity == 1 && r.ImageId == imageId && r.PrizeId == prizeId);
        prize.Rewards.Should().ContainSingle(r => r.RewardName == "Custom Reward" && r.Description == "Custom description" && r.Quantity == 1 && r.PrizeId == prizeId);

        _prizeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdatePrizeAsync_SaveChangesThrows_ReturnsError()
    {
        // Arrange
        var prizeId = Guid.NewGuid();
        var competitionId = Guid.NewGuid();
        var dto = CreateValidDto();

        SetupFoundPrizeAndUnlockedCompetition(prizeId, competitionId);
        _prizeRepoMock.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new Exception("db failure"));

        // Act
        var result = await _service.UpdatePrizeAsync(prizeId, dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Lỗi khi cập nhật phần thưởng: db failure");
    }

    private void SetupFoundPrizeAndUnlockedCompetition(Guid prizeId, Guid competitionId)
    {
        _prizeRepoMock.Setup(r => r.GetPrizeByIdAsync(prizeId)).ReturnsAsync(CreatePrize(prizeId, competitionId));
        _competitionRepoMock.Setup(r => r.GetByIdAsync(competitionId)).ReturnsAsync(CreateUnlockedCompetition());
    }

    private static Prize CreatePrize(Guid prizeId, Guid competitionId)
    {
        return new Prize
        {
            PrizeId = prizeId,
            CompetitionId = competitionId,
            PrizeName = "Current Prize",
            CreatedAt = DateTime.UtcNow,
            Rewards = new List<PrizeReward>()
        };
    }

    private static Competition CreateUnlockedCompetition()
    {
        return new Competition
        {
            RegistrationOpenAt = DateTime.UtcNow.AddDays(1)
        };
    }

    private static UpdatePrizeDto CreateValidDto()
    {
        return new UpdatePrizeDto
        {
            PrizeName = "Valid Prize",
            Rewards = new List<CreatePrizeRewardDto>()
        };
    }
}
