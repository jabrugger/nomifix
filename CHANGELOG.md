# Changelog

## 1.0.0-beta.2 (sin publicar / unreleased)

### Español
Correcciones sobre la Beta 1 para evitar cambios que rompían archivos:

- No se recorren carpetas de control de versiones, dependencias ni sistema.
- Los archivos de código y los nombres tipo `__init__` conservan su nombre.
- `Makefile`, `HEAD`, `LICENSE` y otros nombres conocidos ya no reciben `.txt`.
- Un texto que empieza con `BM` ya no se toma por una imagen `.bmp`.
- `.whl`, `.kmz` y `.odg` ya no pasan a `.zip`.
- El retiro de duplicados no toca archivos vacíos, ni archivos de código o nombres conocidos salvo que estén marcados como copia.

Sigue sin vista previa ni deshacer. Ver los [límites conocidos](README.md#límites-conocidos).

### English
Fixes over Beta 1 for changes that could break files:

- Version control, dependency and system folders are skipped.
- Source files and `__init__`-style names keep their name.
- `Makefile`, `HEAD`, `LICENSE` and other well-known names no longer get `.txt`.
- Text starting with `BM` is no longer taken for a `.bmp` image.
- `.whl`, `.kmz` and `.odg` no longer become `.zip`.
- Duplicate removal leaves empty files alone, as well as source files and well-known names unless they are marked as copies.

There is still no preview or undo. See [known limits](README.en.md#known-limits).

## 1.0.0-beta.1 (2026-12-31)

### Español
Primera versión de prueba: normalización de nombres, reparación de caracteres, detección de extensiones por contenido, retiro de duplicados idénticos a la Papelera, nombres desde metadatos EPUB, clasificación por tipo, idioma e inicial, reintentos configurables, preferencias persistentes y diálogo «Acerca de».

### English
First test release: name normalization, character repair, content-based extension detection, identical-duplicate removal to the Recycle Bin, names from EPUB metadata, sorting by type, language and initial, configurable retries, saved preferences and an About dialog.
