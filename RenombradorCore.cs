using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Nomifix;

/// <summary>
/// Opciones configurables desde la interfaz. Cada check de la UI mapea a una propiedad.
/// Incluye parámetros de reintentos para archivos bloqueados.
/// </summary>
public class OpcionesRenombrado
{
    public bool CorregirCaracteres { get; set; } = true;
    public bool NormalizarNombres { get; set; } = true;
    public bool DetectarExtensionPorContenido { get; set; } = true;
    public bool GenerarNombreUnico { get; set; } = true;
    public bool UsarMetadatosEpub { get; set; } = false;
    public bool EliminarDuplicados { get; set; } = true;
    public bool ClasificarArchivos { get; set; }
    public bool ClasificarPorIdioma { get; set; } = true;
    public bool ClasificarPorInicial { get; set; }
    public string CarpetaDestino { get; set; } = "";
    public bool IncluirSubcarpetas { get; set; } = true;

    // Parámetros de reintentos para archivos bloqueados (desde persistencia)
    public int MaxIntentos { get; set; } = 7;
    public double EsperaSegundos { get; set; } = 1.5;
}

/// <summary>
/// Núcleo de la versión C#: reglas independientes, detección de formatos y renombrado
/// sin sobrescrituras. Si el formato no se reconoce, se conserva la extensión existente.
/// </summary>
public static class RenombradorCore
{
    // ------------------------------------------------------------------
    // Carpetas y nombres que no se deben tocar
    // ------------------------------------------------------------------

    private static readonly HashSet<string> CarpetasProtegidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".svn", ".hg", ".bzr", "_darcs", "CVS",
        "node_modules", "bower_components", "vendor", "__pycache__", ".venv", "venv", ".tox",
        ".vs", ".idea", ".vscode", ".gradle",
        "$RECYCLE.BIN", "System Volume Information"
    };

    private static readonly string[] CarpetasDeSistema = new[]
    {
        Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles,
        Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonApplicationData
    }.Select(f => Environment.GetFolderPath(f)).Where(p => p.Length > 0).ToArray();

    /// <summary>Solo examina la ruta: no lee ni modifica el disco.</summary>
    internal static bool EsCarpetaProtegida(string ruta) =>
        Path.GetFullPath(ruta).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(CarpetasProtegidas.Contains) ||
        CarpetasDeSistema.Any(sistema => DentroDe(ruta, sistema));

    // En el código, los guiones bajos son parte del nombre que otros archivos usan.
    private static readonly HashSet<string> ExtensionesDeCodigo = new(StringComparer.OrdinalIgnoreCase)
    {
        ".py", ".pyi", ".pyw", ".whl", ".rb", ".js", ".mjs", ".cjs", ".ts", ".tsx", ".jsx", ".vue", ".svelte",
        ".java", ".kt", ".scala", ".c", ".h", ".cpp", ".hpp", ".cs", ".cshtml", ".razor", ".vb", ".go", ".rs",
        ".php", ".swift", ".dart", ".lua", ".pl", ".sh", ".bash", ".ps1", ".psm1", ".psd1", ".bat", ".cmd",
        ".sql", ".css", ".scss"
    };

    private static readonly HashSet<string> TextosSinExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        "Makefile", "GNUmakefile", "Dockerfile", "Containerfile", "Rakefile", "Gemfile", "Procfile",
        "Vagrantfile", "Jenkinsfile", "Brewfile", "Justfile", "CODEOWNERS", "gradlew", "mvnw",
        "LICENSE", "LICENCE", "COPYING", "NOTICE", "README", "CHANGELOG", "AUTHORS", "CONTRIBUTING",
        "INSTALL", "VERSION",
        "HEAD", "FETCH_HEAD", "ORIG_HEAD", "MERGE_HEAD", "COMMIT_EDITMSG", "packed-refs",
        "config", "description", "hosts"
    };

    internal static bool ConservarNombre(string original) =>
        TextosSinExtension.Contains(original) ||
        ExtensionesDeCodigo.Contains(Path.GetExtension(original)) ||
        Regex.IsMatch(Path.GetFileNameWithoutExtension(original), "^__.+__$");

    // ------------------------------------------------------------------
    // Normalización de nombres
    // ------------------------------------------------------------------

    public static string NormalizarNombre(string nombre)
    {
        nombre = LimpiarMarcas(nombre);
        var sufijo = Regex.Match(nombre, @"_[1-9]\d*$").Value;
        if (sufijo.Length > 0) nombre = nombre[..^sufijo.Length];
        nombre = nombre.Normalize(NormalizationForm.FormC).Replace('\u2013', '-').Replace('_', ' ');
        nombre = Regex.Replace(nombre, @"\s+", " ").Trim();
        nombre = Regex.Replace(nombre, @"-+", "-");
        nombre = Regex.Replace(nombre, @"(?:^|[\s·-]+)versi[óo]n\s*\d+\s*$", "", RegexOptions.IgnoreCase);
        nombre = Regex.Replace(nombre, @"^([^,]+),\s+([^.]+?(?=\.|\s\w|$))", "$1 $2");
        return nombre.Trim(' ', '-', '.') + sufijo;
    }

    internal static string LimpiarMarcas(string nombre)
    {
        nombre = Regex.Replace(nombre, @"^\s*JM[ _]+|\(JM\)|\[JM\]|\(?b-ok\.xyz\)?|\(?PDFDrive(?:\.com)?\)?", " ", RegexOptions.IgnoreCase);
        return Regex.Replace(nombre, @"[\uD83C-\uD83E][\uDC00-\uDFFF]|[\u2600-\u27BF\uFE0F\u200D]", "");
    }
    // ------------------------------------------------------------------
    // Corrección de caracteres mal codificados (mojibake)
    // ------------------------------------------------------------------

    private static readonly (string Mal, string Bien)[] Correcciones = CrearCorrecciones();

    private static (string, string)[] CrearCorrecciones()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var mappings = new Dictionary<string, string>();
        var encodings = new[] { Encoding.Latin1, Encoding.GetEncoding(1252) };
        // Corregir secuencias UTF-8 mal interpretadas, nunca caracteres aislados válidos.
        foreach (int code in Enumerable.Range(0xA0, 0x250 - 0xA0).Concat(Enumerable.Range(0x2010, 0x20)))
        {
            string correct = char.ConvertFromUtf32(code);
            foreach (var encoding in encodings)
            {
                string broken = encoding.GetString(Encoding.UTF8.GetBytes(correct));
                if (broken != correct && broken.Length > 1) mappings[broken] = correct;
            }
        }
        return mappings.OrderByDescending(p => p.Key.Length).Select(p => (p.Key, p.Value)).ToArray();
    }

    public static string CorregirCaracteres(string nombre)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            string anterior = nombre;
            foreach (var (mal, bien) in Correcciones) nombre = nombre.Replace(mal, bien);
            if (anterior == nombre) break;
        }
        return nombre;
    }
    // ------------------------------------------------------------------
    // Heurística de extensión probable
    // ------------------------------------------------------------------

    public static bool EsExtensionProbable(string extConPunto)
    {
        if (string.IsNullOrEmpty(extConPunto)) return false;

        string limpia = extConPunto.TrimStart('.').ToLowerInvariant();

        if (limpia.Length < 1 || limpia.Length > 5) return false;

        if (!Regex.IsMatch(limpia, @"^[a-z0-9]+$"))
        {
            if (limpia == "7z") return true; // Caso especial
            return false;
        }

        return true;
    }

    // ------------------------------------------------------------------
    // Detección de extensión por contenido (firma del archivo)
    // ------------------------------------------------------------------

    private static bool EmpiezaCon(byte[] datos, int leidos, byte[] firma)
    {
        if (leidos < firma.Length) return false;
        for (int i = 0; i < firma.Length; i++)
            if (datos[i] != firma[i]) return false;
        return true;
    }

    private static bool Contiene(byte[] datos, int leidos, byte[] patron)
    {
        if (leidos < patron.Length) return false;
        for (int i = 0; i + patron.Length <= leidos; i++)
        {
            bool ok = true;
            for (int j = 0; j < patron.Length; j++)
                if (datos[i + j] != patron[j]) { ok = false; break; }
            if (ok) return true;
        }
        return false;
    }

    private static string TrimAscii(byte[] datos, int offset, int count)
    {
        // Equivalente al strip() de bytes de Python sobre espacios/tab/CR/LF
        int fin = offset + count;
        int a = offset, b = fin;
        while (a < b && (datos[a] == 0x20 || datos[a] == 9 || datos[a] == 10 || datos[a] == 13)) a++;
        while (b > a && (datos[b - 1] == 0x20 || datos[b - 1] == 9 || datos[b - 1] == 10 || datos[b - 1] == 13)) b--;
        return Encoding.ASCII.GetString(datos, a, b - a);
    }

    // «BM» son solo dos letras: exigir además una cabecera BMP coherente.
    private static bool EsBmp(byte[] datos, int leidos)
    {
        if (leidos < 26 || datos[0] != (byte)'B' || datos[1] != (byte)'M') return false;
        if (BitConverter.ToUInt32(datos, 6) != 0) return false; // Reservado.
        uint cabecera = BitConverter.ToUInt32(datos, 14);
        return cabecera is 12 or 16 or 40 or 52 or 56 or 64 or 108 or 124 &&
            BitConverter.ToUInt32(datos, 10) >= 14 + cabecera;
    }

    private static bool EsTextoPlano(byte[] datos, int leidos)
    {
        if (leidos == 0) return false;
        try
        {
            string text;
            if (leidos >= 2 && datos[0] == 0xFF && datos[1] == 0xFE)
                text = new UnicodeEncoding(false, true, true).GetString(datos, 2, leidos - 2);
            else if (leidos >= 2 && datos[0] == 0xFE && datos[1] == 0xFF)
                text = new UnicodeEncoding(true, true, true).GetString(datos, 2, leidos - 2);
            else
            {
                var decoder = new UTF8Encoding(false, true).GetDecoder();
                var chars = new char[leidos];
                decoder.Convert(datos, 0, leidos, chars, 0, chars.Length, false,
                    out _, out int usados, out _);
                text = new string(chars, 0, usados);
            }
            return text.Length > 0 && text.All(c => !char.IsControl(c) || c is '\r' or '\n' or '\t');
        }
        catch (DecoderFallbackException) { return false; }
    }
    public static string? ObtenerExtensionPorContenido(string filePath, string hintName)
    {
        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var header = new byte[8192];
            int leidos = fs.Read(header, 0, header.Length);

            if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("%PDF"))) return "pdf";
            else if (EmpiezaCon(header, leidos, [0x50, 0x4B, 0x03, 0x04]) ||
                     EmpiezaCon(header, leidos, [0x50, 0x4B, 0x05, 0x06]) ||
                     EmpiezaCon(header, leidos, [0x50, 0x4B, 0x07, 0x08]))
            {
                return MetadatosEpub.DetectarFormatoZip(fs, hintName);
            }
            else if (EmpiezaCon(header, leidos, [0xFF, 0xD8, 0xFF])) return "jpg";
            else if (EmpiezaCon(header, leidos, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "png";
            else if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("GIF87a")) ||
                     EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("GIF89a"))) return "gif";
            else if (EmpiezaCon(header, leidos, [0x49, 0x49, 0x2A, 0x00]) ||
                     EmpiezaCon(header, leidos, [0x4D, 0x4D, 0x00, 0x2A])) return "tiff";
            else if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("RIFF")))
            {
                fs.Seek(8, SeekOrigin.Begin);
                var fmt = new byte[4];
                int lfmt = fs.Read(fmt, 0, 4);
                string sFmt = lfmt == 4 ? Encoding.ASCII.GetString(fmt) : "";
                if (sFmt == "WAVE") return "wav";
                else if (sFmt == "AVI ") return "avi";
                else if (sFmt == "WEBP") return "webp";
            }
            else if (EmpiezaCon(header, leidos, [0x00, 0x00, 0x01, 0xBA]) ||
                     EmpiezaCon(header, leidos, [0x00, 0x00, 0x01, 0xB3])) return "mpeg";
            else if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("MThd"))) return "midi";
            else if (EsBmp(header, leidos)) return "bmp";
            else if (EmpiezaCon(header, leidos, [0x1F, 0x8B, 0x08])) return "gz";
            else if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("ID3")) ||
                     (leidos > 8 && header[4] == (byte)'f' && header[5] == (byte)'t' &&
                      header[6] == (byte)'y' && header[7] == (byte)'p'))
            {
                string ftypeSig = leidos > 12 ? TrimAscii(header, 8, 4) : TrimAscii(header, 8, Math.Max(0, leidos - 8));
                if (ftypeSig == "M4A") return "m4a";
                if (ftypeSig == "M4B") return "m4b";
                if (ftypeSig is "mp41" or "mp42" or "isom" or "iso2" or "avc1") return "mp4";
                if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("ID3"))) return "mp3";
                return null; // ftyp desconocido
            }
            else if (EmpiezaCon(header, leidos, [0x7B, 0x5C, 0x72, 0x74, 0x66])) return "rtf"; // "{\rtf"
            else if (EmpiezaCon(header, leidos, [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1]))
            {
                return null; // OLE es compartido por varios formatos.
            }
            else if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("Rar!\x1A\x07\x00")) ||
                     EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("Rar!\x1A\x07\x01\x00"))) return "rar";
            else if (EmpiezaCon(header, leidos, [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C])) return "7z";
            else if (EmpiezaCon(header, leidos, Encoding.ASCII.GetBytes("AT&TFORM")))
            {
                if (leidos >= 16 && Encoding.ASCII.GetString(header, 12, 4) is "DJVU" or "DJVM") return "djvu";
            }
            else if (EsTextoPlano(header, leidos))
            {
                string ext = Path.GetExtension(hintName).ToLowerInvariant();
                if (ext is "" or ".unknown" or ".enc" or ".tmpfix" or ".bin" &&
                    !TextosSinExtension.Contains(hintName)) return "txt";
            }
        }
        catch (Exception)
        {
            // Se registra desde el llamador si es necesario
        }
        return null;
    }

    // ------------------------------------------------------------------
    // Renombrado con reintentos (archivos bloqueados)
    // ------------------------------------------------------------------

    private static bool EsViolacionDeComparticion(IOException ex)
    {
        // WinError 32 (ERROR_SHARING_VIOLATION) / 33 (ERROR_LOCK_VIOLATION)
        int codigo = ex.HResult & 0xFFFF;
        return codigo == 0x20 || codigo == 0x21;
    }

    public static bool RenombrarConReintentos(string rutaOrigen, string rutaDestino,
        OpcionesRenombrado opciones, Action<string> consola, Action<string, string> log)
    {
        string nombreOrigen = Path.GetFileName(rutaOrigen);
        string nombreDestino = Path.GetFileName(rutaDestino);

        for (int i = 0; i < opciones.MaxIntentos; i++)
        {
            try
            {
                File.Move(rutaOrigen, rutaDestino);
                return true;
            }
            catch (IOException ex)
            {
                if (EsViolacionDeComparticion(ex) && i < opciones.MaxIntentos - 1)
                {
                    consola($"⏳ Archivo '{nombreOrigen}' bloqueado. Reintentando en {opciones.EsperaSegundos}s... ({i + 1}/{opciones.MaxIntentos})");
                    log("WARNING", $"Archivo '{rutaOrigen}' bloqueado. Reintentando en {opciones.EsperaSegundos}s... ({i + 1}/{opciones.MaxIntentos})");
                    Thread.Sleep(TimeSpan.FromSeconds(opciones.EsperaSegundos));
                    continue;
                }

                consola($"❌ Error OS renombrando '{nombreOrigen}' a '{nombreDestino}': {ex.Message}");
                log("ERROR", $"Error OS renombrando {rutaOrigen} a {rutaDestino}: {ex.Message}");
                return false;
            }
            catch (Exception exGen)
            {
                consola($"❌ Error general renombrando '{nombreOrigen}' a '{nombreDestino}': {exGen.Message}");
                log("ERROR", $"Error general renombrando {rutaOrigen} a {rutaDestino}: {exGen.Message}");
                return false;
            }
        }

        consola($"❌ Falló el renombrado de '{nombreOrigen}' a '{nombreDestino}' tras {opciones.MaxIntentos} intentos.");
        log("ERROR", $"Falló el renombrado de {rutaOrigen} a {rutaDestino} tras {opciones.MaxIntentos} intentos.");
        return false;
    }

    // ------------------------------------------------------------------
    // Generación de nombre único
    // ------------------------------------------------------------------

    public static string GenerarNombreUnico(string carpeta, string nombreBase, string extension, string? rutaOrigen = null)
    {
        string nombreActual = nombreBase;
        string NombreConExt() => string.IsNullOrEmpty(extension)
            ? nombreActual
            : $"{nombreActual}.{extension}";

        string path = Path.Combine(carpeta, NombreConExt());
        int contador = 1;
        while (File.Exists(path) || Directory.Exists(path))
        {
            if (rutaOrigen is not null && string.Equals(Path.GetFullPath(path),
                Path.GetFullPath(rutaOrigen), StringComparison.OrdinalIgnoreCase)) break;
            nombreActual = $"{nombreBase}_{contador}";
            path = Path.Combine(carpeta, NombreConExt());
            contador++;
        }
        return NombreConExt();
    }

    // ------------------------------------------------------------------

    // Procesamiento: calcular primero y aplicar un único cambio.
    // ------------------------------------------------------------------
    public static string ProponerNombre(string ruta, string original, OpcionesRenombrado opciones, Action<string, string> log)
    {
            string extension = Path.GetExtension(original);
            string nombre = Path.GetFileNameWithoutExtension(original);
            string? detectada = opciones.DetectarExtensionPorContenido ? ObtenerExtensionPorContenido(ruta, original) : null;
            bool sufijoNoEsExtension = detectada is not null && !EsExtensionProbable(extension) &&
                extension.ToLowerInvariant() is not ".unknown" and not ".tmpfix";
            if (sufijoNoEsExtension) nombre = original;
            if (opciones.CorregirCaracteres) nombre = CorregirCaracteres(nombre);
            bool conservarNombre = ConservarNombre(original);
            if (opciones.NormalizarNombres && !conservarNombre)
            {
                string normalizado = NormalizarNombre(nombre);
                if (!string.IsNullOrWhiteSpace(normalizado)) nombre = normalizado;
            }
            if (opciones.DetectarExtensionPorContenido)
            {
                if (detectada is not null && !ExtensionEquivalente(extension, detectada))
                    extension = "." + detectada;
            }
            if (sufijoNoEsExtension && detectada is not null)
            {
                // Sufijos de exportación como «.pdf · versión 1» no son parte del título.
                nombre = Regex.Replace(nombre, @"\." + Regex.Escape(detectada) +
                    @"(?:\s*[·-]?\s*versi[óo]n(?:\s*\d+)?)?['’]?$", "", RegexOptions.IgnoreCase).TrimEnd(' ', '.', '·');
            }
            if (opciones.UsarMetadatosEpub && extension.Equals(".epub", StringComparison.OrdinalIgnoreCase))
                nombre = MetadatosEpub.ObtenerNombre(ruta, log, original) ?? nombre;
            if (opciones.NormalizarNombres && opciones.UsarMetadatosEpub && !conservarNombre)
                nombre = LimpiarMarcas(nombre).Trim();

            return nombre + extension;
    }

    private enum EstadoArchivo { SinCambios, Renombrado, Clasificado, Omitido, Error }

    public static bool ProcesarUnArchivo(string rutaCompleta, string nombreOriginal, string root,
        OpcionesRenombrado opciones, Action<string> consola, Action<string, string> log) =>
        ProcesarArchivo(rutaCompleta, nombreOriginal, root, opciones, consola, log)
            is EstadoArchivo.SinCambios or EstadoArchivo.Renombrado or EstadoArchivo.Clasificado;

    private static EstadoArchivo ProcesarArchivo(string ruta, string original, string carpeta,
        OpcionesRenombrado opciones, Action<string> consola, Action<string, string> log)
    {
        try
        {
            string destinoNombre = ProponerNombre(ruta, original, opciones, log);
            string extension = Path.GetExtension(destinoNombre);
            string nombre = Path.GetFileNameWithoutExtension(destinoNombre);
            if (destinoNombre == original && !opciones.ClasificarArchivos) return EstadoArchivo.SinCambios;
            // No inventar nombres vacíos/reservados ni truncar títulos silenciosamente.
            if (string.IsNullOrWhiteSpace(nombre) || destinoNombre.Length > 255 ||
                destinoNombre.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                destinoNombre.EndsWith(' ') || destinoNombre.EndsWith('.') ||
                Regex.IsMatch(destinoNombre, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])($|\.)", RegexOptions.IgnoreCase))
            {
                log("WARNING", $"Sin cambios: el nombre propuesto para '{original}' no es válido en Windows.");
                return EstadoArchivo.Omitido;
            }
            if (opciones.ClasificarArchivos)
            {
                if (string.IsNullOrWhiteSpace(opciones.CarpetaDestino)) throw new ArgumentException("Elegí una carpeta de destino.");
                carpeta = Clasificador.CarpetaDestino(ruta, destinoNombre, opciones, log);
            }
            string destino = Path.Combine(carpeta, destinoNombre);
            bool MismaRuta(string path) => string.Equals(Path.GetFullPath(path), Path.GetFullPath(ruta), StringComparison.OrdinalIgnoreCase);
            if (string.Equals(Path.GetFullPath(destino), Path.GetFullPath(ruta), StringComparison.Ordinal)) return EstadoArchivo.SinCambios;
            if (!MismaRuta(destino) && (File.Exists(destino) || Directory.Exists(destino)))
            {
                if (!opciones.GenerarNombreUnico)
                {
                    log("WARNING", $"Omitido '{original}': '{destinoNombre}' ya existe.");
                    return EstadoArchivo.Omitido;
                }
                destinoNombre = GenerarNombreUnico(carpeta, nombre, extension.TrimStart('.'), ruta);
                destino = Path.Combine(carpeta, destinoNombre);
                if (MismaRuta(destino)) return EstadoArchivo.SinCambios;
            }
            if (opciones.ClasificarArchivos) Directory.CreateDirectory(carpeta);
            if (!RenombrarConReintentos(ruta, destino, opciones, consola, log)) return EstadoArchivo.Error;
            consola($"✅ {original} → {destinoNombre}");
            log("INFO", $"Renombrado: '{ruta}' → '{destino}'");
            return opciones.ClasificarArchivos ? EstadoArchivo.Clasificado : EstadoArchivo.Renombrado;
        }
        catch (Exception ex)
        {
            log("ERROR", $"No se pudo procesar '{ruta}': {ex.Message}");
            return EstadoArchivo.Error;
        }
    }

    private static bool ExtensionEquivalente(string actual, string detectada)
    {
        actual = actual.TrimStart('.').ToLowerInvariant();
        return actual == detectada || (actual, detectada) is
            ("jpeg", "jpg") or ("tif", "tiff") or ("mid", "midi") or ("mpg", "mpeg");
    }

    public static ResultadoProceso ProcesarCarpeta(string directorioBase, OpcionesRenombrado opciones,
        Action<string> consola, Action<string, string> log)
    {
        var resultado = new ResultadoProceso();
        if (opciones.ClasificarArchivos && (string.IsNullOrWhiteSpace(opciones.CarpetaDestino) ||
            DentroDe(directorioBase, opciones.CarpetaDestino)))
            throw new ArgumentException("La carpeta de origen debe estar fuera de la carpeta de destino.");
        var archivos = new List<string>();
        var pendientes = new Stack<string>();
        void Proteger(string ruta)
        {
            consola($"🛡️ Carpeta protegida, no se toca: {ruta}");
            log("INFO", $"Carpeta protegida (control de versiones, dependencias o sistema), sin cambios: '{ruta}'");
        }
        if (EsCarpetaProtegida(directorioBase))
        {
            Proteger(directorioBase);
            resultado.Omitidos++;
            return resultado;
        }
        pendientes.Push(Path.GetFullPath(directorioBase));
        // Enumerar antes de renombrar. Un directorio inaccesible no cancela a sus hermanos.
        while (pendientes.TryPop(out var carpeta))
        {
            try
            {
                archivos.AddRange(Directory.GetFiles(carpeta));
                if (opciones.IncluirSubcarpetas)
                    foreach (var sub in Directory.GetDirectories(carpeta))
                    {
                        if (EsCarpetaProtegida(sub)) Proteger(sub);
                        else if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0 &&
                            !(opciones.ClasificarArchivos && DentroDe(sub, opciones.CarpetaDestino))) pendientes.Push(sub);
                    }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                resultado.Errores++;
                log("ERROR", $"No se pudo recorrer '{carpeta}': {ex.Message}");
            }
        }
        string? propio = Environment.ProcessPath;
        string logPropio = Path.Combine(AppContext.BaseDirectory, "nomifix.log");
        var candidatos = archivos.Where(ruta => !string.Equals(ruta, propio, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(ruta, logPropio, StringComparison.OrdinalIgnoreCase) && !EsScriptClasificador(ruta)).ToList();
        var retirados = opciones.EliminarDuplicados
            ? Duplicados.Retirar(candidatos, resultado, log)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string ruta in archivos)
        {
            if (retirados.Contains(ruta)) continue;
            if (EsScriptClasificador(ruta) || string.Equals(ruta, propio, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ruta, logPropio, StringComparison.OrdinalIgnoreCase))
            {
                resultado.Omitidos++;
                continue;
            }
            switch (ProcesarArchivo(ruta, Path.GetFileName(ruta), Path.GetDirectoryName(ruta)!, opciones, consola, log))
            {
                case EstadoArchivo.Renombrado: resultado.Renombrados++; break;
                case EstadoArchivo.Clasificado: resultado.Clasificados++; break;
                case EstadoArchivo.SinCambios: resultado.SinCambios++; break;
                case EstadoArchivo.Omitido: resultado.Omitidos++; break;
                case EstadoArchivo.Error: resultado.Errores++; break;
            }
        }
        return resultado;
    }

    private static bool EsScriptClasificador(string ruta) => Path.GetFileName(ruta).ToLowerInvariant() is
        "!clasificador.bat" or "!clasificador_por_titulo.bat" or "iniciar.bat";

    private static bool DentroDe(string ruta, string carpeta)
    {
        ruta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ruta));
        carpeta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(carpeta));
        return ruta.Equals(carpeta, StringComparison.OrdinalIgnoreCase) ||
            ruta.StartsWith(carpeta + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class ResultadoProceso
{
    public int Duplicados { get; set; }
    public int Clasificados { get; set; }
    public int Renombrados { get; set; }
    public int SinCambios { get; set; }
    public int Omitidos { get; set; }
    public int Errores { get; set; }
    public void Sumar(ResultadoProceso otro)
    {
        Renombrados += otro.Renombrados; SinCambios += otro.SinCambios;
        Omitidos += otro.Omitidos; Errores += otro.Errores;
        Duplicados += otro.Duplicados;
        Clasificados += otro.Clasificados;
    }
    public override string ToString() => $"{Renombrados} renombrados · {Clasificados} clasificados · {Duplicados} duplicados · {SinCambios} sin cambios · {Omitidos} omitidos · {Errores} errores";
}

