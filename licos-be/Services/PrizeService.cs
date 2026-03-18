using licos_be.DTOs;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;

namespace licos_be.Services;

public class PrizeService : IPrizeService
{
    private readonly IPrizeRepository _prizeRepo;

    public PrizeService(IPrizeRepository prizeRepo)
    {
        _prizeRepo = prizeRepo;
    }

    public async Task<IEnumerable<PrizeDto>> GetPrizesForCompetitionAsync(Guid competitionId)
    {
        var prizes = await _prizeRepo.GetPrizesByCompetitionIdAsync(competitionId);
        return prizes.Select(p => new PrizeDto
        {
            PrizeId = p.PrizeId,
            CompetitionId = p.CompetitionId,
            PrizeName = p.PrizeName,
            PrizeDescription = p.PrizeDescription,
            MonetaryValue = p.MonetaryValue,
            CertificateTemplateId = p.CertificateTemplateId,
            RankFrom = p.RankFrom,
            RankTo = p.RankTo,
            Rewards = p.Rewards.Select(r => new PrizeRewardDto
            {
                PrizeRewardId = r.PrizeRewardId,
                RewardName = r.RewardName,
                Description = r.Description,
                Quantity = r.Quantity,
                ImageId = r.ImageId,
                ImageUrl = r.Image?.Url
            }).ToList()
        });
    }

    public async Task<BaseResponse<PrizeDto>> AddPrizeAsync(CreatePrizeDto dto)
    {
        // Validation: BR-PR-01 & A3
        if (string.IsNullOrWhiteSpace(dto.PrizeName) || 
            (string.IsNullOrWhiteSpace(dto.PrizeDescription) && dto.RankFrom == null))
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Vui l?ng ?i?n ??y ?? t?n ph?n th??ng v? ?i?u ki?n ??t gi?i." };
        }

        var prize = new Prize
        {
            PrizeId = Guid.NewGuid(),
            CompetitionId = dto.CompetitionId,
            PrizeName = dto.PrizeName,
            PrizeDescription = dto.PrizeDescription,
            MonetaryValue = dto.MonetaryValue,
            CertificateTemplateId = dto.CertificateTemplateId,
            RankFrom = dto.RankFrom,
            RankTo = dto.RankTo,
            CreatedAt = DateTime.UtcNow,
            Rewards = dto.Rewards.Select(r => new PrizeReward
            {
                PrizeRewardId = Guid.NewGuid(),
                RewardName = r.RewardName,
                Description = r.Description,
                Quantity = r.Quantity,
                ImageId = r.ImageId
            }).ToList()
        };

        await _prizeRepo.AddPrizeAsync(prize);
        await _prizeRepo.SaveChangesAsync();

        return new BaseResponse<PrizeDto> { Success = true, Message = "?? th?m ph?n th??ng m?i th?nh c?ng." };
    }

    public async Task<BaseResponse<PrizeDto>> UpdatePrizeAsync(Guid prizeId, UpdatePrizeDto dto)
    {
        var prize = await _prizeRepo.GetPrizeByIdAsync(prizeId);
        if (prize == null)
            return new BaseResponse<PrizeDto> { Success = false, Message = "Kh?ng t?m th?y ph?n th??ng." };

        // Validation: BR-PR-01 & A3
        if (string.IsNullOrWhiteSpace(dto.PrizeName) || 
            (string.IsNullOrWhiteSpace(dto.PrizeDescription) && dto.RankFrom == null))
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Vui l?ng ?i?n ??y ?? t?n ph?n th??ng v? ?i?u ki?n ??t gi?i." };
        }

        prize.PrizeName = dto.PrizeName;
        prize.PrizeDescription = dto.PrizeDescription;
        prize.MonetaryValue = dto.MonetaryValue;
        prize.CertificateTemplateId = dto.CertificateTemplateId;
        prize.RankFrom = dto.RankFrom;
        prize.RankTo = dto.RankTo;

        prize.Rewards.Clear();
        foreach (var r in dto.Rewards)
        {
            prize.Rewards.Add(new PrizeReward
            {
                PrizeRewardId = Guid.NewGuid(),
                PrizeId = prize.PrizeId,
                RewardName = r.RewardName,
                Description = r.Description,
                Quantity = r.Quantity,
                ImageId = r.ImageId
            });
        }

        await _prizeRepo.UpdatePrizeAsync(prize);
        await _prizeRepo.SaveChangesAsync();

        return new BaseResponse<PrizeDto> { Success = true, Message = "C?p nh?t th?ng tin ph?n th??ng th?nh c?ng." };
    }

    public async Task<BaseResponse<bool>> DeletePrizeAsync(Guid prizeId)
    {
        var prize = await _prizeRepo.GetPrizeByIdAsync(prizeId);
        if (prize == null)
            return new BaseResponse<bool> { Success = false, Message = "Kh?ng t?m th?y ph?n th??ng." };

        await _prizeRepo.RemovePrizeAsync(prize);
        await _prizeRepo.SaveChangesAsync();

        return new BaseResponse<bool> { Success = true, Message = "?? x?a ph?n th??ng kh?i danh s?ch." };
    }
}