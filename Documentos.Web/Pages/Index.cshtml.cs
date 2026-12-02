using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Documentos.Web.Pages;

public class IndexModel(RegistroDb db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Buscar { get; set; }

    [TempData]
    public string? Aviso { get; set; }

    public List<Documento> Documentos { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var titulo = Buscar?.Trim();
        var consulta = db.Documentos.AsNoTracking();
        if (!string.IsNullOrEmpty(titulo))
            consulta = consulta.Where(documento => documento.Titulo.ToLower().Contains(titulo.ToLower()));

        Documentos = await consulta.OrderByDescending(documento => documento.Id).ToListAsync();
    }
}
