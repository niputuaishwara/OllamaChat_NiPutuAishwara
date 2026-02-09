using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OllamaChat.Models;
using OllamaChat.Services;

namespace OllamaChat.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<IdentityUser> userManager,
            IJwtTokenService jwtTokenService,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _jwtTokenService = jwtTokenService;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] LoginRequest request)
        {
            try
            {
                _logger.LogInformation($"Register attempt for username: {request.Username}");

                if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return BadRequest(new { error = "Username and password are required" });
                }

                var existingUser = await _userManager.FindByNameAsync(request.Username);
                if (existingUser != null)
                {
                    return BadRequest(new { error = "Username already exists" });
                }

                var user = new IdentityUser { UserName = request.Username };
                var result = await _userManager.CreateAsync(user, request.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation($"User registered successfully: {request.Username}");
                    return Ok(new { message = "User registered successfully" });
                }

                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                _logger.LogWarning($"Register failed for {request.Username}: {errors}");
                return BadRequest(new { error = errors });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Register error: {ex.Message}\n{ex.StackTrace}");
                return StatusCode(500, new { error = "Internal server error: " + ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                _logger.LogInformation($"Login attempt for username: {request.Username}");

                if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return BadRequest(new { error = "Username and password are required" });
                }

                var user = await _userManager.FindByNameAsync(request.Username);
                if (user == null)
                {
                    _logger.LogWarning($"Login failed: User not found - {request.Username}");
                    return Unauthorized(new { error = "Invalid username or password" });
                }

                var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
                if (!passwordValid)
                {
                    _logger.LogWarning($"Login failed: Invalid password for - {request.Username}");
                    return Unauthorized(new { error = "Invalid username or password" });
                }

                var token = _jwtTokenService.GenerateToken(user.Id, user.UserName!);
                _logger.LogInformation($"Login successful for: {request.Username}");
                return Ok(new { token });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Login error: {ex.Message}\n{ex.StackTrace}");
                return StatusCode(500, new { error = "Internal server error: " + ex.Message });
            }
        }
    }
}