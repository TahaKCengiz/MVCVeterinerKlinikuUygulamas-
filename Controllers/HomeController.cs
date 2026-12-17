using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetVet.Services;
namespace PetVet.Controllers;
public class HomeController(KlinikServisi service):Controller {
    public async Task<IActionResult> Index(){ViewBag.Hekimler=await service.Hekimler().Where(x=>x.Aktif).ToListAsync();return View(await service.Tedaviler().OrderBy(x=>x.Id).ToListAsync());}
    public IActionResult Hata()=>View("Mesaj","Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");
}
