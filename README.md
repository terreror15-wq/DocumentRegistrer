# DocumentRegistrer

Desarrollamos una aplicación web en C# y .NET para registrar, consultar, editar y eliminar documentos. La aplicación cuenta con una pantalla de inicio de sesión y un listado donde podemos consultar los documentos guardados.
Gestión de documentos
Al registrar un documento, completamos cuatro datos en el formulario: el título, el tipo, la fecha y la cantidad de páginas. Una vez guardado, podemos consultar esa información en la tabla de documentos.

También podemos buscar un documento por su título. Desde el listado podemos editar sus datos si necesitamos corregir o actualizar alguna información, o eliminar el registro cuando ya no haga falta.
Pruebas automatizadas
Utilizamos la librería Selenium WebDriver para automatizar las pruebas de la interfaz en Google Chrome. Con Selenium podemos realizar desde el código las mismas acciones que haría un usuario, como iniciar sesión, completar el formulario, seleccionar el tipo de documento y buscar un registro por su título. También podemos leer los datos de la tabla para comprobar que coincidan con los que ingresamos.

En la clase Paginas agrupamos las acciones que se repiten en las pruebas, como abrir una página, escribir en un campo, pulsar un botón y localizar un documento en el listado. De esta forma, podemos reutilizar esas acciones y dedicar cada prueba a comprobar el resultado de la operación que estamos probando.
