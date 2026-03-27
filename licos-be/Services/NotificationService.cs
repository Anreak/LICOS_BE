using licos_be.DTOs.Notification;
using licos_be.Hubs;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;

public class NotificationService : INotificationService
{
    private readonly LicosDbContext _context;
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly INotificationTemplateService _templateService;
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationService(
        LicosDbContext context,
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IEmailService emailService,
        INotificationTemplateService templateService,
        IHubContext<NotificationHub> hub)
    {
        _context = context;
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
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

    // UC-47: Send Submission Deadline Reminders
    public async Task SendSubmissionDeadlineRemindersAsync(TimeSpan reminderWindow)
    {
        var now = DateTime.UtcNow;
        var upperLimit = now.Add(reminderWindow);

        // Load competitions + participants + teams + members 
        var competitions = await _context.Competitions
            .Where(c => c.SubmissionCloseAt > now && c.SubmissionCloseAt <= upperLimit)
            .Include(c => c.CompetitionParticipants)
                .ThenInclude(p => p.User)
            .Include(c => c.Teams)
            .ToListAsync();

        var reminders = new List<(Guid userId, string userName, string competitionName, DateTime deadline)>();

        foreach (var competition in competitions)
        {
            if (competition.ParticipationModeCode == "INDIVIDUAL")
            {
                // select participants not submit
                var participantsNotSubmitted = competition.CompetitionParticipants
                .Where(p => !_context.Submissions
                    .Any(s => s.CompetitionId == competition.CompetitionId && s.ParticipantId == p.ParticipantId))
                .Select(p => (p.User.UserId, p.User.FullName))
                .ToList();

                reminders.AddRange(participantsNotSubmitted.Select(p => (p.UserId, p.FullName, competition.Title, competition.SubmissionCloseAt)));
            }
            else if (competition.ParticipationModeCode == "TEAM")
            {
                foreach (var team in competition.Teams)
                {
                    var hasSubmitted = _context.Submissions
                        .Any(s => s.CompetitionId == competition.CompetitionId && s.TeamId == team.TeamId);

                    if (!hasSubmitted)
                    {
                        var teamMembers = team.TeamMembers
                           .Select(tm => (tm.User.UserId, tm.User.FullName))
                           .ToList();
                        reminders.AddRange(teamMembers.Select(tm => (tm.UserId, tm.FullName, competition.Title, competition.SubmissionCloseAt)));
                    }
                }
            }
        }

        // Send reminders, tranh gui nhieu lan cho cung 1 user
        foreach (var r in reminders.DistinctBy(r => r.userId))
        {
            await SendReminder(r.userId, r.userName, r.competitionName, r.deadline);
        }
    }

    public async Task SendReminder(Guid userId, string userName, string competitionName, DateTime deadline)
    {
        var data = new Dictionary<string, string>
        {
            ["UserName"] = userName,
            ["CompetitionName"] = competitionName,
            ["Deadline"] = deadline.ToString("yyyy-MM-dd HH:mm UTC"),
            ["title"] = "Submission Deadline Reminder",
            ["message"] = $"Dear {userName}, your submission for {competitionName} closes at {deadline:yyyy-MM-dd HH:mm} UTC."
        };

        try
        {
            await NotifyAsync(userId, "SUBMISSION_DEADLINE_REMINDER", data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Reminder ERROR for user {userId}: {ex.Message}");
        }
    }

    //UC-48
}