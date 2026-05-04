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
                    Message = "Không có thông báo."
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
            var totalCount = await _notificationRepository.CountByUserAsync(userId, page, pageSize);

            return new NotificationListResponse
            {
                Notifications = result,
                TotalCount = totalCount,
                Message = "Thành công"
            };
        }
        catch
        {
            throw new Exception("Không thể tải thông báo. Vui lòng thử lại sau.");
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
    public virtual async Task NotifyAsync(Guid receiverId, string type, Dictionary<string, string> data, bool sendEmail = true)
    {
        var user = await _userRepository.GetUserByIdAsync(receiverId);
        if (user == null) return;

        var (subject, body) = _templateService.Generate(type, data);

        var notification = new Notification
        {
            NotificationId = Guid.NewGuid(),
            ReceiverId = receiverId,
            Title = data.ContainsKey("title") ? data["title"] : "Thông báo",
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
        await _hub.Clients.Group($"user_{receiverId}")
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

    public virtual async Task NotifyBulkAsync( List<(Guid userId, Dictionary<string, string> data)> payloads, string type, bool sendEmail = true)
    {
        var userIds = payloads.Select(p => p.userId).Distinct().ToList();

        var users = new Dictionary<Guid, User>();

        if (_context.Users != null)
        {
            users = await _context.Users
                .Where(u => userIds.Contains(u.UserId))
                .ToDictionaryAsync(u => u.UserId);
        }

        var notifications = new List<Notification>();

        foreach (var payload in payloads)
        {
            if (!users.ContainsKey(payload.userId)) continue;
            var data = payload.data;

            var notification = new Notification
            {
                NotificationId = Guid.NewGuid(),
                ReceiverId = payload.userId,
                Title = data.ContainsKey("title") ? data["title"] : "Thông báo",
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

            await _hub.Clients.Group($"user_{n.ReceiverId}")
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
        var lowerBound = now.AddMinutes(-10);

        var competitions = await _context.Competitions
            .Where(c => c.RegistrationOpenAt >= lowerBound && c.RegistrationOpenAt <= upperLimit)
            .ToListAsync();

        Console.WriteLine($"[CompetitionReminder] now={now:yyyy-MM-dd HH:mm:ss} UTC, upper={upperLimit:yyyy-MM-dd HH:mm:ss} UTC, competitions={competitions.Count}");

        foreach (var competition in competitions)
        {
            var associatedUsers = await _context.Users
                .Where(u => u.Status == UserStatus.Active)
                .GroupBy(u => u.UserId)
                .Select(g => g.First())
                .ToListAsync();

            Console.WriteLine($"[CompetitionReminder] competitionId={competition.CompetitionId}, title={competition.Title}, registrationOpenAt={competition.RegistrationOpenAt:yyyy-MM-dd HH:mm:ss} UTC, systemUsers={associatedUsers.Count}");
            if (!associatedUsers.Any())
            {
                Console.WriteLine($"[CompetitionReminder] skip competitionId={competition.CompetitionId}: no active system users");
                continue;
            }

            var userIds = associatedUsers
                .Select(u => u.UserId)
                .Distinct()
                .ToList();

            var type = $"CR:{competition.CompetitionId:N}";

            var sentUserIds = await _context.Notifications
                .Where(n =>
                    userIds.Contains(n.ReceiverId) &&
                    n.Type == type)
                .Select(n => n.ReceiverId)
                .ToListAsync();

            var sentSet = sentUserIds.ToHashSet();

            var usersToSend = associatedUsers
                .Where(u => !sentSet.Contains(u.UserId))
                .ToList();

            Console.WriteLine($"[CompetitionReminder] competitionId={competition.CompetitionId}, sentUserIds={sentUserIds.Count}, usersToSend={usersToSend.Count}");

            if (!usersToSend.Any())
            {
                Console.WriteLine($"[CompetitionReminder] skip competitionId={competition.CompetitionId}: all users already reminded");
                continue;
            }

            var vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(
                competition.RegistrationOpenAt,
                TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time")
            );


            var payloads = usersToSend.Select(user => (
                user.UserId,
                new Dictionary<string, string>
                {

                    ["UserName"] = user.FullName ?? "Người dùng",
                    ["CompetitionName"] = competition.Title,
                    ["StartTime"] = vietnamTime.ToString("yyyy-MM-dd HH:mm"),
                    ["title"] = "Nhắc nhở cuộc thi",
                    ["message"] = $"Cuộc thi {competition.Title} sẽ mở đăng ký vào {vietnamTime:yyyy-MM-dd HH:mm} (GMT+7).",
                    ["CompetitionId"] = competition.CompetitionId.ToString()
                }
            )).ToList();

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
                ["title"] = "Yêu cầu truy cập mới",
                ["message"] = $"Người dùng {user.FullName} đã gửi yêu cầu truy cập hệ thống."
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
                ["title"] = "Truy cập được chấp thuận",
                ["message"] = "Yêu cầu truy cập của bạn đã được chấp thuận."
            },
            sendEmail: true
        );
    }

    // UC-47: Send Submission deadline reminders
    public async Task SendSubmissionDeadlineRemindersAsync(TimeSpan reminderWindow)
    {
        var now = DateTime.UtcNow;
        var upperLimit = now.Add(reminderWindow);

            var competitions = await _context.Competitions
            .Where(c => c.SubmissionCloseAt > now && c.SubmissionCloseAt <= upperLimit)
            .Include(c => c.CompetitionParticipants)
                .ThenInclude(p => p.User)
            .Include(c => c.Teams)
                .ThenInclude(t => t.TeamMembers.Where(tm => tm.State))
                    .ThenInclude(tm => tm.User)
            .ToListAsync();

        Console.WriteLine($"[SubmissionReminder] now={now:yyyy-MM-dd HH:mm:ss} UTC, upper={upperLimit:yyyy-MM-dd HH:mm:ss} UTC, competitions={competitions.Count}");

        foreach (var competition in competitions)
        {
            var reminderType = $"SDR:{competition.CompetitionId:N}";
            var reminders = new List<(Guid userId, string userName)>();

            if (competition.ParticipationModeCode == "INDIVIDUAL")
            {
                var participantsNotSubmitted = competition.CompetitionParticipants
                    .Where(p => IsReminderEligibleStatus(p.RegistrationStatusCode))
                    .Where(p => !_context.Submissions
                        .Any(s => s.CompetitionId == competition.CompetitionId && s.ParticipantId == p.ParticipantId))
                    .Select(p => (p.User.UserId, p.User.FullName ?? "Người dùng"))
                    .ToList();

                reminders.AddRange(participantsNotSubmitted);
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
                            .Where(tm => tm.State)
                            .Select(tm => (tm.User.UserId, tm.User.FullName ?? "Người dùng"))
                            .ToList();

                        reminders.AddRange(teamMembers);
                    }
                }
            }

            Console.WriteLine($"[SubmissionReminder] competitionId={competition.CompetitionId}, title={competition.Title}, submissionCloseAt={competition.SubmissionCloseAt:yyyy-MM-dd HH:mm:ss} UTC, reminders={reminders.Count}");

            if (!reminders.Any())
            {
                Console.WriteLine($"[SubmissionReminder] skip competitionId={competition.CompetitionId}: no pending recipients");
                continue;
            }

            var userIds = reminders
                .Select(r => r.userId)
                .Distinct()
                .ToList();

            var sentUserIds = await _context.Notifications
                .Where(n => userIds.Contains(n.ReceiverId) && n.Type == reminderType)
                .Select(n => n.ReceiverId)
                .ToListAsync();

            var sentSet = sentUserIds.ToHashSet();

            Console.WriteLine($"[SubmissionReminder] competitionId={competition.CompetitionId}, sentUserIds={sentUserIds.Count}, pendingToSend={reminders.DistinctBy(r => r.userId).Count(r => !sentSet.Contains(r.userId))}");

            foreach (var reminder in reminders
                .DistinctBy(r => r.userId)
                .Where(r => !sentSet.Contains(r.userId)))
            {
                await SendReminder(
                    reminder.userId,
                    reminder.userName,
                    competition.Title,
                    competition.SubmissionCloseAt,
                    reminderType);
            }
        }
    }

    public virtual async Task SendReminder(Guid userId, string userName, string competitionName, DateTime deadline, string? notificationType = null)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

        var localDeadline = TimeZoneInfo.ConvertTimeFromUtc(deadline, timeZone);

        var data = new Dictionary<string, string>
        {
            ["UserName"] = userName,
            ["CompetitionName"] = competitionName,
            ["Deadline"] = localDeadline.ToString("yyyy-MM-dd HH:mm"),
            ["title"] = "Nhắc nhở hạn nộp bài",
            ["message"] = $"Xin chào {userName}, hạn nộp bài cho cuộc thi {competitionName} là {localDeadline:yyyy-MM-dd HH:mm} (GMT+7)."
        };

        try
        {
            await NotifyAsync(userId, notificationType ?? NotificationTypes.SubmissionDeadlineReminder, data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi nhắc nhở cho người dùng {userId}: {ex.Message}");
        }
    }

    private static bool IsReminderEligibleStatus(string? registrationStatusCode)
    {
        return registrationStatusCode == ParticipantRegistrationStatus.Approved
               || registrationStatusCode == ParticipantRegistrationStatus.Registered;
    }

    // Notification Invite Team
    public async Task NotifyTeamInviteAsync(Guid userId, string userName, string teamName, string competitionName)
    {
        var data = new Dictionary<string, string>
        {
            ["UserName"] = userName,
            ["TeamName"] = teamName,
            ["CompetitionName"] = competitionName,
            ["title"] = "Lời mời tham gia đội",
            ["message"] = $"Bạn đã được mời tham gia đội {teamName} cho cuộc thi {competitionName}."
        };

        await NotifyAsync(
            userId,
            NotificationTypes.TeamInvitation,
            data,
            sendEmail: false 
        );
    }

    public async Task SendJudgeGradingDeadlineReminderAsync(TimeSpan reminderWindow)
    {
        var now = DateTime.UtcNow;
        var upper = now.Add(reminderWindow);

        var competitions = await _context.Competitions
            .Where(c =>
                c.ExpectedResultsPublishedAt != null &&          
                c.ExpectedResultsPublishedAt > now &&       
                c.ExpectedResultsPublishedAt <= upper)      
            .ToListAsync();

        foreach (var competition in competitions)
        {
            var submissionIds = await _context.Submissions
                .Where(s => s.CompetitionId == competition.CompetitionId)
                .Select(s => s.SubmissionId)
                .ToListAsync();

            if (submissionIds.Count == 0) continue;

            // Chỉ lấy judge còn trong competition (tránh nhắc judge đã bị loại)
            var judgeIds = await _context.CompetitionOrganizerJudges
                .Where(j => j.CompetitionId == competition.CompetitionId)
                .Select(j => j.OrganizerUserId)
                .ToListAsync();

            foreach (var judgeId in judgeIds)
            {
                var gradedCount = await _context.JudgeScoreSheets
                    .Where(x =>
                        x.CompetitionId == competition.CompetitionId &&
                        x.JudgeUserId == judgeId &&
                        x.IsFinalized)
                    .Select(x => x.SubmissionId)
                    .Distinct()
                    .CountAsync();

                if (gradedCount >= submissionIds.Count) continue; 

                var deadline = competition.ExpectedResultsPublishedAt!;

                await NotifyAsync(
                    judgeId,
                    NotificationTypes.JudgeGradingReminder,    
                    new Dictionary<string, string>
                    {
                        ["title"] = "Nhắc nhở chấm điểm",
                        ["message"] = $"Bạn còn {submissionIds.Count - gradedCount} bài chưa chấm trong cuộc thi \"{competition.Title}\". Hạn công bố kết quả: {deadline:yyyy-MM-dd HH:mm} UTC.",
                        ["CompetitionName"] = competition.Title,
                        ["Remaining"] = (submissionIds.Count - gradedCount).ToString(),
                        ["Deadline"] = deadline.ToString("yyyy-MM-dd HH:mm UTC")
                    },
                    sendEmail: true
                );
            }
        }
    }

    public async Task SendJudgeReminderForCompetition(Guid competitionId, Guid requesterId)
    {
        var now = DateTime.UtcNow;

        var competition = await _context.Competitions
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompetitionId == competitionId);

        if (competition == null)
            throw new Exception("Không tìm thấy cuộc thi");

        if (competition.CreatedByUserId != requesterId)
            throw new Exception("Chỉ người tạo cuộc thi mới được gửi nhắc nhở");

        if (competition.ExpectedResultsPublishedAt == null)
            throw new Exception("Chưa có hạn công bố kết quả");

        var tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        var deadlineLocal = TimeZoneInfo.ConvertTimeFromUtc(
            competition.ExpectedResultsPublishedAt,
            tz
        );

        // 1. Lấy submission
        var submissions = await GetValidSubmissions(competitionId)
            .Select(s => new
            {
                s.SubmissionId,
                s.Title,
                OwnerName = s.TeamId != null
                    ? s.Team.TeamName
                    : s.CompetitionParticipant!.User.FullName
            })
            .ToListAsync();

        if (!submissions.Any())
            return;

        var allSubmissionIds = submissions.Select(s => s.SubmissionId).ToList();

        // 2. Lấy danh sách judge
        var judgeIds = await _context.CompetitionOrganizerJudges
            .Where(j => j.CompetitionId == competitionId)
            .Select(j => j.OrganizerUserId)
            .ToListAsync();

        if (!judgeIds.Any())
            return;


        // 3. Lấy toàn bộ score đã chấm 
        var gradedData = await _context.JudgeScoreSheets
            .AsNoTracking()
            .Where(x =>
                x.CompetitionId == competitionId &&
                x.IsFinalized)
            .Select(x => new
            {
                x.JudgeUserId,
                x.SubmissionId
            })
            .Distinct()
            .ToListAsync();

        // group theo judge
        var gradedLookup = gradedData
            .GroupBy(x => x.JudgeUserId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.SubmissionId).ToHashSet()
            );

        // 4. Anti-spam (10 phút)
        var notificationType = $"JGR:{competitionId:N}";

        var recentSent = await _context.Notifications
            .Where(n =>
                n.Type == notificationType &&
                n.CreatedAt > now.AddMinutes(-10))
            .AnyAsync();

        if (recentSent)
            throw new Exception("Bạn vừa gửi nhắc nhở gần đây. Vui lòng thử lại sau.");

        // 5. Build payload
        var payloads = new List<(Guid userId, Dictionary<string, string> data)>();

        foreach (var judgeId in judgeIds)
        {
            var gradedSet = gradedLookup.ContainsKey(judgeId)
                ? gradedLookup[judgeId]
                : new HashSet<Guid>();

            var ungraded = submissions
                .Where(s => !gradedSet.Contains(s.SubmissionId))
                .ToList();

            if (!ungraded.Any())
                continue;

            // LIMIT list (max 5)
            var top = ungraded.Take(5).ToList();
            var more = ungraded.Count - top.Count;

            var listText = string.Join("\n",
                top.Select(s =>
                    $"{s.Title} ({s.OwnerName})"
                ));

            if (more > 0)
            {
                listText += $"\n... và {more} bài khác";
            }

            var message =
                $"Bạn còn {ungraded.Count} bài chưa chấm trong \"{competition.Title}\":\n\n" +
                $"{listText}\n\n" +
                $"Hạn công bố: {deadlineLocal:yyyy-MM-dd HH:mm} (GMT+7)";

            payloads.Add((
                judgeId,
                new Dictionary<string, string>
                {
                    ["title"] = "Nhắc nhở chấm điểm",
                    ["message"] = message,
                    ["CompetitionName"] = competition.Title,
                    ["Remaining"] = ungraded.Count.ToString(),
                    ["Deadline"] = deadlineLocal.ToString("yyyy-MM-dd HH:mm"),
                }
            ));
        }

        if (!payloads.Any())
            return;

        // 6. Gửi bulk 
        await NotifyBulkAsync(payloads, notificationType, sendEmail: true);
    }

    private IQueryable<Submission> GetValidSubmissions(Guid competitionId)
    {
        return _context.Submissions
            .Where(s =>
                s.CompetitionId == competitionId &&

                s.StatusCode != SubmissionStatus.Disqualified &&
                s.StatusCode != SubmissionStatus.Withdrawn &&

                (
                    s.TeamId == null ||
                    !_context.CompetitionParticipants
                        .Where(p => p.CompetitionId == competitionId &&
                                    s.Team.TeamMembers
                                        .Where(tm => tm.State)
                                        .Select(tm => tm.UserId)
                                        .Contains(p.UserId))
                        .Any(p =>
                            p.RegistrationStatusCode == ParticipantRegistrationStatus.Disqualified ||
                            p.RegistrationStatusCode == ParticipantRegistrationStatus.Withdrawn)
                )

                &&

                (
                    s.TeamId != null ||
                    (
                        s.CompetitionParticipant!.RegistrationStatusCode != ParticipantRegistrationStatus.Disqualified &&
                        s.CompetitionParticipant!.RegistrationStatusCode != ParticipantRegistrationStatus.Withdrawn
                    )
                )
            );
    }
}
