using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Documentos.Web.Pages;

public class AccesoModel : PageModel
{
    [BindProperty, Required(ErrorMessage = "El usuario es obligatorio.")]
    public string? Usuario { get; set; }

    [BindProperty, Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string? Contrasena { get; set; }

    public string? Error { get; private set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Usuario is { Length: < 4 or > 20 })
            ModelState.AddModelError(nameof(Usuario), "El usuario debe tener de 4 a 20 caracteres.");
        if (Contrasena is { Length: < 8 or > 30 })
            ModelState.AddModelError(nameof(Contrasena), "La contraseña debe tener de 8 a 30 caracteres.");

        if (!ModelState.IsValid)
            return Page();

        if (Usuario != "admin" || Contrasena != "Documentos2026*")
        {
            Error = "Usuario o contraseña incorrectos.";
            return Page();
        }

        var esquema = CookieAuthenticationDefaults.AuthenticationScheme;
        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Name, Usuario)], esquema);
        await HttpContext.SignInAsync(esquema, new ClaimsPrincipal(identidad));
        return RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostSalirAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Acceso");
    }
}
