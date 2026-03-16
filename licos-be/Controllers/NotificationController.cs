using licos_be.Interfaces.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationController(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        // UC-12 View Notification History
        [HttpGet("GetMyNotifications")]
        public async Task<IActionResult> GetMyNotifications()
        {
            var userIdClaim =
                User.FindFirst("id") ??
                User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized("User ID not found in token");
            }

            var userId = Guid.Parse(userIdClaim.Value);

            var notifications = await _notificationRepository
                .GetUserNotificationsAsync(userId);

            return Ok(notifications);
        }

        // unread badge
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userIdClaim =
                User.FindFirst("id") ??
                User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                return Unauthorized("User ID not found in token");
            }

            var userId = Guid.Parse(userIdClaim.Value);

            var count = await _notificationRepository.GetUnreadCountAsync(userId);

            return Ok(count);
        }

        // mark as read
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(Guid id)
        {
            await _notificationRepository.MarkAsReadAsync(id);

            await _notificationRepository.SaveChangesAsync();

            return Ok();
        }
    }
}
