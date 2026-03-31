using licos_be.DTOs.Notification;
using licos_be.Hubs;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPrizeRepository _prizeRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IEmailService _emailService;
    private readonly INotificationTemplateService _templateService;
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IPrizeRepository prizeRepository,
        ITeamRepository teamRepository,
        IEmailService emailService,
        INotificationTemplateService templateService,
        IHubContext<NotificationHub> hub)
    {
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _prizeRepository = prizeRepository;
        _teamRepository = teamRepository;
        _emailService = emailService;
        _templateService = templateService;
        _hub = hub;
    }

    public async Task<NotificationListResponse> GetMyNotificationsAsync(Guid userId)
    {
        try
        {
            if (userId == Guid.Empty)
                throw new UnauthorizedAccessException();

            var data = await _notificationRepository.GetUserNotificationsAsync(userId);

            if (data == null || !data.Any())
            {
                return new NotificationListResponse
                {
                    Notifications = new List<NotificationResponseDTO>(),
                    Message = "No notification."
                };
            }

            var result = data.Select(x => new NotificationResponseDTO
            {
                NotificationId = x.NotificationId,
                Content = x.Message,
                Type = x.Type,
                CreatedAt = x.CreatedAt,
                IsRead = x.IsRead
            }).ToList();

            return new NotificationListResponse
            {
                Notifications = result,
                Message = "Success"
            };
        }
        catch
        {
            throw new Exception("Unable to load notification. Please try again later.");
        }
    }
    public async Task<int> GetUnreadCountAsync(Guid userId)
    {
        return await _notificationRepository.GetUnreadCountAsync(userId);
    }

    public async Task MarkAsReadAsync(Guid notificationId)
    {
        await _notificationRepository.MarkAsReadAsync(notificationId);
        await _notificationRepository.SaveChangesAsync();
    }
    public async Task NotifyAsync(
        Guid receiverId,
        string type,
        Dictionary<string, string> data,
        bool sendEmail = true)
    {
        var user = await _userRepository.GetUserByIdAsync(receiverId);
        if (user == null) return;

        var (subject, body) = _templateService.Generate(type, data);

        var notification = new Notification
        {
            NotificationId = Guid.NewGuid(),
            ReceiverId = receiverId,
            Title = data.ContainsKey("title") ? data["title"] : "Notification",
            Message = data.ContainsKey("message") ? data["message"] : "",
            Type = type,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _notificationRepository.AddNotificationAsync(notification);
        await _notificationRepository.SaveChangesAsync();

        // Email
        if (sendEmail && IsValidEmail(user.Email))
        {
            try
            {
                await _emailService.SendEmailAsync(user.Email!.Trim(), subject, body);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"EMAIL ERROR: {ex.Message}");
            }
        }

        // SignR 
        await _hub.Clients.Group(receiverId.ToString())
            .SendAsync("ReceiveNotification", new
            {
                notificationId = notification.NotificationId,
                content = notification.Message,
                type = notification.Type,
                createdAt = notification.CreatedAt,
                isRead = notification.IsRead
            });
    }

    private bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;

        try
        {
            var addr = new System.Net.Mail.MailAddress(email.Trim());
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task NotifyManyAsync(
        List<Guid> receiverIds,
        string type,
        Dictionary<string, string> data,
        bool sendEmail = true)
    {
        foreach (var id in receiverIds.Distinct())
        {
            await NotifyAsync(id, type, data, sendEmail);
        }
    }

    // UC-46: Notify Admins for Pending Access Requests
    public async Task NotifyAdminsNewAccessRequestAsync(User user)
    {
        var adminIds = await _userRepository.GetAdminIdsAsync();

        if (!adminIds.Any())
        {
            Console.WriteLine("WARNING: No admin found.");
            return;
        }

        await NotifyManyAsync(
            adminIds,
            "PENDING_ACCESS_REQUEST",
            new Dictionary<string, string>
            {
                ["UserName"] = user.FullName,
                ["Email"] = user.Email,
                ["title"] = "New Access Request",
                ["message"] = $"User {user.FullName} ({user.Email}) has requested access."
            },
            sendEmail: true
        );
    }

    // Notify User After Admin Approval
    public async Task NotifyUserAccessApprovedAsync(User user)
    {
        await NotifyAsync(
            user.UserId,
            "ACCESS_APPROVED",
            new Dictionary<string, string>
            {
                ["UserName"] = user.FullName,
                ["title"] = "Access Approved",
                ["message"] = "Your access request has been approved."
            },
            sendEmail: true
        );
    }

    public async Task NotifyWinnersAsync(Guid competitionId)
    {
        var awards = await _prizeRepository.GetPrizeAwardsByCompetitionIdAsync(competitionId);
        if (!awards.Any()) return;

        foreach (var award in awards)
        {
            var receiverIds = new List<Guid>();
            string winnerName = "";

            if (award.TeamId.HasValue)
            {
                var team = await _teamRepository.GetTeamWithMembersAndCompetitionAsync(award.TeamId.Value);
                if (team != null)
                {
                    winnerName = team.TeamName;
                    receiverIds.AddRange(team.TeamMembers.Select(m => m.UserId));
                }
            }
            else if (award.UserId.HasValue)
            {
                receiverIds.Add(award.UserId.Value);
                var user = await _userRepository.GetUserByIdAsync(award.UserId.Value);
                winnerName = user?.FullName ?? "Participant";
            }

            if (receiverIds.Any())
            {
                await NotifyManyAsync(
                    receiverIds,
                    "AWARD_RECEIVED",
                    new Dictionary<string, string>
                    {
                        ["WinnerName"] = winnerName,
                        ["CompetitionName"] = award.Competition.Title,
                        ["PrizeName"] = award.Prize.PrizeName,
                        ["title"] = "Chúc mừng! Bạn đã đạt giải",
                        ["message"] = $"Chúc mừng {winnerName}! Bạn đã đạt được {award.Prize.PrizeName} trong cuộc thi {award.Competition.Title}."
                    },
                    sendEmail: true
                );
            }
        }
    }
}