using Nomifix;

internal static class PruebasPersistencia
{
    public static void Verificar(Action<bool, string> check, string root)
    {
        string carpeta = Path.Combine(root, "preferencias");
        string ruta = Path.Combine(carpeta, "settings.json");

        var inicial = ConfiguracionPersistente.Cargar(ruta);
        check(inicial is { MaxIntentos: 7, EsperaSegundos: 1.5, EliminarDuplicados: true, UsarMetadatosEpub: false },
            "Preferencias predeterminadas sin archivo");

        var pref = new Preferencias
        {
            CorregirCaracteres = false, NormalizarNombres = false, DetectarExtensionPorContenido = false,
            GenerarNombreUnico = false, UsarMetadatosEpub = true, EliminarDuplicados = false,
            ClasificarPorIdioma = false, ClasificarPorInicial = true, IncluirSubcarpetas = false,
            MaxIntentos = 3, EsperaSegundos = 2.5
        };
        check(ConfiguracionPersistente.Guardar(pref, ruta) && File.Exists(ruta), "Preferencias guardadas");
        var leida = ConfiguracionPersistente.Cargar(ruta);
        check(typeof(Preferencias).GetProperties().All(p => Equals(p.GetValue(pref), p.GetValue(leida))),
            "Preferencias recuperadas sin cambios");
        check(Directory.GetFiles(carpeta).Length == 1, "Guardado sin archivos temporales");

        File.WriteAllText(ruta, "{\"MaxIntentos\": 500, \"EsperaSegundos\": -1}");
        check(ConfiguracionPersistente.Cargar(ruta) is { MaxIntentos: 20, EsperaSegundos: 0.1 },
            "Valores fuera de rango acotados");

        File.WriteAllText(ruta, "esto no es JSON");
        check(ConfiguracionPersistente.Cargar(ruta) is { MaxIntentos: 7, EsperaSegundos: 1.5 },
            "Archivo corrupto usa predeterminados");

        check(!ConfiguracionPersistente.Guardar(pref, Path.Combine(ruta, "imposible.json")),
            "Error de escritura sin excepción");
    }
}
