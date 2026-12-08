using Microsoft.AspNetCore.Mvc;

namespace veterinerklinik.Controllers;

// Yalnızca arayüz sayfalarını görüntülemek için.
public class UyeController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Asi() => View();
    public IActionResult Hayvan() => View();
    public IActionResult HayvanCreate() => View();
    public IActionResult HayvanDelete() => View();
    public IActionResult HayvanDetails() => View();
    public IActionResult HayvanEdit() => View();
    public IActionResult Muayene() => View();
    public IActionResult Randevu() => View();
    public IActionResult RandevuCreate() => View();
    public IActionResult RandevuDelete() => View();
    public IActionResult RandevuDetails() => View();
    public IActionResult RandevuEdit() => View();
}
