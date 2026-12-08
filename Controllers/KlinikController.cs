using Microsoft.AspNetCore.Mvc;

namespace veterinerklinik.Controllers;

// Yalnızca arayüz sayfalarını görüntülemek için.
public class KlinikController : Controller
{
    public IActionResult Index() => View();
    public IActionResult CalismaSaatleri() => View();
    public IActionResult Edit() => View();
}
