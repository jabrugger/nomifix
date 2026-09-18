using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Lingua;
using UglyToad.PdfPig;

namespace Nomifix;

public static class Clasificador
{
    private static readonly Lazy<LanguageDetector> Detector = new(() => LanguageDetectorBuilder
        .FromLanguages(Language.Spanish, Language.English, Language.Portuguese, Language.French,
            Language.Italian, Language.German, Language.Latin, Language.Greek, Language.Hebrew)
        .WithMinimumRelativeDistance(0.15).Build());

    public static string Categoria(string nombre) => Path.GetExtension(nombre).ToLowerInvariant() switch
    {
        ".pdf" => "PDF", ".epub" => "EPUB",
        ".mobi" or ".azw" or ".azw3" or ".azw4" or ".djvu" or ".fb2" or ".cbz" or ".cbr" => "Otros libros",
        ".mp3" or ".m4a" or ".m4b" or ".opus" or ".ogg" or ".wav" or ".flac" or ".aac" => "Audio",
        ".ppt" or ".pptx" or ".pps" or ".ppsx" or ".pptm" or ".pub" or ".doc" or ".docx" or ".docm" or ".rtf" or ".txt" or ".odt" or ".xlsx" or ".xls" or ".xlsm" or ".ods" => "Documentos",
        ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "Comprimidos",
        ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".tif" or ".tiff" or ".bmp" => "Imagenes",
        ".wmv" or ".mpg" or ".mpeg" or ".mp4" or ".flv" or ".avi" or ".rmvb" or ".mkv" or ".mov" => "Videos",
        ".apk" or ".exe" or ".msi" => "Software",
        ".mybible" or ".twm" => "Modulos_Software",
        _ => "Otros"
    };

    public static string IdiomaTexto(string text)
    {
        text = Regex.Replace(text, @"\s+", " ");
        if (text.Count(char.IsLetter) < 200) return "Sin determinar";
        return Detector.Value.DetectLanguageOf(text[..Math.Min(text.Length, 5000)]) switch
        {
            Language.Spanish => "Español", Language.English => "Inglés", Language.Portuguese => "Portugués",
            Language.Unknown => "Sin determinar", _ => "Otros idiomas"
        };
    }

    public static string DetectarIdioma(string ruta, string nombre, Action<string, string> log)
    {
        try
        {
            var muestras = new List<string>();
            string ext = Path.GetExtension(nombre).ToLowerInvariant();
            if (ext == ".pdf")
            {
                using var pdf = PdfDocument.Open(ruta);
                var paginas = new[] { 1, 2, 3, 5, Math.Max(1, pdf.NumberOfPages / 2) }
                    .Where(n => n <= pdf.NumberOfPages).Distinct();
                foreach (int n in paginas)
                {
                    string text = string.Join(" ", pdf.GetPage(n).GetWords().Select(w => w.Text));
                    if (text.Count(char.IsLetter) >= 200) muestras.Add(text);
                }
            }
            else if (ext == ".epub")
            {
                using var zip = ZipFile.OpenRead(ruta);
                var entries = zip.Entries.Where(e => e.Length <= 2 * 1024 * 1024 &&
                    Path.GetExtension(e.FullName).ToLowerInvariant() is ".xhtml" or ".html" or ".htm").ToList();
                foreach (var entry in entries.Take(8).Concat(entries.Skip(entries.Count / 2).Take(3)).Distinct())
                {
                    using var reader = new StreamReader(entry.Open());
                    string text = reader.ReadToEnd();
                    text = Regex.Replace(text, @"<(script|style)\b[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                    text = WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", " "));
                    if (text.Count(char.IsLetter) >= 200) muestras.Add(text);
                }
            }
            else return "Sin determinar";
            var votos = muestras.Select(IdiomaTexto).ToList();
            var ganador = votos.Where(v => v != "Sin determinar").GroupBy(v => v).OrderByDescending(g => g.Count()).FirstOrDefault();
            // Más de un idioma relevante o poco texto requieren revisión, no una asignación forzada.
            if (ganador is null || ganador.Count() < Math.Ceiling(votos.Count * 0.7)) return "Sin determinar";
            return ganador.Key;
        }
        catch (Exception ex)
        {
            log("WARNING", $"Idioma pendiente de revisión para '{nombre}': {ex.Message}");
            return "Sin determinar";
        }
    }

    public static string CarpetaDestino(string ruta, string nombre, OpcionesRenombrado opciones, Action<string, string> log)
    {
        string categoria = Categoria(nombre);
        string folder = Path.GetFullPath(opciones.CarpetaDestino);
        bool libro = categoria is "PDF" or "EPUB" or "Otros libros";
        if (opciones.ClasificarPorIdioma && libro)
            folder = Path.Combine(folder, DetectarIdioma(ruta, nombre, log));
        folder = Path.Combine(folder, categoria);
        if (opciones.ClasificarPorInicial && libro)
        {
            string baseName = Path.GetFileNameWithoutExtension(nombre).Normalize(NormalizationForm.FormD);
            char first = baseName.Length == 0 ? '#' : char.ToUpperInvariant(baseName[0]);
            folder = Path.Combine(folder, first is >= 'A' and <= 'Z' ? first.ToString() : first == 'Ñ' ? "Ñ" : "#");
        }
        return folder;
    }
}
