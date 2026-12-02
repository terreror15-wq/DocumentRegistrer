using Documentos.Web;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages(opciones =>
{
    opciones.Conventions.AuthorizeFolder("/");
    opciones.Conventions.AllowAnonymousToPage("/Acceso");
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones => opciones.LoginPath = "/Acceso");

var conexion = new SqliteConnectionStringBuilder
{
    DataSource = builder.Configuration["Documentos:RutaDb"]
        ?? Path.Combine(builder.Environment.ContentRootPath, "documentos.db")
};
builder.Services.AddDbContext<RegistroDb>(opciones => opciones.UseSqlite(conexion.ToString()));

var app = builder.Build();
using (var alcance = app.Services.CreateScope())
{
    alcance.ServiceProvider.GetRequiredService<RegistroDb>().Database.EnsureCreated();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
