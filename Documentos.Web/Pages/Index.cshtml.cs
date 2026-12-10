using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Documentos.Web.Pages;

public class IndexModel(RegistroDb db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Buscar { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Tipo { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Orden { get; set; }

    [TempData]
    public string? Aviso { get; set; }

    public List<Documento> Documentos { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var titulo = Buscar?.Trim();
        var consulta = db.Documentos.AsNoTracking();
        if (!string.IsNullOrEmpty(titulo))
            consulta = consulta.Where(documento => documento.Titulo.ToLower().Contains(titulo.ToLower()));

        if (Tipo is not null && FormularioModel.Tipos.Contains(Tipo))
            consulta = consulta.Where(documento => documento.Tipo == Tipo);

        var ordenada = Orden switch
        {
            "recientes" => consulta.OrderByDescending(documento => documento.Fecha)
                .ThenByDescending(documento => documento.Id),
            "antiguos" => consulta.OrderBy(documento => documento.Fecha)
                .ThenByDescending(documento => documento.Id),
            _ => consulta.OrderByDescending(documento => documento.Id)
        };
        Documentos = await ordenada.ToListAsync();
    }
}
