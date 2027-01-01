using System.IO.Compression;
using System.Text;
using Nomifix;

// Todo lo que se renombra aquí son archivos ficticios bajo la carpeta temporal «root».
// Nunca procesar una carpeta real: un fallo de la protección la modificaría.
internal static class PruebasProtecciones
{
    public static void Verificar(Action<bool, string> check, string root)
    {
        string Nueva()
        {
            string dir = Path.Combine(root, Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            return dir;
        }
        void Escribir(string path, byte[]? bytes = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes ?? Encoding.UTF8.GetBytes("Texto de ejemplo " + Path.GetFileName(path)));
        }
        ResultadoProceso Procesar(string dir) => RenombradorCore.ProcesarCarpeta(dir, new() { EliminarDuplicados = false }, _ => {}, (_, _) => {});
        void Archivo(string original, string esperado, byte[]? bytes = null)
        {
            string dir = Nueva();
            Escribir(Path.Combine(dir, original), bytes);
            Procesar(dir);
            string[] quedan = Directory.GetFiles(dir).Select(p => Path.GetFileName(p)).ToArray();
            check(quedan.SequenceEqual(new[] { esperado }), $"{original} → {esperado} (quedó: {string.Join(", ", quedan)})");
        }

        // 1. Carpetas de control de versiones y de dependencias.
        string proyecto = Nueva();
        string[] intactos = [".git/HEAD", ".git/refs/mi_rama", ".svn/entries", ".hg/dirstate", "node_modules/pkg/mi_archivo",
            "__pycache__/mi_mod", ".venv/mi_archivo", "vendor/mi_archivo", "sub/Node_Modules/mi_archivo"];
        foreach (string rel in intactos) Escribir(Path.Combine(proyecto, rel));
        Escribir(Path.Combine(proyecto, "git", "Mi_apunte"));
        var resumen = Procesar(proyecto);
        foreach (string rel in intactos) check(File.Exists(Path.Combine(proyecto, rel)), "Carpeta protegida intacta: " + rel);
        check(File.Exists(Path.Combine(proyecto, "git", "Mi apunte.txt")) && resumen.Renombrados == 1, "Carpeta común con nombre parecido sí se procesa");
        foreach (string rel in new[] { ".git", ".git/refs", "node_modules/pkg" })
        {
            var r = Procesar(Path.Combine(proyecto, rel));
            check(r.Renombrados == 0 && r.Omitidos == 1, "Carpeta protegida elegida directamente: " + rel);
        }

        // Carpetas del sistema: se comprueba solo la ruta, sin recorrerlas.
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        check(RenombradorCore.EsCarpetaProtegida(Path.Combine(windows, "System32")) &&
            RenombradorCore.EsCarpetaProtegida(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)), "Carpetas del sistema protegidas");
        check(!RenombradorCore.EsCarpetaProtegida(windows + " viejo") && !RenombradorCore.EsCarpetaProtegida(root), "Carpetas comunes no protegidas");

        // 2. Guiones bajos que son parte del nombre.
        foreach (string name in new[] { "__init__.py", "__main__.py", "mi_modulo.py", "_Layout.cshtml", "mi_script.sh" })
            Archivo(name, name);
        Archivo("__mocks__", "__mocks__", [0x00, 0xfe]);
        Archivo("mi_paquete-1.0-py3-none-any.whl", "mi_paquete-1.0-py3-none-any.whl", Zip());
        Archivo("Mi_libro.txt", "Mi libro.txt");
        Archivo("__Mi_libro.txt", "Mi libro.txt");

        // 3. Archivos de texto conocidos sin extensión.
        foreach (string name in new[] { "Makefile", "HEAD", "FETCH_HEAD", "COMMIT_EDITMSG", "Dockerfile", "LICENSE", "README" })
            Archivo(name, name);
        Archivo("Mis apuntes", "Mis apuntes.txt");
        Archivo("README", "README.pdf", Encoding.ASCII.GetBytes("%PDF-1.7"));

        // 4. «BM» solo es BMP si la cabecera es coherente.
        byte[] csv = Encoding.UTF8.GetBytes("BMI,peso,altura\n22,70,1.78\n");
        Archivo("datos.csv", "datos.csv", csv);
        Archivo("datos.enc", "datos.txt", csv);
        Archivo("corto.csv", "corto.csv", Encoding.ASCII.GetBytes("BM"));
        byte[] bmp = new byte[58];
        bmp[0] = (byte)'B'; bmp[1] = (byte)'M'; bmp[2] = 58; bmp[10] = 54; bmp[14] = 40;
        Archivo("imagen.enc", "imagen.bmp", bmp);

        // 5. Formatos basados en ZIP.
        foreach (string name in new[] { "paquete.whl", "mapa.kmz", "dibujo.odg", "MAPA.KMZ" })
            Archivo(name, name, Zip());
        Archivo("datos.enc", "datos.zip", Zip());
        Archivo("foto.jpg", "foto.zip", Zip());
    }

    private static byte[] Zip()
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(zip.CreateEntry("contenido").Open()))
            writer.Write("ejemplo");
        return memory.ToArray();
    }
}
