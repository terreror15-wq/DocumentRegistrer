# Registro de documentos

CRUD universitario en C# con .NET 10, ASP.NET Core Razor Pages, Entity Framework Core y SQLite. Registra el título, el tipo, la fecha y el número de páginas de cada documento. La interfaz utiliza HTML y CSS propio.

## Ejecutar la aplicación

Desde la raíz de la solución, en PowerShell:

```powershell
dotnet build Documentos.slnx
dotnet run --project Documentos.Web --no-build -- --urls http://localhost:5080
```

Abre http://localhost:5080 e inicia sesión con el usuario `admin` y la contraseña `Documentos2026*`. La aplicación crea `Documentos.Web/documentos.db` en el primer inicio. Para usar otra base, configura `Documentos__RutaDb` con una ruta absoluta antes de arrancar la aplicación.

## Ejecutar las pruebas

Instala Google Chrome. Selenium Manager obtiene el ChromeDriver compatible si hace falta. Con la aplicación activa, abre otra terminal en la raíz de la solución:

```powershell
dotnet test Documentos.Tests --no-build --logger "console;verbosity=normal"
```

Chrome se abre en modo visible. Cada prueba inicia una sesión de navegador y genera sus propios títulos, por lo que las pruebas se pueden ejecutar individualmente o en cualquier orden. Las fechas se ingresan con su valor HTML ISO desde Selenium. La aplicación no ejecuta JavaScript.

| Variable de entorno | Uso |
| --- | --- |
| `DOCUMENTOS_URL` | URL base. Por defecto, `http://localhost:5080`. |
| `DOCUMENTOS_PAUSA_MS` | Pausa opcional en milisegundos entre acciones para grabar el video. Por defecto, `250`. Usa `0` para desactivarla. |
| `DOCUMENTOS_CHROME` | Ruta al ejecutable de Chrome si está fuera de la ubicación habitual. |
| `DOCUMENTOS_CHROMEDRIVER` | Carpeta que contiene el ejecutable de ChromeDriver si se gestiona manualmente. |
| `DOCUMENTOS_REPORTES` | Carpeta de reportes. Por defecto, `reportes/` en la raíz. |

Cada ejecución genera `reportes/<fecha_hora>/index.html` y un PNG por prueba en la subcarpeta `capturas/`, siempre que Chrome esté disponible. Mantén el HTML junto a su carpeta de capturas para conservar los enlaces.

## Historias cubiertas

| Historia | Caso feliz | Caso negativo | Caso límite |
| --- | --- | --- | --- |
| HU01 · Iniciar sesión | Accede a la lista y verifica el cierre de sesión | Rechaza una contraseña incorrecta | Rechaza un usuario de 21 caracteres |
| HU02 · Registrar | Guarda datos válidos | Rechaza campos vacíos | Acepta 50 caracteres y 999 páginas |
| HU03 · Listar y buscar | Comprueba las cuatro columnas y busca un título existente | Muestra el mensaje sin coincidencias | Busca un título de 50 caracteres |
| HU04 · Editar | Cambia tipo y páginas | Rechaza una fecha futura y conserva la original | Rechaza 1000 páginas y conserva el valor anterior |
| HU05 · Eliminar | Cancela y comprueba que el registro sigue presente, luego confirma la eliminación | Avisa ante un ID inexistente y conserva otro registro | Elimina un título de 50 caracteres |

`Documentos.Web` contiene las páginas y el acceso a SQLite. `Documentos.Tests` contiene las 23 pruebas NUnit con Selenium, las operaciones de página y la generación del reporte ExtentReports.

| Historia adicional | Criterios verificados por Selenium |
| --- | --- |
| HU06 · Cerrar sesión | Regresa al acceso y protege el formulario de registro |
| HU07 · Cancelar registro | Vuelve a la lista y descarta cambios del formulario |
| HU08 · Filtrar por tipo | Combina el tipo con la búsqueda por título y contempla resultados vacíos |
| HU09 · Ordenar por fecha | Cambia el sentido del orden y conserva los filtros |
| HU10 · Consultar detalle | Muestra los cuatro campos, exige sesión y avisa ante un ID inexistente |

## Integración de las historias del sprint

1. Crea una rama feature desde develop para cada historia del Sprint Backlog y abre su pull request hacia develop. Incluye los criterios de aceptación y los resultados de las pruebas.
2. Promueve el incremento mediante un pull request de develop a qa. En qa, compila la solución, ejecuta la suite Selenium y valida los criterios de aceptación de las historias incluidas.
3. Tras validar el incremento, abre un pull request de qa a main. Conserva en el pull request la evidencia de QA y usa el incremento integrado durante la Sprint Review.

Las ramas HU01 a HU05 parten de la versión que ya contenía esas historias. Las ramas HU06 a HU10 registran los cambios y pruebas correspondientes a cada historia.
