using licos_be.DTOs.Chat;
using licos_be.Hubs;
using licos_be.Interfaces.IServices;
using licos_be.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _service;
        private readonly IHubContext<ChatHub> _hubContext;
        public ChatController(IChatService service, IHubContext<ChatHub> hubContext)
        {
            _service = service;
            _hubContext = hubContext;
        }
        // GET: api/chat/conversations
        [HttpGet("conversations")]
        public async Task<IActionResult> GetConversations()
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _service.GetConversationsAsync(userId);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/chat/{conversationId}/participants
        [HttpGet("{conversationId}/participants")]
        public async Task<IActionResult> GetParticipants(Guid conversationId)
        {
            var userId = GetCurrentUserId();

            var result = await _service.GetParticipantsAsync(conversationId, userId);

            return Ok(result);
        }
        // GET: api/chat/{conversationId}/me/status
        [HttpGet("{conversationId}/me/status")]
        public async Task<IActionResult> GetMyStatus(Guid conversationId)
        {
            var userId = GetCurrentUserId();

            var result = await _service.GetMyStatusAsync(conversationId, userId);

            return Ok(result);
        }

        // GET: api/chat/{conversationId}/messages
        [HttpGet("{conversationId}/messages")]
        public async Task<IActionResult> GetMessages(Guid conversationId, int pageSize = 20, DateTime? before = null)
        {
            var userId = GetCurrentUserId();
            var result = await _service.GetMessagesAsync(conversationId, userId, pageSize, before);
            return Ok(result);
        }

        // POST: api/chat/{conversationId}/send
        [HttpPost("{conversationId}/send")]
        public async Task<IActionResult> Send(Guid conversationId, [FromBody] SendMessageRequestDto request)
        {
            var userId = GetCurrentUserId();
            var result = await _service.SendMessageAsync(conversationId, userId, request.Content);
            await _hubContext.Clients.Group(conversationId.ToString())
                .SendAsync("ReceiveMessage", new
                {
                    messageId = result.MessageId,
                    conversationId = conversationId,
                    senderUserId = userId,
                    senderName = result.SenderName,
                    senderAvatar = result.SenderAvatar,
                    body = result.Body,
                    createdAt = result.CreatedAt
                });
            return Ok(result);
        }

        // POST: api/chat/private/{competitionId}
        [HttpPost("private/{competitionId}")]
        public async Task<IActionResult> GetOrCreatePrivateChat(Guid competitionId)
        {
            try
            {
                var userId = GetCurrentUserId();

                var conversationId = await _service
                    .GetOrCreatePrivateChatAsync(competitionId, userId);

                return Ok(new { conversationId });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message }); 
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/chat/{conversationId}/read
        [HttpPost("{conversationId}/read")]
        public async Task<IActionResult> MarkAsRead(Guid conversationId)
        {
            try
            {
                var userId = GetCurrentUserId();

                var result = await _service.MarkAsReadAsync(conversationId, userId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/chat/message/{messageId}
        [HttpPut("message/{messageId}")]
        public async Task<IActionResult> EditMessage(Guid messageId, [FromBody] SendMessageRequestDto request)
        {
            try
            {
                var userId = GetCurrentUserId();

                var result = await _service.EditMessageAsync(messageId, userId, request.Content);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/chat/message/{messageId}
        [HttpDelete("message/{messageId}")]
        public async Task<IActionResult> DeleteMessage(Guid messageId)
        {
            try
            {
                var userId = GetCurrentUserId();

                await _service.DeleteMessageAsync(messageId, userId);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // POST: api/chat/restrict
        [HttpPost("restrict")]
        public async Task<IActionResult> RestrictChat([FromBody] RestrictChatRequestDto request)
        {
            var userId = GetCurrentUserId();

            await _service.RestrictChatAsync(request.ConversationId, userId, request.TargetUserId,request.DurationMinutes);
            return Ok(new
            {
                message = "Đã tắt tiếng người dùng thành công."
            });
        }

        // POST: api/chat/unrestrict
        [HttpPost("unrestrict")]
        public async Task<IActionResult> Unrestrict([FromBody] RestrictChatRequestDto request)
        {
            var userId = GetCurrentUserId();

            await _service.UnrestrictChatAsync(request.ConversationId, userId, request.TargetUserId);

            return Ok(new { message = "Đã bỏ hạn chế người dùng thành công." });
        }

        // POST: api/chat/{conversationId}/leave
        [HttpPost("{conversationId}/leave")]
        public async Task<IActionResult> Leave(Guid conversationId)
        {
            var userId = GetCurrentUserId();

            await _service.LeaveConversationAsync(conversationId, userId);

            return Ok(new { message = "Đã rời khỏi cuộc hội thoại." });
        }

        // POST: api/chat/kick
        [HttpPost("kick")]
        public async Task<IActionResult> Kick([FromBody] RestrictChatRequestDto request)
        {
            var userId = GetCurrentUserId();

            await _service.KickMemberAsync(request.ConversationId, userId, request.TargetUserId);

            return Ok(new { message = "Đã mời người dùng ra khỏi cuộc hội thoại." });
        }
        private Guid GetCurrentUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)
                ?? User.FindFirst("sub");

            if (claim == null)
                throw new UnauthorizedAccessException("Không tìm thấy ID người dùng.");

            return Guid.Parse(claim.Value);
        }
    }
}