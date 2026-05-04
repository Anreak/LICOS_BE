using licos_be.Interfaces.IServices;
using licos_be.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        // UC-12 View Notification History
        // GET: api/notification/GetMyNotifications
        [HttpGet("GetMyNotifications")]
        public async Task<IActionResult> GetMyNotifications(int page = 1, int pageSize = 5)
        {
            try
            {
                var userId = GetUserId();
                var notifications = await _notificationService.GetMyNotificationsAsync(userId, page, pageSize);

                return Ok(notifications);
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized("Vui lòng đăng nhập để tiếp tục.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET: api/notification/unread-count
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = GetUserId();

            var count = await _notificationService.GetUnreadCountAsync(userId);

            return Ok(count);
        }

        // PUT: api/notification/{id}/read
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(Guid id)
        {
            var userId = GetUserId();
            await _notificationService.MarkAsReadAsync(id);
            return Ok(new { message = "Đã đánh dấu là đã đọc" });
        }

        // PUT: api/notification/read-all
        [HttpPut("read-all")]
        public async Task<IActionResult> ReadAll()
        {
            var userId = GetUserId();
            await _notificationService.MarkAllAsReadAsync(userId);
            return Ok();
        }

         // Gửi reminder theo competition
        [HttpPost("judge-reminder/{competitionId}")]
        [Authorize(Roles = "ORGANIZER")]
        public async Task<IActionResult> SendJudgeReminder(Guid competitionId)
        {
            try
            {
                var userId = GetUserId();
                await _notificationService.SendJudgeReminderForCompetition(competitionId, userId);

                return Ok(new
                {
                    message = "Đã gửi nhắc nhở cho các giám khảo chưa chấm"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }
        private Guid GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
                throw new UnauthorizedAccessException();

            return Guid.Parse(userIdClaim);
        }
    }
}
