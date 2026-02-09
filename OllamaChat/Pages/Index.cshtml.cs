using Microsoft.AspNetCore.Mvc.RazorPages;
using OllamaChat.Models;

namespace OllamaChat.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(ILogger<IndexModel> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
            _logger.LogInformation("Index page accessed");
        }
    }
}