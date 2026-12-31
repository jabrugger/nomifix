using System.IO.Compression;
using System.Text;
using Nomifix;

internal static class Reglas
{
    public static void Verificar(Action<bool, string> check, string root)
    {
        OpcionesRenombrado Off() => new() { EliminarDuplicados = false, CorregirCaracteres = false, NormalizarNombres = false,
            DetectarExtensionPorContenido = false, UsarMetadatosEpub = false, GenerarNombreUnico = false };
        void Archivo(string original, string esperado, OpcionesRenombrado options, byte[]? bytes = null)
        {
            string dir = Path.Combine(root, Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            string source = Path.Combine(dir, original);
            byte[] content = bytes ?? Encoding.UTF8.GetBytes("Texto de ejemplo");
            File.WriteAllBytes(source, content);
            bool ok = RenombradorCore.ProcesarUnArchivo(source, original, dir, options, _ => {}, (_, _) => {});
            check(ok && Directory.GetFiles(dir).Select(Path.GetFileName).SequenceEqual(new[] { esperado }) &&
                File.ReadAllBytes(Path.Combine(dir, esperado)).SequenceEqual(content), original + " → " + esperado);
        }
        foreach (string name in new[] { "Sin extension", "informe.txt.txt", "Foto.JPG", "nombre.extensionlarga", "___", ".gitignore" })
            Archivo(name, name, Off());
        foreach (string ext in new[] { "csv", "json", "xml", "html", "cs", "md" })
            Archivo("datos." + ext, "datos." + ext, new());
        Archivo("Libro.unknown", "Libro.txt", new());
        Archivo("Libro.enc", "Libro.pdf", new(), Encoding.ASCII.GetBytes("%PDF-1.7\n"));
        Archivo("Foto.jpeg", "Foto.jpeg", new(), [0xff, 0xd8, 0xff, 0x00]);
        Archivo("___", "___", new() { DetectarExtensionPorContenido = false });
        Archivo("opaco", "opaco", new(), [0x00, 0xfe, 0xfd, 0xfc]);
        Archivo("Libro_1.txt", "Libro_1.txt", new());
        Archivo("Libro versión 2.txt", "Libro.txt", new());
        Archivo("La versión 2 del programa.txt", "La versión 2 del programa.txt", new());
        foreach (var pair in new[] { ("JosÃ©", "José"), ("NiÃ±o", "Niño"), ("1ª edición", "1ª edición"),
            ("¡Hola!", "¡Hola!"), ("naïve", "naïve"), ("Señor ~ año", "Señor ~ año") })
            check(RenombradorCore.CorregirCaracteres(pair.Item1) == pair.Item2, "Caracteres: " + pair.Item1);

        string collision = Path.Combine(root, "conflicto");
        Directory.CreateDirectory(collision);
        File.WriteAllText(Path.Combine(collision, "Libro.pdf"), "destino");
        File.WriteAllText(Path.Combine(collision, "Libro_.enc"), "%PDF-1.7");
        var summary = RenombradorCore.ProcesarCarpeta(collision, new() { GenerarNombreUnico = false }, _ => {}, (_, _) => {});
        check(File.Exists(Path.Combine(collision, "Libro_.enc")) && !File.Exists(Path.Combine(collision, "Libro.enc")) &&
            summary.Omitidos == 1 && summary.Renombrados == 0 && summary.SinCambios == 1, "Colisión: original intacto y resumen correcto");
        summary = RenombradorCore.ProcesarCarpeta(Path.Combine(root, "inexistente"), new(), _ => {}, (_, _) => {});
        check(summary.Errores == 1, "Carpeta inexistente reportada como error");

        string office = Path.Combine(root, "documento.enc");
        using (var zip = ZipFile.Open(office, ZipArchiveMode.Create))
        {
            using (var writer = new StreamWriter(zip.CreateEntry("[Content_Types].xml").Open()))
                writer.Write("<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'><Override PartName='/word/document.xml' ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml'/></Types>");
            using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open())) writer.Write("<document/>");
        }
        check(RenombradorCore.ObtenerExtensionPorContenido(office, "documento.enc") == "docx", "DOCX detectado dentro del ZIP");
        var onlyNormal = Off(); onlyNormal.NormalizarNombres = true;
        Archivo("Sin_extension", "Sin extension", onlyNormal);
        var onlyChars = Off(); onlyChars.CorregirCaracteres = true;
        Archivo("JosÃ©_libro.TXT", "José_libro.TXT", onlyChars);
        var onlyExt = Off(); onlyExt.DetectarExtensionPorContenido = true;
        Archivo("Mi_libro.enc", "Mi_libro.pdf", onlyExt, Encoding.ASCII.GetBytes("%PDF-1.7"));
        Archivo("A. B. Simpson y su pasión misionera", "A. B. Simpson y su pasión misionera.pdf", new(), Encoding.ASCII.GetBytes("%PDF-1.7"));
        Archivo("Libro.pdf · versión 1", "Libro.pdf", new(), Encoding.ASCII.GetBytes("%PDF-1.7"));
        Archivo("✨(JM) El_Jardin_Azul_PDFDrive.epub", "El Jardin Azul.epub", new() { DetectarExtensionPorContenido = false });
    }
}

