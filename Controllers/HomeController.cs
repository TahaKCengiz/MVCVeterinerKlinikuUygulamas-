using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;
using PetVet.Services;
namespace PetVet.Controllers;
public class HomeController(PetVetDb db,KlinikServisi service):Controller {
    public async Task<IActionResult> Index(){ViewBag.Hekimler=await service.Hekimler().Where(x=>x.Aktif).ToListAsync();ViewBag.Saatler=await db.CalismaSaatleri.Where(x=>x.HekimId==null).OrderBy(x=>x.Gun==0?7:x.Gun).ToListAsync();return View(await service.Tedaviler().OrderBy(x=>x.Id).ToListAsync());}
    public IActionResult Hata()=>View("Mesaj","Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");
}
