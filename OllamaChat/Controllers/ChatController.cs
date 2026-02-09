using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OllamaChat.Models;
using OllamaChat.Services;

namespace OllamaChat.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IOllamaService _ollamaService;
        private readonly ILogger<ChatController> _logger;

        public ChatController(IOllamaService ollamaService, ILogger<ChatController> logger)
        {
            _ollamaService = ollamaService;
            _logger = logger;
        }

        [HttpPost("message")]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequest request)
        {
            if (string.IsNullOrEmpty(request.Message))
            {
                return BadRequest(new { error = "Message cannot be empty" });
            }

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

                var response = await _ollamaService.GetChatResponseAsync(request.Message);

                var chatResponse = new ChatResponse
                {
                    Response = response,
                    Timestamp = DateTime.UtcNow
                };

                _logger.LogInformation($"Chat message processed");
                return Ok(chatResponse);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Chat request timeout");
                return StatusCode(StatusCodes.Status408RequestTimeout,
                    new { error = "Request timeout. Ollama service took too long to respond." });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error processing chat: {ex.Message}");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Error processing request" });
            }
        }
    }
}