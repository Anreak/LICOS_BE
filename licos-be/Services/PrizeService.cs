using licos_be.DTOs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.Repositories;
using licos_be.Interfaces.Services;
using licos_be.Models;
using Microsoft.Extensions.Logging;

namespace licos_be.Services;

public class PrizeService : IPrizeService
{
    private readonly IPrizeRepository _prizeRepo;
    private readonly IOfficialScoreRepository _officialScoreRepo;
    private readonly ICompetitionRepository _competitionRepo;
    private readonly ILogger<PrizeService> _logger;

    public PrizeService(
        IPrizeRepository prizeRepo, 
        IOfficialScoreRepository officialScoreRepo,
        ICompetitionRepository competitionRepo,
        ILogger<PrizeService> logger)
    {
        _prizeRepo = prizeRepo;
        _officialScoreRepo = officialScoreRepo;
        _competitionRepo = competitionRepo;
        _logger = logger;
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
            CertificateTemplateImageUrl = p.CertificateTemplate?.BackgroundMedia?.Url,
            RankFrom = p.RankFrom,
            RankTo = p.RankTo,
            Rewards = p.Rewards.Select(r => new PrizeRewardDto
            {
                PrizeRewardId = r.PrizeRewardId,
                RewardName = r.RewardName,
                Description = r.Description,
                Value = r.Value,
                ImageId = r.ImageId,
                ImageUrl = r.Image?.Url
            }).ToList()
        });
    }

    public async Task<BaseResponse<PrizeDto>> AddPrizeAsync(CreatePrizeDto dto)
    {
        var lockCheck = await CheckCompetitionLockAsync(dto.CompetitionId);
        if (!lockCheck.Success)
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = lockCheck.Message };
        }

        // Validation: BR-PR-01 & A3
        if (string.IsNullOrWhiteSpace(dto.PrizeName))
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Vui lòng điền đầy đủ tên giải thưởng." };
        }

        if (dto.Rewards != null && dto.Rewards.Count > 5)
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Một giải thưởng không được có quá 5 vật phẩm." };
        }

        if (dto.RankFrom != null)
        {
            if (dto.RankTo != null && dto.RankTo < dto.RankFrom)
            {
                return new BaseResponse<PrizeDto> { Success = false, Message = "Hạng kết thúc phải lớn hơn hoặc bằng hạng bắt đầu." };
            }

            var existingPrizess = await _prizeRepo.GetPrizesByCompetitionIdAsync(dto.CompetitionId);
            var winnerPrizeCount = existingPrizess.Count(p => p.RankFrom != null);
            if (winnerPrizeCount >= 10)
            {
                return new BaseResponse<PrizeDto> { Success = false, Message = "Một cuộc thi không được có quá 10 giải thưởng cho người chiến thắng." };
            }
        }

        // Length validations
        if (dto.PrizeName.Length > 200)
            return new BaseResponse<PrizeDto> { Success = false, Message = "Tên giải thưởng không được vượt quá 200 ký tự." };
        
        if (dto.PrizeDescription?.Length > 1000)
            return new BaseResponse<PrizeDto> { Success = false, Message = "Mô tả giải thưởng không được vượt quá 1000 ký tự." };

        if (dto.Rewards != null)
        {
            foreach (var r in dto.Rewards)
            {
                if (r.RewardName?.Length > 200)
                    return new BaseResponse<PrizeDto> { Success = false, Message = "Tên phần thưởng không được vượt quá 200 ký tự." };
                if (r.Description?.Length > 1000)
                    return new BaseResponse<PrizeDto> { Success = false, Message = "Mô tả phần thưởng không được vượt quá 1000 ký tự." };
            }
        }

        var existingPrizes = await _prizeRepo.GetPrizesByCompetitionIdAsync(dto.CompetitionId);
        var competition = await _competitionRepo.GetByIdAsync(dto.CompetitionId);
        if (competition != null)
        {
            decimal currentTotal = 0;
            foreach (var p in existingPrizes)
            {
                decimal prizeBaseValue = (p.MonetaryValue ?? 0) + p.Rewards.Sum(r => r.Value * r.Quantity);
                if (p.RankFrom != null)
                {
                    currentTotal += prizeBaseValue;
                }
                else
                {
                    currentTotal += prizeBaseValue * (competition.MaxTeams ?? 0);
                }
            }

            decimal newPrizeBaseValue = (dto.MonetaryValue ?? 0) + (dto.Rewards?.Sum(r => r.Value) ?? 0);
            decimal newTotal = 0;

            if (dto.RankFrom != null)
            {
                newTotal = newPrizeBaseValue;
            }
            else
            {
                if (competition.MaxTeams == null || competition.MaxTeams <= 0)
                {
                    return new BaseResponse<PrizeDto> { Success = false, Message = "Vui lòng thiết lập số lượng đội tối đa (Max Teams) cho cuộc thi trước khi thêm giải thưởng cho người tham gia." };
                }
                newTotal = newPrizeBaseValue * competition.MaxTeams.Value;
            }

            if (currentTotal + newTotal > competition.TotalBudgetVnd)
            {
                return new BaseResponse<PrizeDto> { Success = false, Message = "Tổng giá trị giải thưởng và phần thưởng không được vượt quá ngân sách cuộc thi." };
            }
        }

        try
        {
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
                Rewards = dto.Rewards.Select((r, index) => new PrizeReward
                {
                    PrizeRewardId = Guid.NewGuid(),
                    RewardName = string.IsNullOrWhiteSpace(r.RewardName) ? $"Phần thưởng {index + 1}" : r.RewardName,
                    Description = r.Description,
                    Value = r.Value,
                    Quantity = 1,
                    ImageId = r.ImageId
                }).ToList()
            };

            await _prizeRepo.AddPrizeAsync(prize);
            await _prizeRepo.SaveChangesAsync();

            return new BaseResponse<PrizeDto> { Success = true, Message = "Lưu giải thưởng thành công!" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding prize for competition {CompetitionId}", dto.CompetitionId);
            return new BaseResponse<PrizeDto> { Success = false, Message = $"Lỗi khi thêm phần thưởng: {ex.Message}" };
        }
    }

    public async Task<BaseResponse<PrizeDto>> UpdatePrizeAsync(Guid prizeId, UpdatePrizeDto dto)
    {
        var prize = await _prizeRepo.GetPrizeByIdAsync(prizeId);
        if (prize == null)
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Không tìm thấy giải thưởng." };
        }

        var lockCheck = await CheckCompetitionLockAsync(prize.CompetitionId);
        if (!lockCheck.Success)
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = lockCheck.Message };
        }

        // Validation: BR-PR-01 & A3
        if (string.IsNullOrWhiteSpace(dto.PrizeName))
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Vui lòng điền đầy đủ tên giải thưởng." };
        }

        if (dto.Rewards != null && dto.Rewards.Count > 5)
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Một giải thưởng không được có quá 5 vật phẩm." };
        }

        if (dto.RankFrom != null && dto.RankTo != null && dto.RankTo < dto.RankFrom)
        {
            return new BaseResponse<PrizeDto> { Success = false, Message = "Hạng kết thúc phải lớn hơn hoặc bằng hạng bắt đầu." };
        }

        // Length validations
        if (dto.PrizeName.Length > 200)
            return new BaseResponse<PrizeDto> { Success = false, Message = "Tên giải thưởng không được vượt quá 200 ký tự." };
        
        if (dto.PrizeDescription?.Length > 1000)
            return new BaseResponse<PrizeDto> { Success = false, Message = "Mô tả giải thưởng không được vượt quá 1000 ký tự." };

        if (dto.Rewards != null)
        {
            foreach (var r in dto.Rewards)
            {
                if (r.RewardName?.Length > 200)
                    return new BaseResponse<PrizeDto> { Success = false, Message = "Tên phần thưởng không được vượt quá 200 ký tự." };
                if (r.Description?.Length > 1000)
                    return new BaseResponse<PrizeDto> { Success = false, Message = "Mô tả phần thưởng không được vượt quá 1000 ký tự." };
            }
        }

        var existingPrizes = await _prizeRepo.GetPrizesByCompetitionIdAsync(prize.CompetitionId);
        var competition = await _competitionRepo.GetByIdAsync(prize.CompetitionId);
        if (competition != null)
        {
            decimal currentTotal = 0;
            foreach (var p in existingPrizes.Where(p => p.PrizeId != prizeId))
            {
                decimal prizeBaseValue = (p.MonetaryValue ?? 0) + p.Rewards.Sum(r => r.Value * r.Quantity);
                if (p.RankFrom != null)
                {
                    currentTotal += prizeBaseValue;
                }
                else
                {
                    currentTotal += prizeBaseValue * (competition.MaxTeams ?? 0);
                }
            }

            decimal newPrizeBaseValue = (dto.MonetaryValue ?? 0) + (dto.Rewards?.Sum(r => r.Value) ?? 0);
            decimal newTotal = 0;

            if (dto.RankFrom != null)
            {
                newTotal = newPrizeBaseValue;
            }
            else
            {
                if (competition.MaxTeams == null || competition.MaxTeams <= 0)
                {
                    return new BaseResponse<PrizeDto> { Success = false, Message = "Vui lòng thiết lập số lượng đội tối đa (Max Teams) cho cuộc thi trước khi thêm giải thưởng cho người tham gia." };
                }
                newTotal = newPrizeBaseValue * competition.MaxTeams.Value;
            }

            if (currentTotal + newTotal > competition.TotalBudgetVnd)
            {
                return new BaseResponse<PrizeDto> { Success = false, Message = "Tổng giá trị giải thưởng và phần thưởng không được vượt quá ngân sách cuộc thi." };
            }
        }

        prize.PrizeName = dto.PrizeName;
        prize.PrizeDescription = dto.PrizeDescription;
        prize.MonetaryValue = dto.MonetaryValue;
        prize.CertificateTemplateId = dto.CertificateTemplateId;
        prize.RankFrom = dto.RankFrom;
        prize.RankTo = dto.RankTo;

        prize.Rewards.Clear();
        for (int i = 0; i < dto.Rewards.Count; i++)
        {
            var r = dto.Rewards[i];
            prize.Rewards.Add(new PrizeReward
            {
                PrizeId = prize.PrizeId,
                RewardName = string.IsNullOrWhiteSpace(r.RewardName) ? $"Phần thưởng {i + 1}" : r.RewardName,
                Description = r.Description,
                Value = r.Value,
                Quantity = 1,
                ImageId = r.ImageId
            });
        }

        try
        {
            await _prizeRepo.SaveChangesAsync();

            return new BaseResponse<PrizeDto> { Success = true, Message = "Lưu giải thưởng thành công!" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating prize {PrizeId}", prizeId);
            return new BaseResponse<PrizeDto> { Success = false, Message = $"Lỗi khi cập nhật phần thưởng: {ex.Message}" };
        }
    }

    public async Task<BaseResponse<bool>> DeletePrizeAsync(Guid prizeId)
    {
        var prize = await _prizeRepo.GetPrizeByIdAsync(prizeId);
        if (prize == null)
        {
            return new BaseResponse<bool> { Success = false, Message = "Không tìm thấy giải thưởng." };
        }

        var lockCheck = await CheckCompetitionLockAsync(prize.CompetitionId);
        if (!lockCheck.Success)
        {
            return new BaseResponse<bool> { Success = false, Message = lockCheck.Message };
        }

        try
        {
            await _prizeRepo.RemovePrizeAsync(prize);
            await _prizeRepo.SaveChangesAsync();

            return new BaseResponse<bool> { Success = true, Message = "Đã xóa phần thưởng khỏi danh sách." };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting prize {PrizeId}", prizeId);
            return new BaseResponse<bool> { Success = false, Message = $"Lỗi khi xóa phần thưởng: {ex.Message}" };
        }
    }

    public async Task AwardPrizesAsync(Guid competitionId)
    {
        _logger.LogInformation("Awarding prizes for competition {CompetitionId}", competitionId);

        // 1. Check if already awarded (optional but safe)
        var existingAwards = await _prizeRepo.GetPrizeAwardsByCompetitionIdAsync(competitionId);
        if (existingAwards.Any())
        {
            _logger.LogWarning("Competition {CompetitionId} already has prize awards. Skipping automation.", competitionId);
            return;
        }

        // 2. Get Scores & Prizes & Participants
        // Include everyone who has an official score (already submitted and graded)
        var scores = (await _officialScoreRepo.GetByCompetitionIdAsync(competitionId)).ToList();
        var prizes = await _prizeRepo.GetPrizesByCompetitionIdAsync(competitionId);
        
        // Fetch all participants for this competition to check their status
        var participants = await _competitionRepo.GetParticipantSummariesAsync(competitionId, CancellationToken.None);
        var approvedUserIds = participants
            .Where(p => p.RegistrationStatusCode == Constants.ParticipantRegistrationStatus.Approved)
            .Select(p => p.UserId)
            .ToHashSet();

        var newAwards = new List<PrizeAward>();

        foreach (var prize in prizes)
        {
            List<OfficialScore> recipients;

            if (prize.RankFrom != null)
            {
                int rankFrom = prize.RankFrom.Value;
                int rankTo = prize.RankTo ?? rankFrom;

                recipients = scores
                    .Where(s => s.RankNumber != null && s.RankNumber >= rankFrom && s.RankNumber <= rankTo)
                    .ToList();
            }
            else
            {
                // Participant Reward: Everyone who has an official score
                recipients = scores;
            }

            foreach (var recipient in recipients)
            {
                // 3. Filter out disqualified/withdrawn recipients
                var sub = recipient.Submission;
                if (sub == null)
                {
                    _logger.LogWarning("Score {OfficialScoreId} has missing Submission data. Skipping prize award.", recipient.OfficialScoreId);
                    continue;
                }

                bool isEligible = false;
                if (sub.TeamId.HasValue)
                {
                    // For teams, at least one member must be APPROVED in this competition
                    var teamMembers = await _competitionRepo.GetActiveTeamMembersAsync(sub.TeamId.Value, CancellationToken.None);
                    isEligible = teamMembers.Any(tm => approvedUserIds.Contains(tm.UserId));

                    // Only 'Participating' teams are eligible for awards
                    if (isEligible && sub.Team != null && sub.Team.Status != licos_be.Constants.TeamStatusCode.Participating)
                    {
                        isEligible = false;
                        _logger.LogInformation("Team {TeamId} is not in PARTICIPATING status (current: {Status}). Skipping award.", sub.TeamId, sub.Team.Status);
                    }
                }
                else
                {
                    // For individuals, the owner must be APPROVED
                    isEligible = approvedUserIds.Contains(sub.CreatedByUserId);
                }

                if (!isEligible)
                {
                    _logger.LogInformation("Recipient (Team/User) for Submission {SubmissionId} is not eligible (Disqualified or Withdrawn). Skipping award.", sub.SubmissionId);
                    continue;
                }

                var award = new PrizeAward
                {
                    PrizeAwardId = Guid.NewGuid(),
                    PrizeId = prize.PrizeId,
                    CompetitionId = competitionId,
                    SubmissionId = recipient.SubmissionId,
                    AwardedAt = DateTime.UtcNow,
                    IsAwarded = false
                };

                if (sub.TeamId.HasValue)
                {
                    award.TeamId = sub.TeamId;
                }
                else
                {
                    award.UserId = sub.CreatedByUserId;
                }

                newAwards.Add(award);
            }
        }

        if (newAwards.Any())
        {
            await _prizeRepo.AddPrizeAwardBatchAsync(newAwards);
            await _prizeRepo.SaveChangesAsync();
            _logger.LogInformation("Successfully awarded {Count} prizes for competition {CompetitionId}", newAwards.Count, competitionId);
        }
    }

    public async Task<IEnumerable<PrizeAwardDto>> GetPrizeAwardsForCompetitionAsync(Guid competitionId)
    {
        var awards = await _prizeRepo.GetPrizeAwardsByCompetitionIdAsync(competitionId);
        return awards.Select(a => new PrizeAwardDto
        {
            PrizeAwardId = a.PrizeAwardId,
            PrizeId = a.PrizeId,
            PrizeName = a.Prize?.PrizeName ?? string.Empty,
            RankFrom = a.Prize?.RankFrom,
            RankTo = a.Prize?.RankTo,
            CompetitionId = a.CompetitionId,
            SubmissionId = a.SubmissionId,
            UserId = a.UserId,
            UserName = a.User?.FullName,
            TeamId = a.TeamId,
            TeamName = a.Team?.TeamName,
            AwardedAt = a.AwardedAt,
            AwardedByUserId = a.AwardedByUserId,
            AwardedByUserName = a.AwardedByUser?.FullName,
            AwardNote = a.AwardNote,
            MediaId = a.MediaId,
            MediaUrl = a.Media?.Url,
            IsAwarded = a.IsAwarded
        });
    }

    public async Task<BaseResponse<bool>> ConfirmAwardAsync(ConfirmAwardDto dto)
    {
        try
        {
            var existingAwards = await _prizeRepo.GetPrizeAwardsByCompetitionIdAsync(dto.CompetitionId);
            var awardList = existingAwards.ToList();

            if (!awardList.Any())
            {
                return new BaseResponse<bool> { Success = false, Message = "Chưa có giải thưởng nào được tạo cho cuộc thi này. Vui lòng kiểm tra lại." };
            }

            // Check if already confirmed (IsAwarded)
            if (awardList.Any(a => a.IsAwarded))
            {
                return new BaseResponse<bool> { Success = false, Message = "Cuộc thi này đã được xác nhận trao giải trước đó." };
            }

            // Only set IsAwarded + AwardedByUserId, keep individual MediaIds intact
            await _prizeRepo.ConfirmPrizeAwardsAsync(dto.CompetitionId, dto.AwardedByUserId);

            // Update Competition status to AWARDED and set AwardedAt
            var competition = await _competitionRepo.GetByIdAsync(dto.CompetitionId);
            if (competition != null)
            {
                competition.PreviousStatusCode = competition.StatusCode;
                competition.StatusCode = "AWARDED";
                competition.AwardedAt = DateTime.UtcNow;
            }

            await _prizeRepo.SaveChangesAsync();

            _logger.LogInformation("Award confirmed for competition {CompetitionId} by user {UserId}", dto.CompetitionId, dto.AwardedByUserId);

            return new BaseResponse<bool> { Success = true, Message = "Xác nhận trao giải thành công.", Data = true };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming award for competition {CompetitionId}", dto.CompetitionId);
            return new BaseResponse<bool> { Success = false, Message = $"Lỗi khi xác nhận trao giải: {ex.Message}" };
        }
    }

    private async Task<(bool Success, string Message)> CheckCompetitionLockAsync(Guid competitionId)
    {
        var competition = await _competitionRepo.GetByIdAsync(competitionId);
        if (competition == null)
        {
            return (false, "Không tìm thấy cuộc thi.");
        }

        // Cho phép sửa nếu đang ở giai đoạn chuẩn bị (Draft hoặc chờ Mentor duyệt)
        if (competition.StatusCode == "DRAFT" || competition.StatusCode == "PENDING_MENTOR_REVIEW")
        {
            return (true, string.Empty);
        }

        // Nếu đã ở trạng thái Mở đăng ký, chỉ cho phép sửa nếu chưa tới giờ mở chính thức
        if (competition.StatusCode == "REGISTRATION_OPEN" && competition.RegistrationOpenAt != null && DateTime.UtcNow < competition.RegistrationOpenAt)
        {
            return (true, string.Empty);
        }

        return (false, "Hệ thống đã khóa tính năng quản lý giải thưởng cho cuộc thi này.");
    }

    public async Task<IEnumerable<ParticipantSubmissionDto>> GetParticipantsFromOfficialScoreAsync(Guid competitionId)
    {
        var scores = await _officialScoreRepo.GetByCompetitionIdAsync(competitionId);
        return scores.Select(s => new ParticipantSubmissionDto
        {
            SubmissionId = s.SubmissionId,
            TeamId = s.Submission?.TeamId,
            TeamName = s.Submission?.Team?.TeamName,
            UserId = s.Submission?.CreatedByUserId,
            UserName = s.Submission?.CreatedByUser?.FullName
        });
    }

    public async Task<BaseResponse<bool>> UpdatePrizeAwardMediaAsync(Guid prizeAwardId, Guid? mediaId)
    {
        try
        {
            var award = await _prizeRepo.GetPrizeAwardByIdAsync(prizeAwardId);
            if (award == null)
            {
                return new BaseResponse<bool> { Success = false, Message = "Không tìm thấy giải thưởng." };
            }

            await _prizeRepo.UpdateSinglePrizeAwardMediaAsync(prizeAwardId, mediaId);
            await _prizeRepo.SaveChangesAsync();

            _logger.LogInformation("Updated media {MediaId} for prize award {PrizeAwardId}", mediaId, prizeAwardId);

            return new BaseResponse<bool> { Success = true, Message = "Cập nhật bằng chứng thành công.", Data = true };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating media for prize award {PrizeAwardId}", prizeAwardId);
            return new BaseResponse<bool> { Success = false, Message = $"Lỗi khi cập nhật bằng chứng: {ex.Message}" };
        }
    }
}