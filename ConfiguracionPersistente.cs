using System.Text.Json;

namespace Nomifix;

/// <summary>
/// Opciones que se recuerdan entre sesiones. "Clasificar al terminar" y la carpeta de
/// destino no se guardan: mover archivos se activa a propósito en cada sesión.
/// </summary>
public class Preferencias
{
    public bool CorregirCaracteres { get; set; } = true;
    public bool NormalizarNombres { get; set; } = true;
    public bool DetectarExtensionPorContenido { get; set; } = true;
    public bool GenerarNombreUnico { get; set; } = true;
    public bool UsarMetadatosEpub { get; set; }
    public bool EliminarDuplicados { get; set; } = true;
    public bool ClasificarPorIdioma { get; set; } = true;
    public bool ClasificarPorInicial { get; set; }
    public bool IncluirSubcarpetas { get; set; } = true;
    public int MaxIntentos { get; set; } = 7;
    public double EsperaSegundos { get; set; } = 1.5;
}

/// <summary>
/// Lee y guarda las preferencias en %LOCALAPPDATA%\NomiFix\settings.json.
/// Ningún fallo de lectura o escritura interrumpe la aplicación.
/// </summary>
public static class ConfiguracionPersistente
{
    public const int MinIntentos = 1, MaxIntentosPermitidos = 20;
    public const double MinEspera = 0.1, MaxEspera = 30;

    public static string RutaPredeterminada => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NomiFix", "settings.json");

    /// <summary>Devuelve los valores predeterminados si el archivo falta o no se puede leer.</summary>
    public static Preferencias Cargar(string? ruta = null)
    {
        try
        {
            var pref = JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(ruta ?? RutaPredeterminada)) ?? new();
            pref.MaxIntentos = Math.Clamp(pref.MaxIntentos, MinIntentos, MaxIntentosPermitidos);
            pref.EsperaSegundos = Math.Clamp(pref.EsperaSegundos, MinEspera, MaxEspera);
            return pref;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    /// <summary>Escribe en un temporal y reemplaza, para no dejar un archivo a medias.</summary>
    public static bool Guardar(Preferencias pref, string? ruta = null)
    {
        ruta ??= RutaPredeterminada;
        string temporal = ruta + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            File.WriteAllText(temporal, JsonSerializer.Serialize(pref, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporal, ruta, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
