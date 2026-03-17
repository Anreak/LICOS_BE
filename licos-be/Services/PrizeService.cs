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
            PrizeCode = p.PrizeCode,
            PrizeName = p.PrizeName,
            PrizeTypeCode = p.PrizeTypeCode,
            PrizeDescription = p.PrizeDescription,
            RankFrom = p.RankFrom,
            RankTo = p.RankTo,
            Rewards = p.Rewards.Select(r => new PrizeRewardDto
            {
                PrizeRewardId = r.PrizeRewardId,
                RewardTypeCode = r.RewardTypeCode,
                RewardName = r.RewardName,
                Description = r.Description,
                Quantity = r.Quantity,
                MonetaryValue = r.MonetaryValue,
                ImageId = r.ImageId,
                ImageUrl = r.Image?.Url,
                CertificateTemplateId = r.CertificateTemplateId
            }).ToList()
        });
    }

    public async Task<BaseResponse<PrizeDto>> AddPrizeAsync(CreatePrizeDto dto)
    {
        // Validation: BR-PR-01 & A3
        if (string.IsNullOrWhiteSpace(dto.PrizeName) || 
            string.IsNullOrWhiteSpace(dto.PrizeCode) || 
            (string.IsNullOrWhiteSpace(dto.PrizeDescription) && dto.RankFrom == null))
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Vui l?ng ?i?n ??y ?? t?n ph?n th??ng v? ?i?u ki?n ??t gi?i." };
        }

        var prize = new Prize
        {
            PrizeId = Guid.NewGuid(),
            CompetitionId = dto.CompetitionId,
            PrizeCode = dto.PrizeCode,
            PrizeName = dto.PrizeName,
            PrizeTypeCode = dto.PrizeTypeCode,
            PrizeDescription = dto.PrizeDescription,
            RankFrom = dto.RankFrom,
            RankTo = dto.RankTo,
            CreatedAt = DateTime.UtcNow,
            Rewards = dto.Rewards.Select(r => new PrizeReward
            {
                PrizeRewardId = Guid.NewGuid(),
                RewardTypeCode = r.RewardTypeCode,
                RewardName = r.RewardName,
                Description = r.Description,
                Quantity = r.Quantity,
                MonetaryValue = r.MonetaryValue,
                ImageId = r.ImageId,
                CertificateTemplateId = r.CertificateTemplateId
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
            string.IsNullOrWhiteSpace(dto.PrizeCode) || 
            (string.IsNullOrWhiteSpace(dto.PrizeDescription) && dto.RankFrom == null))
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Vui l?ng ?i?n ??y ?? t?n ph?n th??ng v? ?i?u ki?n ??t gi?i." };
        }

        prize.PrizeCode = dto.PrizeCode;
        prize.PrizeName = dto.PrizeName;
        prize.PrizeTypeCode = dto.PrizeTypeCode;
        prize.PrizeDescription = dto.PrizeDescription;
        prize.RankFrom = dto.RankFrom;
        prize.RankTo = dto.RankTo;

        prize.Rewards.Clear();
        foreach (var r in dto.Rewards)
        {
            prize.Rewards.Add(new PrizeReward
            {
                PrizeRewardId = Guid.NewGuid(),
                PrizeId = prize.PrizeId,
                RewardTypeCode = r.RewardTypeCode,
                RewardName = r.RewardName,
                Description = r.Description,
                Quantity = r.Quantity,
                MonetaryValue = r.MonetaryValue,
                ImageId = r.ImageId,
                CertificateTemplateId = r.CertificateTemplateId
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