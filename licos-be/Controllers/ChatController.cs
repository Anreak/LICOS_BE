using licos_be.DTOs.Chat;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace licos_be.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _service;

        public ChatController(IChatService service)
        {
            _service = service;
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

        private Guid GetCurrentUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)
                ?? User.FindFirst("sub");

            if (claim == null)
                throw new UnauthorizedAccessException("UserId not found");

            return Guid.Parse(claim.Value);
        }
    }
}