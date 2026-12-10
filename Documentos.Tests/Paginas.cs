using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace Documentos.Tests;

internal class Paginas(IWebDriver navegador, Uri urlBase, TimeSpan pausa)
{
    private readonly WebDriverWait espera = new(navegador, TimeSpan.FromSeconds(10));

    public void Abrir(string ruta = "")
    {
        navegador.Navigate().GoToUrl(new Uri(urlBase, ruta));
        Pausar();
    }

    public IWebElement Elemento(string id) => espera.Until(driver =>
        driver.FindElements(By.Id(id)).FirstOrDefault(elemento => elemento.Displayed))!;

    public string Texto(string id) => Elemento(id).Text;

    public void Pulsar(string id)
    {
        var raiz = By.TagName("html");
        var documentoAnterior = navegador.FindElement(raiz);
        Elemento(id).Click();
        // Consulta la página actual sin enviar referencias del documento anterior a Chrome.
        espera.Until(driver => driver.FindElements(raiz).Any(actual => !actual.Equals(documentoAnterior)));
        Pausar();

    }

    public void Escribir(string id, string valor)
    {
        var campo = Elemento(id);
        campo.Clear();
        if (valor.Length > 0)
            campo.SendKeys(valor);
        Pausar();
    }

    public void Ingresar(string usuario = "admin", string contrasena = "Documentos2026*")
    {
        Abrir("Acceso");
        Escribir("usuario", usuario);
        Escribir("contrasena", contrasena);
        Pulsar("entrar");
    }

    public void Completar(string titulo, string tipo, DateOnly fecha, int paginas)
    {
        Escribir("titulo", titulo);
        ElegirTipo(tipo);
        EscribirFecha(fecha);
        Escribir("paginas", paginas.ToString(CultureInfo.InvariantCulture));
    }

    public void ElegirTipo(string tipo)
        => ElegirOpcion("tipo", tipo);

    public void ElegirOpcion(string id, string opcion)
    {
        new SelectElement(Elemento(id)).SelectByText(opcion);
        Pausar();
    }

    public void EscribirFecha(DateOnly fecha)
    {

        ((IJavaScriptExecutor)navegador).ExecuteScript(
            "arguments[0].value = arguments[1];",
            Elemento("fecha"), fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Pausar();
    }

    public void Buscar(string titulo)
    {
        Escribir("buscar-titulo", titulo);
        Pulsar("buscar");
    }

    public int CantidadDocumentos()
    {
        Elemento("lista-documentos");
        return navegador.FindElements(By.CssSelector("tbody tr[id^='documento-']")).Count;
    }

    public string[] Titulos()
    {
        Elemento("lista-documentos");
        return navegador.FindElements(By.CssSelector("tbody tr[id^='documento-'] td:first-child"))
            .Select(celda => celda.Text).ToArray();
    }

    public IWebElement? Fila(string titulo)
    {
        Elemento("lista-documentos");
        return navegador.FindElements(By.CssSelector("tbody tr[id^='documento-']"))
            .SingleOrDefault(fila => fila.FindElement(By.TagName("td")).Text == titulo);
    }

    public string[] Celdas(string titulo) =>
        (Fila(titulo) ?? throw new InvalidOperationException($"No se encontró el documento «{titulo}»."))
        .FindElements(By.TagName("td")).Take(4).Select(celda => celda.Text).ToArray();

    public void Accion(string accion, string titulo)
    {
        var fila = Fila(titulo) ?? throw new InvalidOperationException($"No se encontró el documento «{titulo}».");
        var id = fila.GetDomAttribute("id")!["documento-".Length..];
        Pulsar($"{accion}-{id}");
    }

    private void Pausar()
    {
        if (pausa > TimeSpan.Zero)
            Task.Delay(pausa).GetAwaiter().GetResult();
    }
}
