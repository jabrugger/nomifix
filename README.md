# Nomifix — File renamer & organizer

Renombra archivos, corrige extensiones, retira duplicados y organiza tu biblioteca en Windows.

Desarrollado en C# / Windows Forms (.NET 8).

## Nombres desde EPUB

Activar **Renombrar EPUB con autor y título de sus metadatos** para usar el formato `Título - Autor.epub`. La opción está desactivada inicialmente. Con detección de extensión activada también reconoce EPUB que tengan una extensión incorrecta.

Lee `META-INF/container.xml` para localizar el paquete OPF, selecciona el título principal cuando está indicado y reúne los autores. Excluye creadores identificados únicamente como traductores u otros roles. Sin autor usa solo el título; sin título utilizable mantiene el nombre obtenido por las otras opciones. No modifica el contenido del libro ni consulta servicios externos.

El título proviene de los metadatos: si ya está truncado allí, no puede reconstruirlo. Los nombres se adaptan a Windows y se limitan a 220 caracteres antes de agregar extensión/sufijo. Los destinos existentes nunca se sobrescriben.

## Compilación y pruebas

```powershell
dotnet build Nomifix.csproj
dotnet run --project Tests/Nomifix.Tests.csproj
```

Las comprobaciones generan archivos sintéticos en carpetas temporales y cubren EPUB, opciones independientes, extensiones, caracteres, colisiones, repetición y resumen de resultados. No usan archivos del usuario.

## Preferencias

Al cerrar, Nomifix guarda las opciones de procesamiento, las de organización de libros, «Incluir subcarpetas» y los parámetros de la pestaña **Reintentos** en `%LOCALAPPDATA%\NomiFix\settings.json`, y las recupera al abrir. **Clasificar al terminar** y la carpeta de destino no se guardan: mover archivos se activa en cada sesión.

Los reintentos se usan cuando otro programa tiene un archivo bloqueado: de 1 a 20 intentos (predeterminado 7) con 0,1 a 30 segundos de espera (predeterminado 1,5). Si el archivo de preferencias falta o está dañado, se usan los valores predeterminados.

## Reglas generales

- Con todas las operaciones desactivadas los nombres quedan intactos.
- Normalización conserva la puntuación válida, ordena espacios y guiones, transforma guiones bajos en espacios (excepto sufijos `_1`, `_2`, etc.) y elimina `versión N` únicamente al final.
- La corrección de caracteres repara secuencias UTF-8 interpretadas como Latin-1 o Windows-1252. Ya no sustituye caracteres válidos aislados como `ª`, `¡` o `ï`.
- La detección conserva la extensión cuando no reconoce el contenido. La recuperación de texto se aplica a archivos sin extensión o con `.unknown`, `.enc`, `.tmpfix` o `.bin`; no reemplaza extensiones de CSV, JSON ni código fuente por `.txt`.
- Los cambios se aplican con un solo movimiento final. Si el destino existe y los nombres únicos están desactivados, se omite el archivo sin renombrados intermedios.
- El resumen informa archivos renombrados, sin cambios, omitidos y errores. Un error al recorrer una carpeta no impide recorrer las otras carpetas accesibles. Se evitan enlaces a subdirectorios para no entrar en ciclos.

## Duplicados

La opción **Retirar duplicados idénticos** está activada por defecto. Cada carpeta se trata por separado: primero se agrupa por tamaño y luego se compara el contenido completo por bloques. Se conserva el nombre más limpio y los restantes se envían a la Papelera antes de renombrar. El reciclado automático requiere una unidad local fija; si falla, se conserva el archivo y se registra el error. Nunca se compara una carpeta con sus subcarpetas.

Los metadatos EPUB se usan automáticamente cuando el título coincide con el nombre actual o completa su prefijo truncado. Si contradicen el título del archivo, se conserva el nombre y se registra el caso para revisar. Se quita la marca inicial `JM ` y se conservan prefijos numéricos.

La identificación bibliográfica por web está anotada en `PENDIENTES.md`; aún no está implementada.

## Clasificación integrada

En la pestaña **Clasificación**, activar **Clasificar al terminar** y elegir una carpeta de destino. La opción está desactivada inicialmente. No modifica los BAT ni sus carpetas por sí sola.

- No libros: Audio, Documentos, Comprimidos, Imagenes, Videos, Software, Modulos_Software y Otros.
- Libros: PDF, EPUB y Otros libros. Con idioma activado, la estructura es `Español/PDF`, `Inglés/EPUB`, `Portugués/PDF`, etc. Con inicial activada, se agrega `A`, `B`, etc. Solo los libros usan idioma e inicial.
- El idioma se estima localmente sobre muestras de texto de PDF y EPUB. Las muestras contradictorias o insuficientes van a `Sin determinar`; otros idiomas reconocidos van a `Otros idiomas`. Los PDF escaneados necesitan OCR, pendiente para otra iteración.
- El destino puede ser una subcarpeta del origen: se excluye del recorrido para no reprocesarlo. No se permite que sea el mismo origen ni un antecesor de este. Las colisiones no sobrescriben archivos.
- Los duplicados se comparan dentro de sus carpetas originales antes de clasificar; no se eliminan copias procedentes de carpetas distintas por coincidir en el destino.

Dependencias: [PdfPig 0.1.16](https://github.com/UglyToad/PdfPig) para extracción de texto y [SearchPioneer.Lingua 2.0.0](https://github.com/searchpioneer/lingua-dotnet) para identificar idioma, ambas ejecutadas localmente. OCR y búsqueda web todavía no están implementados.

## Licencia

[MIT](LICENSE) © 2026 Jorge Andrés Brugger.
