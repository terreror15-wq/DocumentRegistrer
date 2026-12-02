using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Documentos.Web.Pages;

public class EliminarModel(RegistroDb db) : PageModel
{
    public Documento Documento { get; private set; } = null!;

    [TempData]
    public string? Aviso { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var documento = await db.Documentos.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        if (documento is null)
        {
            Aviso = "El documento no existe.";
            return RedirectToPage("/Index");
        }

        Documento = documento;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var eliminados = await db.Documentos.Where(documento => documento.Id == id).ExecuteDeleteAsync();
        Aviso = eliminados == 1 ? "Documento eliminado." : "El documento no existe.";
        return RedirectToPage("/Index");
    }
}
