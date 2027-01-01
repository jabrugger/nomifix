<p align="center"><img src="assets/nomifix.png" alt="Icono de Nomifix" width="112"></p>

<h1 align="center">Nomifix <sup>Beta</sup></h1>

<p align="center">Renombra archivos, corrige extensiones, retira duplicados y organiza tu biblioteca en Windows.</p>

<p align="center"><b>Español</b> · <a href="README.en.md">English</a> · <a href="https://ideaworks.com.ar/software/nomifix/">Ficha</a></p>

![Resultado de procesar una carpeta con archivos ficticios](docs/img/resultado.png)

> [!WARNING]
> Nomifix está en **Beta**. Aplica los cambios directamente: **no tiene vista previa ni deshacer**.
> Probalo primero sobre una **copia** de tus archivos y **nunca** sobre carpetas de programas, proyectos de código, repositorios Git ni carpetas del sistema.

## Qué hace

- **Normaliza nombres:** ordena espacios y guiones, cambia guiones bajos por espacios, quita comas en casos como `Apellido, Nombre`, emojis, marcas de descarga (`PDFDrive`, `b-ok.xyz`, `JM`) y «versión N» al final.
- **Corrige caracteres:** `JosÃ©` → `José`.
- **Detecta extensiones por contenido:** PDF, EPUB, Office, imágenes, audio, video y comprimidos, entre otros.
- **Retira duplicados idénticos:** compara el contenido completo dentro de cada carpeta y envía las copias a la Papelera.
- **Usa los metadatos de EPUB:** `Título - Autor.epub` (opcional).
- **Clasifica:** mueve a categorías y separa libros por idioma e inicial (opcional).

Todo funciona en tu equipo, sin conexión y sin enviar datos.

## Instalación

Requiere Windows 10 u 11 de 64 bits.

1. Descargá `Nomifix-1.0.0-beta.1-win-x64.zip` desde [Releases](https://github.com/jabrugger/nomifix/releases).
2. Extraelo en una carpeta donde tengas permiso de escritura (no en `Archivos de programa`).
3. Ejecutá `Nomifix.exe`, dejando la carpeta `Lingua` a su lado. No hay instalador ni hace falta instalar .NET.

El ejecutable no está firmado digitalmente: Windows SmartScreen puede mostrar una advertencia.

## Uso

![Ventana principal](docs/img/principal.png)

1. **+ Agregar** una o más carpetas.
2. Revisá las opciones. **Están activadas al empezar:** normalizar, corregir caracteres, detectar extensiones, resolver nombres repetidos, **retirar duplicados** e **incluir subcarpetas**.
3. **Procesar archivos.** No se pide confirmación.

Para un primer intento prudente, desactivá «Incluir subcarpetas», «Retirar duplicados idénticos» y «Detectar y corregir extensiones».

### Clasificación

![Pestaña de clasificación](docs/img/clasificacion.png)

Activá **Clasificar al terminar** y elegí un destino. Los archivos que no son libros van a `Audio`, `Documentos`, `Comprimidos`, `Imagenes`, `Videos`, `Software`, `Modulos_Software` u `Otros`. Los libros van a `PDF`, `EPUB` u `Otros libros`, opcionalmente bajo su idioma y por inicial (`Español/PDF/A`). Los archivos se **mueven**.

### Deshacer a mano

`nomifix.log`, junto al ejecutable, anota cada renombrado con la ruta anterior y la nueva. No hay deshacer automático. Las copias retiradas se recuperan desde la Papelera. El registro contiene rutas completas: revisalo antes de compartirlo.

## Límites conocidos

| Caso | Qué pasa hoy |
|---|---|
| Carpetas de control de versiones, dependencias y sistema | **No se tocan** ni se recorren: `.git`, `.svn`, `.hg`, `.bzr`, `_darcs`, `CVS`, `node_modules`, `bower_components`, `vendor`, `__pycache__`, `.venv`, `venv`, `.tox`, `.vs`, `.idea`, `.vscode`, `.gradle`, la Papelera, `Windows`, `Program Files` y `ProgramData`. Tampoco lo que esté dentro de ellas. |
| El resto de un proyecto de código | **Sí se procesa.** Conservan su nombre los archivos de código (`.py`, `.js`, `.cs`, `.sh`, `.whl`, etc.) y los tipo `__init__`; los demás se normalizan como siempre. Ver abajo qué duplicados se retiran. |
| Archivos de texto sin extensión | `Makefile`, `Dockerfile`, `LICENSE`, `README`, `HEAD` y otros nombres conocidos quedan igual. Cualquier otro recibe `.txt`. |
| Formatos basados en ZIP no reconocidos | Se conservan `.cbz`, `.jar`, `.apk`, `.xpi`, `.whl`, `.kmz` y `.odg`. Otros (por ejemplo `.nupkg` o `.vsix`) pasan a `.zip`. |
| Archivos repetidos a propósito | Si son idénticos y están en la misma carpeta, solo queda uno, salvo los casos de las dos filas siguientes. Incluye, por ejemplo, archivos de configuración o datos idénticos dentro de un proyecto. |
| Archivos vacíos | **No se retiran**, aunque se llamen igual. |
| Archivos de código y nombres conocidos | `.py`, `.js`, `.cs`, `__init__`, `Makefile`, `LICENSE`, etc. **no se retiran**, salvo que el nombre termine como copia: `(1)`, ` - copia` o ` - Copy`. |
| PDF escaneados | No hay OCR: el idioma queda `Sin determinar`. |
| Unidades de red o extraíbles | No se retiran duplicados. |
| Idioma de la interfaz | Solo español. |

Los nombres existentes no se sobrescriben. Las preferencias se guardan en `%LOCALAPPDATA%\NomiFix\settings.json`; «Clasificar al terminar» y el destino no se recuerdan.

## Pendiente

Vista previa y deshacer, OCR para PDF escaneados e identificación bibliográfica.

## Compilar y probar

Con el SDK de .NET 8 o posterior:

```powershell
dotnet build Nomifix.csproj
```

```powershell
dotnet run --project Tests/Nomifix.Tests.csproj
```

Más en [CONTRIBUTING](CONTRIBUTING.md) · [CHANGELOG](CHANGELOG.md) · [SECURITY](SECURITY.md)

## Licencia

[MIT](LICENSE) © 2026 Jorge Andrés Brugger · ideaworks. Componentes de terceros: [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).
