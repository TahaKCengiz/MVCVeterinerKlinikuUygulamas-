using Microsoft.AspNetCore.Mvc;

namespace veterinerklinik.Controllers;

// Yalnızca arayüz sayfalarını görüntülemek için.
public class AdminController : Controller
{
    public IActionResult Index() => View();
}
