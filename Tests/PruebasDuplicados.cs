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
        // Los archivos vacíos no son copias de nada: __init__.py y py.typed cumplen funciones distintas.
        string Caso(params (string Nombre, string Texto)[] archivos)
        {
            string carpeta = Path.Combine(root, "retiro-" + Guid.NewGuid());
            Directory.CreateDirectory(carpeta);
            foreach (var (nombre, texto) in archivos) File.WriteAllText(Path.Combine(carpeta, nombre), texto);
            return carpeta;
        }
        void Retiro(string nombre, string[] esperados, params (string Nombre, string Texto)[] archivos)
        {
            var reciclados = new List<string>();
            var resumen = new ResultadoProceso();
            Duplicados.Retirar(Directory.GetFiles(Caso(archivos)), resumen, (_, _) => {}, reciclados.Add);
            string[] quedan = reciclados.Select(p => Path.GetFileName(p)).Order(StringComparer.Ordinal).ToArray();
            check(quedan.SequenceEqual(esperados.Order(StringComparer.Ordinal)) && resumen.Duplicados == esperados.Length && resumen.Errores == 0,
                $"{nombre} (retirados: {string.Join(", ", quedan)})");
        }
        Retiro("Vacíos distintos se conservan", [], ("__init__.py", ""), ("py.typed", ""), (".gitkeep", ""));
        Retiro("Vacíos con igual nombre base se conservan", [], ("Cero.txt", ""), ("Cero (1).txt", ""));
        const string codigo = "from .base import *";
        Retiro("Código idéntico con nombres propios se conserva", [],
            ("__init__.py", codigo), ("mi_modulo.py", codigo), ("modulo.py", codigo), ("test_1.py", codigo), ("_Layout.cshtml", codigo));
        Retiro("Nombres conocidos sin extensión se conservan", [], ("LICENSE", "MIT"), ("COPYING", "MIT"));
        Retiro("Un archivo de datos no desplaza al código", ["datos.txt"], ("__init__.py", codigo), ("datos.txt", codigo));
        Retiro("Copias marcadas de código sí se retiran", ["app (1).js", "app - copia.js", "app - Copy (2).js"],
            ("app.js", codigo), ("app (1).js", codigo), ("app - copia.js", codigo), ("app - Copy (2).js", codigo));

        var off = new OpcionesRenombrado { EliminarDuplicados = false, DetectarExtensionPorContenido = false,
            NormalizarNombres = false, CorregirCaracteres = false };
        var total = RenombradorCore.ProcesarCarpeta(dir, off, _ => {}, (_, _) => {});
        check(total.Duplicados == 0 && Directory.GetFiles(dir).Length == 3, "Duplicados desactivados no retira archivos");
        check(new OpcionesRenombrado().EliminarDuplicados, "Duplicados activados por defecto");
    }
}
