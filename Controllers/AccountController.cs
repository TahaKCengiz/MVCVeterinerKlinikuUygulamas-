using Microsoft.AspNetCore.Mvc;

namespace veterinerklinik.Controllers;

// Yalnızca arayüz sayfalarını görüntülemek için.
public class AccountController : Controller
{
    public IActionResult Login() => View();
    public IActionResult Register() => View();
}
