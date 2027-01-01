<p align="center"><img src="assets/nomifix.png" alt="Nomifix icon" width="112"></p>

<h1 align="center">Nomifix <sup>Beta</sup></h1>

<p align="center">Rename files, fix extensions, remove duplicates and organize your library on Windows.</p>

<p align="center"><a href="README.md">Español</a> · <b>English</b> · <a href="https://ideaworks.com.ar/software/nomifix/">Product page</a></p>

![Result of processing a folder of made-up files](docs/img/resultado.png)

> [!WARNING]
> Nomifix is in **Beta**. Changes are applied directly: **there is no preview and no undo**.
> Try it on a **copy** of your files first, and **never** on program folders, source code projects, Git repositories or system folders.

The user interface is in Spanish only.

## What it does

- **Normalizes names:** tidies spaces and hyphens, turns underscores into spaces, drops the comma in cases like `Surname, Name`, removes emojis, download tags (`PDFDrive`, `b-ok.xyz`, `JM`) and a trailing «versión N».
- **Repairs characters:** `JosÃ©` → `José`.
- **Detects extensions from content:** PDF, EPUB, Office, images, audio, video, archives and more.
- **Removes identical duplicates:** compares full contents within each folder and sends the copies to the Recycle Bin.
- **Uses EPUB metadata:** `Title - Author.epub` (optional).
- **Sorts:** moves files into categories and splits books by language and initial (optional).

Everything runs locally, offline, and no data is sent anywhere.

## Install

Requires 64-bit Windows 10 or 11.

1. Download `Nomifix-1.0.0-beta.1-win-x64.zip` from [Releases](https://github.com/jabrugger/nomifix/releases).
2. Extract it to a folder you can write to (not `Program Files`).
3. Run `Nomifix.exe`, keeping the `Lingua` folder next to it. There is no installer and .NET is not required.

The executable is not code-signed, so Windows SmartScreen may warn you.

## Use

![Main window](docs/img/principal.png)

1. **+ Agregar** (add) one or more folders.
2. Review the options. **On by default:** normalize, repair characters, detect extensions, resolve name clashes, **remove duplicates** and **include subfolders**.
3. **Procesar archivos** (process files). There is no confirmation step.

For a cautious first run, turn off «Incluir subcarpetas», «Retirar duplicados idénticos» and «Detectar y corregir extensiones».

### Sorting

![Sorting tab](docs/img/clasificacion.png)

Enable **Clasificar al terminar** and pick a destination. Non-books go to category folders (`Audio`, `Documentos`, `Imagenes`, `Videos`…). Books go to `PDF`, `EPUB` or `Otros libros`, optionally under their language and initial. Files are **moved**.

### Undoing by hand

`nomifix.log`, next to the executable, records each rename with the old and new path. There is no automatic undo. Removed copies can be restored from the Recycle Bin. The log holds full paths: check it before sharing.

## Known limits

| Case | What happens today |
|---|---|
| Version control, dependency and system folders | **Left alone** and not traversed: `.git`, `.svn`, `.hg`, `.bzr`, `_darcs`, `CVS`, `node_modules`, `bower_components`, `vendor`, `__pycache__`, `.venv`, `venv`, `.tox`, `.vs`, `.idea`, `.vscode`, `.gradle`, the Recycle Bin, `Windows`, `Program Files` and `ProgramData`. Nothing inside them is touched either. |
| The rest of a source code project | **Is processed.** Source files (`.py`, `.js`, `.cs`, `.sh`, `.whl`, etc.) and `__init__`-style names keep their name; everything else is normalized as usual. See below for which duplicates are removed. |
| Text files without extension | `Makefile`, `Dockerfile`, `LICENSE`, `README`, `HEAD` and other well-known names are left as they are. Any other gets `.txt`. |
| Unrecognized ZIP-based formats | `.cbz`, `.jar`, `.apk`, `.xpi`, `.whl`, `.kmz` and `.odg` are kept. Others (such as `.nupkg` or `.vsix`) become `.zip`. |
| Intentionally repeated files | If identical and in the same folder, only one stays, except as in the next two rows. This includes, for instance, identical configuration or data files inside a project. |
| Empty files | **Never removed**, even if named alike. |
| Source files and well-known names | `.py`, `.js`, `.cs`, `__init__`, `Makefile`, `LICENSE`, etc. are **not removed** unless the name ends like a copy: `(1)`, ` - copia` or ` - Copy`. |
| Scanned PDFs | No OCR: language is left undetermined. |
| Network or removable drives | Duplicates are not removed. |

Existing names are never overwritten. Preferences are stored in `%LOCALAPPDATA%\NomiFix\settings.json`; the sorting switch and destination are not remembered.

## Build and test

With the .NET 8 SDK or later:

```powershell
dotnet build Nomifix.csproj
```

```powershell
dotnet run --project Tests/Nomifix.Tests.csproj
```

See [CONTRIBUTING](CONTRIBUTING.md) · [CHANGELOG](CHANGELOG.md) · [SECURITY](SECURITY.md)

## License

[MIT](LICENSE) © 2026 Jorge Andrés Brugger · ideaworks. Third-party components: [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).
