using Nomifix;

internal static class PruebasDuplicados
{
    internal static void Verificar(Action<bool, string> check, string root)
    {
        string dir = Path.Combine(root, "duplicados");
        Directory.CreateDirectory(dir);
        string sub = Path.Combine(dir, "sub"); Directory.CreateDirectory(sub);
        var content = Enumerable.Range(0, 150000).Select(n => (byte)(n % 251)).ToArray();
        string limpio = Path.Combine(dir, "Libro.pdf");
        string copia = Path.Combine(dir, "Libro (1).bin");
        string otro = Path.Combine(dir, "Otro.pdf");
        string anidado = Path.Combine(sub, "Libro.pdf");
        File.WriteAllBytes(limpio, content); File.WriteAllBytes(copia, content);
        File.WriteAllBytes(anidado, content);
        var diferente = (byte[])content.Clone(); diferente[^1] ^= 1;
        File.WriteAllBytes(otro, diferente);
        var results = new ResultadoProceso(); var candidatos = new List<string>();
        Duplicados.Retirar([copia, limpio, otro, anidado], results, (_, _) => {}, p => candidatos.Add(p));
        check(results.Duplicados == 1 && candidatos.SequenceEqual(new[] { copia }), "Duplicados: prefiere nombre limpio y verifica todos los bloques");
        check(!candidatos.Contains(anidado), "Duplicados: no cruza carpetas ni subcarpetas");
        var fallido = new ResultadoProceso();
        var retirados = Duplicados.Retirar([copia, limpio], fallido, (_, _) => {}, _ => throw new IOException("Papelera no disponible"));
        check(fallido.Duplicados == 0 && fallido.Errores == 1 && retirados.Count == 0 && File.Exists(copia), "Error al reciclar conserva archivos");
        File.WriteAllBytes(Path.Combine(dir, "Cero.txt"), []);
        File.WriteAllBytes(Path.Combine(dir, "Cero (1).txt"), []);
        var vacios = new ResultadoProceso();
        Duplicados.Retirar(Directory.GetFiles(dir, "Cero*"), vacios, (_, _) => {}, _ => {});
        check(vacios.Duplicados == 1, "Archivos vacíos idénticos");
        var off = new OpcionesRenombrado { EliminarDuplicados = false, DetectarExtensionPorContenido = false,
            NormalizarNombres = false, CorregirCaracteres = false };
        var total = RenombradorCore.ProcesarCarpeta(dir, off, _ => {}, (_, _) => {});
        check(total.Duplicados == 0 && Directory.GetFiles(dir).Length == 5, "Duplicados desactivados no retira archivos");
        check(new OpcionesRenombrado().EliminarDuplicados, "Duplicados activados por defecto");
    }
}
