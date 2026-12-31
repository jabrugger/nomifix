# Contribuir / Contributing

## Español
- Los errores y las ideas van en Issues: versión, opciones activadas, nombre original y nombre obtenido, con **archivos ficticios**.
- Los cambios van por Pull Request desde una rama. Antes de enviarlo, compilá sin advertencias y corré las pruebas.
- Toda regla que renombre, mueva o borre necesita una prueba, también del caso que **no** debe tocar.
- No incluyas nombres de archivos, capturas ni rutas reales.
- Las contribuciones se publican bajo la licencia MIT.

## English
- Report bugs and ideas in Issues: version, enabled options, original and resulting name, using **made-up files**.
- Send changes as a Pull Request from a branch. Build without warnings and run the tests first.
- Any rule that renames, moves or deletes needs a test, including the case it must **not** touch.
- Do not include real file names, screenshots or paths.
- Contributions are released under the MIT license.

## Comandos / Commands

```powershell
dotnet build Nomifix.csproj
```

```powershell
dotnet run --project Tests/Nomifix.Tests.csproj
```

Paquete de distribución / Release package (`dist/`):

```powershell
.\publicar.bat
```
