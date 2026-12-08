using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Net.Http.Headers;

namespace AspNetCore.SpSample.Pages;

[Authorize]
[AutoValidateAntiforgeryToken]
public class Logout : PageModel
{
    public IActionResult OnGet()
    {
        Response.Headers[HeaderNames.Allow] = "POST";
        return StatusCode(405);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync();
        return Redirect("/");
    }
}
