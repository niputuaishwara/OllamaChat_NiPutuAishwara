using System.Text;
using System.Text.Json;

namespace OllamaChat.Services
{
    public interface IOllamaService
    {
        Task<string> GetChatResponseAsync(string message);
        Task PullModelAsync(string modelName);
    }

    public class OllamaService : IOllamaService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OllamaService> _logger;
        private readonly string _ollamaUrl;

        public OllamaService(IConfiguration configuration, ILogger<OllamaService> logger)
        {
            _httpClient = new HttpClient();
            _logger = logger;
            _ollamaUrl = configuration["Ollama:Url"] ?? "http://localhost:11434";
        }

        public async Task<string> GetChatResponseAsync(string message)
        {
            try
            {
                var requestBody = new
                {
                    model = "phi3",
                    prompt = message,
                    stream = false
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_ollamaUrl}/api/generate", content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError($"Ollama API error: {response.StatusCode}");
                    throw new Exception($"Ollama API returned {response.StatusCode}");
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                var jsonResponse = JsonDocument.Parse(responseContent);
                var root = jsonResponse.RootElement;

                if (root.TryGetProperty("response", out var responseProperty))
                {
                    return responseProperty.GetString() ?? "No response from model";
                }

                return "No response from model";
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError($"Ollama connection error: {ex.Message}");
                throw new Exception("Failed to connect to Ollama. Make sure it's running at " + _ollamaUrl, ex);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error: {ex.Message}");
                throw;
            }
        }

        public async Task PullModelAsync(string modelName)
        {
            try
            {
                var requestBody = new { name = modelName };
                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_ollamaUrl}/api/pull", content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError($"Failed to pull model: {response.StatusCode}");
                    throw new Exception($"Failed to pull model: {response.StatusCode}");
                }

                _logger.LogInformation($"Model {modelName} pulled successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error pulling model: {ex.Message}");
                throw;
            }
        }
    }
}