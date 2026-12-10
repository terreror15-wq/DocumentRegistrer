using AventStack.ExtentReports;
using AventStack.ExtentReports.Reporter;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace Documentos.Tests;

[TestFixture, NonParallelizable]
public class PruebasDocumentos
{
    private static readonly DateOnly FechaBase = new(2020, 6, 15);
    private static readonly Uri UrlBase = new(
        (Environment.GetEnvironmentVariable("DOCUMENTOS_URL") ?? "http://localhost:5080").TrimEnd('/') + "/");

    private ChromeDriver? navegador;
    private Paginas pagina = null!;
    private ExtentReports reporte = null!;
    private ExtentTest caso = null!;
    private string carpetaReporte = "";

    [OneTimeSetUp]
    public void PrepararReporte()
    {
        DirectoryInfo? raiz = new DirectoryInfo(AppContext.BaseDirectory);
        while (raiz is not null && !File.Exists(Path.Combine(raiz.FullName, "Documentos.slnx")))
            raiz = raiz.Parent;

        var carpeta = Environment.GetEnvironmentVariable("DOCUMENTOS_REPORTES")
            ?? Path.Combine(raiz?.FullName ?? TestContext.CurrentContext.WorkDirectory, "reportes");
        carpetaReporte = Path.GetFullPath(Path.Combine(carpeta, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}"));
        Directory.CreateDirectory(Path.Combine(carpetaReporte, "capturas"));
        reporte = new ExtentReports();
        reporte.AttachReporter(new ExtentSparkReporter(Path.Combine(carpetaReporte, "index.html")));
        TestContext.Progress.WriteLine($"Reporte HTML en {Path.Combine(carpetaReporte, "index.html")}");
    }

    [SetUp]
    public void AbrirChrome()
    {
        var nombre = TestContext.CurrentContext.Test.Name;
        caso = reporte.CreateTest(nombre.Replace('_', ' ')).AssignCategory(nombre.Split('_')[0]);
        var opciones = new ChromeOptions();
        opciones.AddArgument("--window-size=1200,900");
        var binario = Environment.GetEnvironmentVariable("DOCUMENTOS_CHROME");
        if (!string.IsNullOrWhiteSpace(binario))
            opciones.BinaryLocation = binario;

        var carpetaDriver = Environment.GetEnvironmentVariable("DOCUMENTOS_CHROMEDRIVER");
        navegador = string.IsNullOrWhiteSpace(carpetaDriver)
            ? new ChromeDriver(opciones)
            : new ChromeDriver(carpetaDriver, opciones);
        var pausa = int.TryParse(Environment.GetEnvironmentVariable("DOCUMENTOS_PAUSA_MS"), out var milisegundos)
            ? TimeSpan.FromMilliseconds(Math.Max(0, milisegundos))
            : TimeSpan.FromMilliseconds(250);
        pagina = new Paginas(navegador, UrlBase, pausa);
    }

    [TearDown]
    public void GuardarResultado()
    {
        var contexto = TestContext.CurrentContext;
        var resultado = contexto.Result;
        try
        {
            if (resultado.Outcome.Status == TestStatus.Passed)
                caso.Pass("Prueba aprobada.");
            else if (resultado.Outcome.Status == TestStatus.Failed)
                caso.Fail(resultado.Message ?? "Prueba fallida.");
            else
                caso.Skip(resultado.Message ?? "Prueba omitida.");

            if (navegador is not null)
            {
                var nombre = contexto.Test.Name + ".png";
                var ruta = Path.Combine(carpetaReporte, "capturas", nombre);
                navegador.GetScreenshot().SaveAsFile(ruta);
                caso.AddScreenCaptureFromPath("capturas/" + nombre, "Captura al finalizar");
                TestContext.AddTestAttachment(ruta, "Captura al finalizar");
            }
        }
        catch (WebDriverException error)
        {
            caso.Warning($"No se pudo guardar la captura. {error.Message}");
            TestContext.Progress.WriteLine(error.Message);
        }
        finally
        {
            navegador?.Dispose();
            navegador = null;
            reporte.Flush();
        }
    }

    [OneTimeTearDown]
    public void CerrarReporte() => reporte?.Flush();

    [Test]
    public void HU01_Feliz_AbreLaListaConCredencialesValidas()
    {
        pagina.Abrir("Formulario");
        Assert.That(pagina.Elemento("usuario").Displayed, Is.True);
        pagina.Ingresar();
        Assert.That(pagina.Texto("lista-documentos"), Is.EqualTo("Documentos"));

        pagina.Pulsar("cerrar-sesion");
        pagina.Abrir();
        Assert.That(pagina.Elemento("usuario").Displayed, Is.True);
    }

    [Test]
    public void HU01_Negativa_RechazaContrasenaIncorrecta()
    {
        pagina.Ingresar(contrasena: "Incorrecta2026");
        Assert.That(pagina.Texto("error-acceso"), Is.EqualTo("Usuario o contraseña incorrectos."));
    }

    [Test]
    public void HU01_Limite_RechazaUsuarioDe21Caracteres()
    {
        pagina.Ingresar(usuario: new string('u', 21));
        Assert.That(pagina.Texto("error-usuario"), Is.EqualTo("El usuario debe tener de 4 a 20 caracteres."));
    }

    [Test]
    public void HU02_Feliz_RegistraDocumento()
    {
        pagina.Ingresar();
        var titulo = Registrar();
        Assert.That(pagina.Texto("aviso"), Is.EqualTo("Documento registrado."));
        Assert.That(pagina.Fila(titulo), Is.Not.Null);
    }

    [Test]
    public void HU02_Negativa_RechazaCamposVacios()
    {
        pagina.Ingresar();
        var cantidadInicial = pagina.CantidadDocumentos();
        pagina.Pulsar("registrar");
        pagina.Pulsar("guardar");

        Assert.Multiple(() =>
        {
            Assert.That(pagina.Texto("error-titulo"), Is.EqualTo("El título es obligatorio."));
            Assert.That(pagina.Texto("error-tipo"), Is.EqualTo("El tipo es obligatorio."));
            Assert.That(pagina.Texto("error-fecha"), Is.EqualTo("La fecha es obligatoria."));
            Assert.That(pagina.Texto("error-paginas"), Is.EqualTo("El número de páginas es obligatorio."));
        });

        pagina.Pulsar("cancelar");
        Assert.That(pagina.CantidadDocumentos(), Is.EqualTo(cantidadInicial));
    }

    [Test]
    public void HU02_Limite_AceptaTituloDe50CaracteresY999Paginas()
    {
        pagina.Ingresar();
        var titulo = Registrar(50, 999);
        Assert.That(pagina.Celdas(titulo), Is.EqualTo(new[] { titulo, "Informe", "15/06/2020", "999" }));
    }

    [Test]
    public void HU03_Feliz_MuestraLasColumnasYEncuentraUnTitulo()
    {
        pagina.Ingresar();
        var primero = Registrar();
        var segundo = Registrar();
        Assert.That(pagina.Celdas(primero), Is.EqualTo(new[] { primero, "Informe", "15/06/2020", "12" }));

        pagina.Buscar(primero);
        Assert.That(pagina.Fila(primero), Is.Not.Null);
        Assert.That(pagina.Fila(segundo), Is.Null);
    }

    [Test]
    public void HU03_Negativa_AvisaCuandoNoHayCoincidencias()
    {
        pagina.Ingresar();
        Registrar();
        pagina.Buscar(TituloUnico());
        Assert.That(pagina.Texto("sin-documentos"), Is.EqualTo("No se encontraron documentos"));
    }

    [Test]
    public void HU03_Limite_EncuentraTituloDe50Caracteres()
    {
        pagina.Ingresar();
        var titulo = Registrar(50);
        pagina.Buscar(titulo);
        Assert.That(pagina.Fila(titulo), Is.Not.Null);
    }

    [Test]
    public void HU04_Feliz_ActualizaTipoYPaginas()
    {
        pagina.Ingresar();
        var titulo = Registrar();
        pagina.Accion("editar", titulo);
        pagina.ElegirTipo("Contrato");
        pagina.Escribir("paginas", "42");
        pagina.Pulsar("guardar");

        Assert.That(pagina.Texto("aviso"), Is.EqualTo("Documento actualizado."));
        Assert.That(pagina.Celdas(titulo), Is.EqualTo(new[] { titulo, "Contrato", "15/06/2020", "42" }));
    }

    [Test]
    public void HU04_Negativa_RechazaFechaFutura()
    {
        pagina.Ingresar();
        var titulo = Registrar();
        pagina.Accion("editar", titulo);
        pagina.EscribirFecha(DateOnly.FromDateTime(DateTime.Today.AddDays(2)));
        pagina.Pulsar("guardar");

        Assert.That(pagina.Texto("error-fecha"), Is.EqualTo("La fecha no puede ser futura."));
        pagina.Pulsar("cancelar");
        Assert.That(pagina.Celdas(titulo)[2], Is.EqualTo("15/06/2020"));
    }

    [Test]
    public void HU04_Limite_Rechaza1000Paginas()
    {
        pagina.Ingresar();
        var titulo = Registrar();
        pagina.Accion("editar", titulo);
        pagina.Escribir("paginas", "1000");
        pagina.Pulsar("guardar");

        Assert.That(pagina.Texto("error-paginas"), Is.EqualTo("Ingrese un número entero de 1 a 999."));
        pagina.Pulsar("cancelar");
        Assert.That(pagina.Celdas(titulo)[3], Is.EqualTo("12"));
    }

    [Test]
    public void HU05_Feliz_ConservaAlCancelarYEliminaAlConfirmar()
    {
        pagina.Ingresar();
        var titulo = Registrar();
        pagina.Accion("eliminar", titulo);
        Assert.That(pagina.Texto("titulo-confirmacion"), Is.EqualTo(titulo));
        pagina.Pulsar("cancelar-eliminar");
        Assert.That(pagina.Fila(titulo), Is.Not.Null);

        Eliminar(titulo);
        Assert.That(pagina.Texto("aviso"), Is.EqualTo("Documento eliminado."));
        Assert.That(pagina.Fila(titulo), Is.Null);
    }

    [Test]
    public void HU05_Negativa_IdInexistenteConservaOtrosDocumentos()
    {
        pagina.Ingresar();
        var titulo = Registrar();
        pagina.Abrir("Eliminar/-1");
        Assert.That(pagina.Texto("aviso"), Is.EqualTo("El documento no existe."));
        Assert.That(pagina.Fila(titulo), Is.Not.Null);
    }

    [Test]
    public void HU05_Limite_EliminaTituloDe50Caracteres()
    {
        pagina.Ingresar();
        var titulo = Registrar(50);
        Eliminar(titulo);
        Assert.That(pagina.Texto("aviso"), Is.EqualTo("Documento eliminado."));
        Assert.That(pagina.Fila(titulo), Is.Null);
    }

    [Test]
    public void HU06_CierraLaSesionYProtegeElFormulario()
    {
        pagina.Ingresar();
        pagina.Pulsar("registrar");
        pagina.Elemento("guardar");
        pagina.Pulsar("cerrar-sesion");
        Assert.That(pagina.Elemento("entrar").Displayed, Is.True);

        pagina.Abrir("Formulario");
        Assert.That(pagina.Elemento("entrar").Displayed, Is.True);
    }

    [Test]
    public void HU07_CancelaElFormularioVacio()
    {
        pagina.Ingresar();
        pagina.Pulsar("registrar");
        pagina.Pulsar("cancelar");
        Assert.That(pagina.Texto("lista-documentos"), Is.EqualTo("Documentos"));
    }

    [Test]
    public void HU07_CancelaConDatosValidosSinGuardar()
    {
        pagina.Ingresar();
        var titulo = TituloUnico();
        pagina.Pulsar("registrar");
        pagina.Completar(titulo, "Factura", FechaBase, 24);
        pagina.Pulsar("cancelar");
        pagina.Elemento("lista-documentos");

        navegador!.Navigate().Refresh();
        pagina.Buscar(titulo);
        Assert.That(pagina.Fila(titulo), Is.Null);
    }

    [Test]
    public void HU08_FiltraPorTipoYCombinaConLaBusqueda()
    {
        pagina.Ingresar();
        var prefijo = TituloUnico();
        var carta = Registrar(prefijo + " A", "Carta", FechaBase, 12);
        var informe = Registrar(prefijo + " B", "Informe", FechaBase, 12);

        pagina.ElegirOpcion("filtrar-tipo", "Carta");
        pagina.Pulsar("buscar");
        Assert.That(pagina.Fila(carta), Is.Not.Null);
        Assert.That(pagina.Fila(informe), Is.Null);

        pagina.Buscar(prefijo);
        Assert.That(pagina.Titulos(), Is.EqualTo(new[] { carta }));

        pagina.ElegirOpcion("filtrar-tipo", "Todos");
        pagina.Pulsar("buscar");
        Assert.That(pagina.Elemento("buscar-titulo").GetDomProperty("value"), Is.EqualTo(prefijo));
        Assert.That(pagina.Titulos(), Is.EquivalentTo(new[] { carta, informe }));

        pagina.ElegirOpcion("filtrar-tipo", "Factura");
        pagina.Pulsar("buscar");
        Assert.That(pagina.Texto("sin-documentos"), Is.EqualTo("No se encontraron documentos"));
    }

    [Test]
    public void HU09_OrdenaPorFechaEnAmbosSentidosYConservaLosFiltros()
    {
        pagina.Ingresar();
        var prefijo = TituloUnico();
        var reciente = Registrar(prefijo + " R", "Contrato", new DateOnly(2021, 1, 1), 12);
        var antiguo = Registrar(prefijo + " A", "Contrato", new DateOnly(2019, 12, 31), 12);
        var intermedio = Registrar(prefijo + " I", "Contrato", FechaBase, 12);
        Registrar(prefijo + " C", "Carta", FechaBase, 12);
        Registrar(TituloUnico(), "Contrato", FechaBase, 12);

        pagina.ElegirOpcion("filtrar-tipo", "Contrato");
        pagina.Buscar(prefijo);
        Assert.That(pagina.Titulos(), Is.EqualTo(new[] { intermedio, antiguo, reciente }));

        pagina.ElegirOpcion("orden-fecha", "Más recientes primero");
        pagina.Pulsar("buscar");
        Assert.That(pagina.Titulos(), Is.EqualTo(new[] { reciente, intermedio, antiguo }));

        pagina.ElegirOpcion("orden-fecha", "Más antiguos primero");
        pagina.Pulsar("buscar");
        Assert.That(pagina.Titulos(), Is.EqualTo(new[] { antiguo, intermedio, reciente }));
        Assert.That(pagina.Elemento("buscar-titulo").GetDomProperty("value"), Is.EqualTo(prefijo));
        Assert.That(pagina.Elemento("filtrar-tipo").GetDomProperty("value"), Is.EqualTo("Contrato"));
    }

    [Test]
    public void HU10_MuestraLosCuatroCamposDelDocumentoSeleccionadoYVuelve()
    {
        pagina.Ingresar();
        var titulo = Registrar(TituloUnico(), "Factura", new DateOnly(2022, 3, 9), 37);
        Registrar();
        pagina.Accion("detalle", titulo);

        Assert.Multiple(() =>
        {
            Assert.That(pagina.Texto("detalle-titulo"), Is.EqualTo(titulo));
            Assert.That(pagina.Texto("detalle-tipo"), Is.EqualTo("Factura"));
            Assert.That(pagina.Texto("detalle-fecha"), Is.EqualTo("09/03/2022"));
            Assert.That(pagina.Texto("detalle-paginas"), Is.EqualTo("37"));
        });

        pagina.Pulsar("volver-lista");
        Assert.That(pagina.Fila(titulo), Is.Not.Null);
    }

    [Test]
    public void HU10_AvisaSiElIdentificadorNoExiste()
    {
        pagina.Ingresar();
        pagina.Abrir("Detalle/-1");
        Assert.That(pagina.Texto("aviso"), Is.EqualTo("El documento no existe."));
        Assert.That(pagina.Texto("lista-documentos"), Is.EqualTo("Documentos"));
    }

    [Test]
    public void HU10_ExigeIniciarSesionParaConsultarElDetalle()
    {
        pagina.Abrir("Detalle/1");
        Assert.That(pagina.Elemento("entrar").Displayed, Is.True);
    }

    private string Registrar(int largo = 42, int paginas = 12) =>
        Registrar(TituloUnico(largo), "Informe", FechaBase, paginas);

    private string Registrar(string titulo, string tipo, DateOnly fecha, int paginas)
    {
        pagina.Pulsar("registrar");
        pagina.Completar(titulo, tipo, fecha, paginas);
        pagina.Pulsar("guardar");
        pagina.Elemento("lista-documentos");
        return titulo;
    }

    private static string TituloUnico(int largo = 42) => $"Documento {Guid.NewGuid():N}".PadRight(largo, 'x')[..largo];

    private void Eliminar(string titulo)
    {
        pagina.Accion("eliminar", titulo);
        Assert.That(pagina.Texto("titulo-confirmacion"), Is.EqualTo(titulo));
        pagina.Pulsar("confirmar-eliminar");
    }
}
