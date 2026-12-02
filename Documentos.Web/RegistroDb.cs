using Microsoft.EntityFrameworkCore;

namespace Documentos.Web;

public class RegistroDb(DbContextOptions<RegistroDb> opciones) : DbContext(opciones)
{
    public DbSet<Documento> Documentos => Set<Documento>();
}

public class Documento
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Tipo { get; set; } = "";
    public DateOnly Fecha { get; set; }
    public int Paginas { get; set; }
}
