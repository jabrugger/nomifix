using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Nomifix;

internal static class MetadatosEpub
{
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Opf = "http://www.idpf.org/2007/opf";
    private static readonly XNamespace Container = "urn:oasis:names:tc:opendocument:xmlns:container";

    private static XDocument LeerXml(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 4 * 1024 * 1024
        });
        return XDocument.Load(reader);
    }

    private static XDocument? LeerPaquete(ZipArchive archive)
    {
        var entry = archive.GetEntry("META-INF/container.xml");
        if (entry is null) return null;
        var container = LeerXml(entry);
        foreach (var root in container.Descendants(Container + "rootfile"))
        {
            var path = (string?)root.Attribute("full-path");
            var package = path is null ? null : archive.GetEntry(path);
            if (package is null) continue;
            var doc = LeerXml(package);
            if (doc.Root?.Name == Opf + "package") return doc;
        }
        return null;
    }

    public static string DetectarFormatoZip(Stream stream, string hintName)
    {
        stream.Position = 0;
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var mimetype = archive.GetEntry("mimetype");
        if (mimetype is not null && mimetype.Length <= 256)
        {
            using var reader = new StreamReader(mimetype.Open());
            string mime = reader.ReadToEnd().Trim();
            if (mime == "application/epub+zip") return "epub";
            if (mime == "application/vnd.oasis.opendocument.text") return "odt";
            if (mime == "application/vnd.oasis.opendocument.spreadsheet") return "ods";
            if (mime == "application/vnd.oasis.opendocument.presentation") return "odp";
        }
        if (LeerPaquete(archive) is not null) return "epub";
        if (archive.GetEntry("[Content_Types].xml") is { } types)
        {
            foreach (var entry in LeerXml(types).Root?.Elements() ?? [])
            {
                string? type = (string?)entry.Attribute("ContentType");
                string? formato = type switch
                {
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml" => "docx",
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml" => "xlsx",
                    "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml" => "pptx",
                    "application/vnd.ms-word.document.macroEnabled.main+xml" => "docm",
                    "application/vnd.ms-excel.sheet.macroEnabled.main+xml" => "xlsm",
                    "application/vnd.ms-powerpoint.presentation.macroEnabled.main+xml" => "pptm",
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.template.main+xml" => "dotx",
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.template.main+xml" => "xltx",
                    "application/vnd.openxmlformats-officedocument.presentationml.slideshow.main+xml" => "ppsx",
                    _ => null
                };
                var part = ((string?)entry.Attribute("PartName"))?.TrimStart('/');
                if (formato is not null && part is not null && archive.GetEntry(part) is not null) return formato;
            }
            // Otros paquetes Office válidos quedan intactos hasta reconocer su subtipo.
            return Path.GetExtension(hintName).TrimStart('.') is { Length: > 0 } ext ? ext : "zip";
        }
        // ZIP describe el contenedor, no invalida formatos especializados ya nombrados.
        string hint = Path.GetExtension(hintName).TrimStart('.').ToLowerInvariant();
        return hint is "cbz" or "jar" or "apk" or "xpi" or "whl" or "kmz" or "odg" ? hint : "zip";
    }

    public static string? ObtenerNombre(string ruta, Action<string, string> log, string? nombreActual = null)
    {
        try
        {
            using var stream = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            var metadata = LeerPaquete(archive)?.Root?.Element(Opf + "metadata");
            if (metadata is null) return null;
            var titles = metadata.Elements(Dc + "title").ToList();
            // EPUB 3 permite distinguir el título principal de subtítulos y colecciones.
            var mainId = metadata.Elements(Opf + "meta").FirstOrDefault(m =>
                (string?)m.Attribute("property") == "title-type" && m.Value.Trim() == "main")
                ?.Attribute("refines")?.Value;
            var title = titles.FirstOrDefault(t => mainId is not null &&
                "#" + (string?)t.Attribute("id") == mainId) ?? titles.FirstOrDefault();
            var titulo = Limpiar(title?.Value);
            if (string.IsNullOrWhiteSpace(titulo)) return null;
            if (nombreActual is not null && !TituloCompatible(nombreActual, titulo))
            {
                log("WARNING", $"Revisar título: '{nombreActual}' contiene metadatos distintos ('{titulo}'). Se conserva el nombre actual.");
                return null;
            }

            var authors = new List<string>();
            foreach (var creator in metadata.Elements(Dc + "creator"))
            {
                var roles = new List<string>();
                if (creator.Attribute(Opf + "role") is { } role) roles.Add(role.Value.Trim());
                if (creator.Attribute("id") is { } id)
                    roles.AddRange(metadata.Elements(Opf + "meta").Where(m =>
                        (string?)m.Attribute("property") == "role" &&
                        (string?)m.Attribute("refines") == "#" + id.Value).Select(m => m.Value.Trim()));
                if (roles.Count > 0 && !roles.Contains("aut", StringComparer.OrdinalIgnoreCase)) continue;
                var author = Limpiar(creator.Value);
                if (!string.IsNullOrWhiteSpace(author)) authors.Add(author);
            }
            string nombre = authors.Count == 0 ? titulo :
                titulo + " - " + string.Join("; ", authors.Distinct(StringComparer.OrdinalIgnoreCase));
            // Reservar espacio para la extensión y posibles sufijos de colisión.
            if (nombre.Length > 220)
            {
                int limite = char.IsHighSurrogate(nombre[219]) ? 219 : 220;
                nombre = nombre[..limite].TrimEnd(' ', '.');
            }
            if (Regex.IsMatch(nombre, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])($|\.)", RegexOptions.IgnoreCase))
                nombre = "_" + nombre;
            return nombre;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or XmlException or UnauthorizedAccessException or ArgumentException)
        {
            log("WARNING", $"No se pudieron leer los metadatos EPUB de '{ruta}': {ex.Message}");
            return null;
        }
    }

    private static string Limpiar(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var invalidos = Path.GetInvalidFileNameChars();
        string limpio = new(value.Select(c => invalidos.Contains(c) ? ' ' : c).ToArray());
        return Regex.Replace(limpio, @"\s+", " ").Trim(' ', '.');
    }

    private static bool TituloCompatible(string actual, string titulo)
    {
        string Clave(string text)
        {
            text = RenombradorCore.CorregirCaracteres(RenombradorCore.LimpiarMarcas(text));
            text = Regex.Replace(text.Normalize(System.Text.NormalizationForm.FormD), @"\p{Mn}", "");
            return Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim();
        }
        string nombre = Path.GetFileNameWithoutExtension(actual);
        // Para un nombre ya estructurado, comparar únicamente su título.
        int separator = nombre.IndexOf(" - ", StringComparison.Ordinal);
        if (separator > 0) nombre = nombre[..separator];
        string a = Clave(nombre), b = Clave(titulo);
        return a == b || (a.Length >= 12 && b.StartsWith(a, StringComparison.Ordinal));
    }
}
