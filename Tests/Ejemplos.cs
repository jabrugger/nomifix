using System.Text.Json;
using Nomifix;

internal static class Ejemplos
{
    internal static void Revisar(string carpeta, string salida)
    {
        var paths = Directory.GetFiles(carpeta, "*", SearchOption.AllDirectories);
        var opciones = new OpcionesRenombrado { UsarMetadatosEpub = true };
        var propuestas = paths.Select(path =>
        {
            var notas = new List<string>();
            var propuesto = RenombradorCore.ProponerNombre(path, Path.GetFileName(path), opciones, (_, msg) => notas.Add(msg));
            return new {
                Ruta = path,
                Nombre = Path.GetFileName(path),
                Formato = RenombradorCore.ObtenerExtensionPorContenido(path, Path.GetFileName(path)),
                Propuesto = propuesto,
                Observaciones = notas
            };
        }).ToList();
        var duplicates = new List<string>();
        var detalle = new List<string>();
        Duplicados.Retirar(paths, new ResultadoProceso(), (_, msg) => detalle.Add(msg), path => duplicates.Add(path));
        Directory.CreateDirectory(salida);
        File.WriteAllText(Path.Combine(salida, "propuestas.json"), JsonSerializer.Serialize(propuestas, new JsonSerializerOptions { WriteIndented = true }));
        File.WriteAllText(Path.Combine(salida, "duplicados.json"), JsonSerializer.Serialize(new { Candidatos = duplicates, Detalle = detalle }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Archivos: {paths.Length}. Cambios propuestos: {propuestas.Count(p => p.Nombre != p.Propuesto)}. Duplicados idénticos: {duplicates.Count}.");
        Console.WriteLine("Formatos: " + string.Join(", ", propuestas.GroupBy(p => p.Formato ?? "no identificado").OrderByDescending(g => g.Count()).Select(g => $"{g.Key}: {g.Count()}")));
        foreach (var p in propuestas.Where(p => p.Nombre.Contains("ilustraciones", StringComparison.OrdinalIgnoreCase) || p.Nombre.Contains("Swindoll", StringComparison.OrdinalIgnoreCase)))
            Console.WriteLine($"{p.Nombre} => {p.Propuesto}");
    }
}
