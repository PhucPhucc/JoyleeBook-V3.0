using Microsoft.AspNetCore.Mvc.RazorPages;
namespace JoyleeBook.Web.Pages;
public sealed class IndexModel(IConfiguration configuration, IWebHostEnvironment environment) : PageModel
{
    public string GatewayUrl => configuration["Gateway:PublicUrl"] ?? "http://localhost:5081";
    public bool ShowDocs => environment.IsDevelopment();
    public void OnGet() { }
}

