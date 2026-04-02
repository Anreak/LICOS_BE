using licos_be.Constants;
using licos_be.DTOs.Notification;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

public class NotificationService : INotificationService
{
    private readonly LicosDbContext _context;
    private readonly IFinalizeRepository _finalizeRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly INotificationTemplateService _templateService;
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationService(
        LicosDbContext context,
        IFinalizeRepository finalizeRepository,
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IEmailService emailService,
        INotificationTemplateService templateService,
        IHubContext<NotificationHub> hub)
    {
        _context = context;
        _finalizeRepository = finalizeRepository;
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _emailService = emailService;
        _templateService = templateService;
        _hub = hub;
    }

    // =====================================================
    // QUERY
    // =====================================================
    public async Task<NotificationListResponse> GetMyNotificationsAsync(Guid userId, int page, int pageSize)
    {
        try
        {
            if (userId == Guid.Empty)
                throw new UnauthorizedAccessException();

            var data = await _notificationRepository.GetUserNotificationsAsync(userId, page, pageSize);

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

    // =====================================================
    // COMMAND
    // =====================================================
    public async Task MarkAsReadAsync(Guid notificationId)
    {
        await _notificationRepository.MarkAsReadAsync(notificationId);
        await _notificationRepository.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        await _notificationRepository.MarkAllAsReadAsync(userId);
        await _notificationRepository.SaveChangesAsync();
    }

    // =====================================================
    // CORE NOTIFICATION
    // =====================================================
    public async Task NotifyAsync(Guid receiverId, string type, Dictionary<string, string> data, bool sendEmail = true)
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

    //public async Task NotifyManyAsync(
    //    List<Guid> receiverIds,
    //    string type,
    //    Dictionary<string, string> data,
    //    bool sendEmail = true)
    //{
    //    foreach (var id in receiverIds.Distinct())
    //    {
    //        await NotifyAsync(id, type, data, sendEmail);
    //    }
    //}

    public async Task NotifyBulkAsync( List<(Guid userId, Dictionary<string, string> data)> payloads, string type, bool sendEmail = true)
    {
        var userIds = payloads.Select(p => p.userId).Distinct().ToList();

        var users = await _context.Users
            .Where(u => userIds.Contains(u.UserId))
            .ToDictionaryAsync(u => u.UserId);

        var notifications = new List<Notification>();

        foreach (var payload in payloads)
        {
            if (!users.ContainsKey(payload.userId)) continue;
            var data = payload.data;

            var notification = new Notification
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = payload.userId,
                Title = data.ContainsKey("title") ? data["title"] : "Notification",
                Message = data.ContainsKey("message") ? data["message"] : "",
                Type = type,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            notifications.Add(notification);
        }


        await _context.Notifications.AddRangeAsync(notifications);
        await _context.SaveChangesAsync();
        Console.WriteLine($"Notifications count: {notifications.Count}");
        // gui song song email + realtime
        var tasks = notifications.Select(async n =>
        {
            var user = users[n.ReceiverId];
            var payload = payloads.First(p => p.userId == n.ReceiverId);
            var (subject, body) = _templateService.Generate(type, payload.data);

            if (sendEmail && IsValidEmail(user.Email))
            {
                try
                {
                    Console.WriteLine($"Email: {user.Email}");
                    Console.WriteLine($"Valid: {IsValidEmail(user.Email)}");
                    await _emailService.SendEmailAsync(user.Email!, subject, body);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"EMAIL ERROR: {ex.Message}");
                }
            }

            await _hub.Clients.Group(n.ReceiverId.ToString())
                .SendAsync("ReceiveNotification", new
                {
                    notificationId = n.NotificationId,
                    content = n.Message,
                    type = n.Type,
                    createdAt = n.CreatedAt,
                    isRead = n.IsRead
                });

        });

        await Task.WhenAll(tasks);
    }

    public async Task SendToUser(Guid userId, object notification)
    {
        await _hub.Clients
            .Group($"user_{userId}")
            .SendAsync("ReceiveNotification", notification);
    }

    // =====================================================
    // DOMAIN 
    // =====================================================

    //UC-24: Receive Competition Reminder
    public async Task SendCompetitionRemindersAsync(TimeSpan reminderWindow)
    {
        var now = DateTime.UtcNow;
        var upperLimit = now.Add(reminderWindow);

        var competitions = await _context.Competitions
            .Where(c => c.RegistrationOpenAt > now && c.RegistrationOpenAt <= upperLimit)
            .Include(c => c.CompetitionParticipants)
                .ThenInclude(p => p.User)
            .ToListAsync();

        foreach (var competition in competitions)
        {
            var participants = competition.CompetitionParticipants;

            if (participants == null || !participants.Any())
                continue;

            var userIds = participants
                .Select(p => p.UserId)
                .Distinct()
                .ToList();

            // TYPE UNIQUE THEO COMPETITION
            var type = $"CR:{competition.CompetitionId.ToString().Substring(0, 8)}";

            var sentUserIds = await _context.Notifications
                .Where(n =>
                    userIds.Contains(n.ReceiverId) &&
                    n.Type == type)
                .Select(n => n.ReceiverId)
                .ToListAsync();

            var sentSet = sentUserIds.ToHashSet();

            var usersToSend = participants
                .Where(p => !sentSet.Contains(p.UserId))
                .ToList();

            if (!usersToSend.Any())
                continue;

            var payloads = usersToSend.Select(p =>
            {
                var user = p.User;

                return (
                    user.UserId,
                    new Dictionary<string, string>
                    {
                        ["UserName"] = user.FullName ?? "User",
                        ["CompetitionName"] = competition.Title,
                        ["StartTime"] = competition.RegistrationOpenAt.ToString("yyyy-MM-dd HH:mm UTC"),
                        ["title"] = "Competition Reminder",
                        ["message"] = $"Competition {competition.Title} will open at {competition.RegistrationOpenAt:yyyy-MM-dd HH:mm} UTC.",
                        ["CompetitionId"] = competition.CompetitionId.ToString()
                    }
                );
            }).ToList();

            await NotifyBulkAsync(payloads, type);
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

        var payloads = adminIds.Select(adminId => (
            adminId,
            new Dictionary<string, string>
            {
                ["UserName"] = user.FullName,
                ["Email"] = user.Email,
                ["title"] = "New Access Request",
                ["message"] = $"User {user.FullName} has requested access."
            }
        )).ToList();

        await NotifyBulkAsync(payloads, NotificationTypes.PendingAccessRequest);
    }

    // Notify User After Admin Approval
    public async Task NotifyUserAccessApprovedAsync(User user)
    {
        await NotifyAsync(
            user.UserId,
            NotificationTypes.AccessApproved,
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
            await NotifyAsync(userId, NotificationTypes.SubmissionDeadlineReminder, data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Reminder ERROR for user {userId}: {ex.Message}");
        }
    }

    //UC-48: Notify Affected Participants on Score Change After Publication
    public async Task NotifyScoreChangedAsync(Submission submission, decimal previousTotalScore, decimal newTotalScore)
    {
        if (submission == null) return;

        var competition = await _finalizeRepository.GetByIdAsync(submission.CompetitionId);
        if (competition == null) return;

        // Chỉ notify khi competition đã publish và điểm thực sự thay đổi
        if (competition.StatusCode != CompetitionStatusCode.Result_Published.ToString() ||
            previousTotalScore == newTotalScore)
            return;

        var judgeName = submission.JudgeScoreSheets
          .OrderByDescending(s => s.UpdatedAt)
          .FirstOrDefault()?.JudgeUser?.FullName ?? "Judge";

        // Build danh sách userId cần notify
        List<(Guid userId, string fullName)> affectedUsers = new();

        if (competition.ParticipationModeCode == "INDIVIDUAL" && submission.ParticipantId.HasValue)
        {
            affectedUsers.Add((submission.ParticipantId.Value, submission.CompetitionParticipant?.User.FullName ?? "Participant"));
        }
        else if (competition.ParticipationModeCode == "TEAM" && submission.Team != null)
        {
            affectedUsers.AddRange(submission.Team.TeamMembers
                .Select(tm => (tm.UserId, tm.User.FullName ?? "Participant")));
        }

        if (!affectedUsers.Any()) return;

        // Build payloads để gọi NotifyBulkAsync
        var payloads = affectedUsers.Select(u => (
            u.userId,
            new Dictionary<string, string>
            {
                ["UserName"] = u.fullName,
                ["CompetitionName"] = competition.Title,
                ["Score"] = newTotalScore.ToString("0.##"),
                ["PreviousScore"] = previousTotalScore.ToString("0.##"),
                ["UpdatedBy"] = judgeName,
                ["UpdatedAt"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC"),
                ["title"] = "Score Updated",
                ["message"] = $"Your score for {competition.Title} has changed from {previousTotalScore:0.##} to {newTotalScore:0.##}."
            }
        )).ToList();

        // Gọi bulk notification
        await NotifyBulkAsync(payloads, NotificationTypes.ScoreChanged);
    }

    // Notification Invite Team
    public async Task NotifyTeamInviteAsync(Guid userId, string userName, string teamName, string competitionName)
    {
        var data = new Dictionary<string, string>
        {
            ["UserName"] = userName,
            ["TeamName"] = teamName,
            ["CompetitionName"] = competitionName,
            ["title"] = "Team Invitation",
            ["message"] = $"You have been invited to join team '{teamName}' for competition '{competitionName}'."
        };

        await NotifyAsync(
            userId,
            NotificationTypes.TeamInvitation,
            data,
            sendEmail: false 
        );
    }
}