using Nomifix;

internal static class Auditoria
{
    public static void Ejecutar()
    {
        string root = Path.Combine(Path.GetTempPath(), "RenombradorAudit-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        var off = new OpcionesRenombrado { EliminarDuplicados = false, CorregirCaracteres = false, NormalizarNombres = false,
            DetectarExtensionPorContenido = false, GenerarNombreUnico = false, UsarMetadatosEpub = false };
        void Caso(string nombre, string contenido, OpcionesRenombrado opciones)
        {
            var folder = Path.Combine(root, Guid.NewGuid().ToString());
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, nombre);
            File.WriteAllText(path, contenido);
            RenombradorCore.ProcesarUnArchivo(path, nombre, folder, opciones, _ => {}, (_, _) => {});
            Console.WriteLine($"{nombre} => {string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName))}");
        }
        try
        {
            Console.WriteLine("TODAS LAS OPERACIONES DESACTIVADAS:");
            Caso("sin extension", "texto", off);
            Caso("informe.txt.txt", "texto", off);
            Console.WriteLine("DETECCIÓN ACTIVADA:");
            Caso("datos.csv", "nombre,edad\nAna,30", new OpcionesRenombrado { EliminarDuplicados = false });
            Caso("datos.json", "{\"nombre\":\"Ana\"}", new OpcionesRenombrado { EliminarDuplicados = false });
            Console.WriteLine("CORRECCIÓN DE CARACTERES:");
            foreach (var name in new[] { "JosÃ©", "NiÃ±o", "1ª edición", "¡Hola!" })
                Console.WriteLine($"{name} => {RenombradorCore.CorregirCaracteres(name)}");
            Console.WriteLine("NORMALIZACIÓN:");
            foreach (var name in new[] { "Vila, Samuel", "Libro versión 2", "La versión 2 del programa", "___" })
                Console.WriteLine($"{name} => {RenombradorCore.NormalizarNombre(name)}");
            Console.WriteLine("NOMBRE ÚNICO Y REPETICIÓN:");
            var collisions = Path.Combine(root, "collisions");
            Directory.CreateDirectory(collisions);
            File.WriteAllText(Path.Combine(collisions, "Libro.txt"), "original");
            File.WriteAllText(Path.Combine(collisions, "Libro_.txt"), "otro");
            RenombradorCore.ProcesarCarpeta(collisions, new OpcionesRenombrado { EliminarDuplicados = false }, _ => {}, (_, _) => {});
            Console.WriteLine("Primera pasada: " + string.Join(", ", Directory.GetFiles(collisions).Select(Path.GetFileName)));
            RenombradorCore.ProcesarCarpeta(collisions, new OpcionesRenombrado { EliminarDuplicados = false }, _ => {}, (_, _) => {});
            Console.WriteLine("Segunda pasada: " + string.Join(", ", Directory.GetFiles(collisions).Select(Path.GetFileName)));
            Console.WriteLine("SUBCARPETAS:");
            var nested = Path.Combine(root, "nested");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "Con_guion.txt"), "texto");
            off.NormalizarNombres = true;
            off.IncluirSubcarpetas = false;
            RenombradorCore.ProcesarCarpeta(root, off, _ => {}, (_, _) => {});
            Console.WriteLine("Desactivada conserva archivo anidado: " + File.Exists(Path.Combine(nested, "Con_guion.txt")));
            off.IncluirSubcarpetas = true;
            RenombradorCore.ProcesarCarpeta(root, off, _ => {}, (_, _) => {});
            Console.WriteLine("Activada normaliza archivo anidado: " + File.Exists(Path.Combine(nested, "Con guion.txt")));
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}

