namespace OllamaChat.Services
{
    public interface IJwtTokenService
    {
        string GenerateToken(string userId, string username);
    }
}