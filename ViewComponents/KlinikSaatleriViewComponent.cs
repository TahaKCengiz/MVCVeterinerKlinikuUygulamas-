using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;

namespace PetVet.ViewComponents;

public sealed class KlinikSaatleriViewComponent(PetVetDb db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var saatler = await db.CalismaSaatleri.AsNoTracking()
            .Where(s => s.HekimId == null)
            .OrderBy(s => s.Gun == 0 ? 7 : s.Gun).ToListAsync();
        return View(saatler);
    }
}
