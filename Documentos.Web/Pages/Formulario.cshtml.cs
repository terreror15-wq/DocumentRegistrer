using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Documentos.Web.Pages;

public class FormularioModel(RegistroDb db) : PageModel
{
    public static IReadOnlyList<string> Tipos { get; } = ["Carta", "Contrato", "Informe", "Factura"];

    public int? Id { get; private set; }

    [BindProperty, Required(ErrorMessage = "El título es obligatorio.")]
    public string? Titulo { get; set; }

    [BindProperty, Required(ErrorMessage = "El tipo es obligatorio.")]
    public string? Tipo { get; set; }

    [BindProperty, Required(ErrorMessage = "La fecha es obligatoria.")]
    public string? Fecha { get; set; }

    [BindProperty, Required(ErrorMessage = "El número de páginas es obligatorio.")]
    public string? Paginas { get; set; }

    [TempData]
    public string? Aviso { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        Id = id;
        if (id is null)
            return Page();

        var documento = await db.Documentos.FindAsync(id.Value);
        if (documento is null)
            return DocumentoInexistente();

        Titulo = documento.Titulo;
        Tipo = documento.Tipo;
        Fecha = documento.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Paginas = documento.Paginas.ToString(CultureInfo.InvariantCulture);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        Id = id;
        var titulo = Titulo?.Trim();
        if (titulo is { Length: < 3 or > 50 })
            ModelState.AddModelError(nameof(Titulo), "El título debe tener de 3 a 50 caracteres.");

        if (Tipo is not null && !Tipos.Contains(Tipo))
            ModelState.AddModelError(nameof(Tipo), "Seleccione un tipo válido.");

        var fechaValida = DateOnly.TryParseExact(Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var fecha);
        if (Fecha is not null && !fechaValida)
            ModelState.AddModelError(nameof(Fecha), "Ingrese una fecha válida.");
        if (fechaValida && fecha > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(Fecha), "La fecha no puede ser futura.");

        var paginasValidas = int.TryParse(Paginas, NumberStyles.None, CultureInfo.InvariantCulture, out var paginas);
        if (Paginas is not null && (!paginasValidas || paginas is < 1 or > 999))
            ModelState.AddModelError(nameof(Paginas), "Ingrese un número entero de 1 a 999.");

        if (!ModelState.IsValid)
            return Page();

        var documento = id.HasValue ? await db.Documentos.FindAsync(id.Value) : new Documento();
        if (documento is null)
            return DocumentoInexistente();

        documento.Titulo = titulo!;
        documento.Tipo = Tipo!;
        documento.Fecha = fecha;
        documento.Paginas = paginas;
        if (id is null)
            db.Documentos.Add(documento);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) when (id.HasValue)
        {
            return DocumentoInexistente();
        }

        Aviso = id.HasValue ? "Documento actualizado." : "Documento registrado.";
        return RedirectToPage("/Index");
    }

    private IActionResult DocumentoInexistente()
    {
        Aviso = "El documento no existe.";
        return RedirectToPage("/Index");
    }
}
