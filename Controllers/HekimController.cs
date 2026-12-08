using Microsoft.AspNetCore.Mvc;

namespace veterinerklinik.Controllers;

// Yalnızca arayüz sayfalarını görüntülemek için.
public class HekimController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Asi() => View();
    public IActionResult AsiCreate() => View();
    public IActionResult AsiDelete() => View();
    public IActionResult AsiDetails() => View();
    public IActionResult AsiEdit() => View();
    public IActionResult Hasta() => View();
    public IActionResult HastaDetails() => View();
    public IActionResult MuayeneNotu() => View();
    public IActionResult Musaitlik() => View();
    public IActionResult MusaitlikCreate() => View();
    public IActionResult MusaitlikEdit() => View();
    public IActionResult Randevu() => View();
    public IActionResult RandevuDetails() => View();
}
