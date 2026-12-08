using Microsoft.AspNetCore.Mvc;

namespace veterinerklinik.Controllers;

// Yalnızca arayüz sayfalarını görüntülemek için.
public class EvcilHayvanController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Create() => View();
    public IActionResult Delete() => View();
    public IActionResult Details() => View();
    public IActionResult Edit() => View();
}
