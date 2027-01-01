using System.Runtime.InteropServices;

namespace Nomifix;

internal static class Duplicados
{
    // La acción inyectable permite probar sin tocar la Papelera real.
    internal static HashSet<string> Retirar(IEnumerable<string> rutas, ResultadoProceso resultado,
        Action<string, string> log, Action<string>? reciclar = null)
    {
        reciclar ??= EnviarAPapelera;
        var retirados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var carpeta in rutas.GroupBy(Path.GetDirectoryName, StringComparer.OrdinalIgnoreCase))
        {
            var grupos = new Dictionary<long, List<string>>();
            // Los protegidos van primero: así sirven de referencia para retirar las demás copias.
            foreach (string ruta in carpeta.OrderBy(p => Retirable(p) ? 1 : 0).ThenBy(PenalizacionNombre).ThenBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var info = new FileInfo(ruta);
                    // Un archivo vacío no es copia de otro: su nombre es lo único que lo distingue.
                    if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || info.Length == 0) continue;
                    if (!grupos.TryGetValue(info.Length, out var grupo)) grupos[info.Length] = grupo = [];
                    grupo.Add(ruta);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { log("WARNING", $"No se pudo revisar duplicados en '{ruta}': {ex.Message}"); }
            }
            foreach (var grupo in grupos.Values.Where(g => g.Count > 1))
            {
                var conservados = new List<string>();
                foreach (string ruta in grupo)
                {
                    bool retirado = false;
                    foreach (string conservar in Retirable(ruta) ? conservados : [])
                    {
                        try
                        {
                            // Compartir lectura y borrado impide escrituras durante comparación/reciclado.
                            using var original = new FileStream(conservar, FileMode.Open, FileAccess.Read, FileShare.Read);
                            using var copia = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                            if (!Iguales(original, copia)) continue;
                            reciclar(ruta);
                            retirados.Add(ruta);
                            resultado.Duplicados++;
                            log("INFO", $"Duplicado a la Papelera: '{ruta}'. Se conserva '{conservar}'.");
                            retirado = true;
                            break;
                        }
                        catch (Exception ex)
                        {
                            resultado.Errores++;
                            log("ERROR", $"No se retiró '{ruta}': {ex.Message}");
                            break;
                        }
                    }
                    if (!retirado) conservados.Add(ruta);
                }
            }
        }
        return retirados;
    }

    private static bool Iguales(Stream a, Stream b)
    {
        if (a.Length != b.Length) return false;
        byte[] x = new byte[65536], y = new byte[65536];
        while (true)
        {
            int nx = a.ReadAtLeast(x, x.Length, throwOnEndOfStream: false);
            int ny = b.ReadAtLeast(y, y.Length, throwOnEndOfStream: false);
            if (nx != ny || !x.AsSpan(0, nx).SequenceEqual(y.AsSpan(0, ny))) return false;
            if (nx == 0) return true;
        }
    }

    // «nombre (1)», «nombre - copia» o «nombre - Copy (2)»: marcas que agregan Windows y los navegadores.
    private static bool Retirable(string ruta) =>
        !RenombradorCore.ConservarNombre(Path.GetFileName(ruta)) ||
        System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(ruta),
            @"( \(\d+\)| - (copia|copy)( \(\d+\))?)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    internal static int PenalizacionNombre(string ruta)
    {
        string nombre = Path.GetFileName(ruta);
        string ext = Path.GetExtension(nombre).ToLowerInvariant();
        int score = ext is "" or ".bin" or ".enc" or ".unknown" or ".tmpfix" ? 20 : 0;
        if (RenombradorCore.LimpiarMarcas(nombre) != nombre) score += 10;
        if (System.Text.RegularExpressions.Regex.IsMatch(nombre, @"\(\d+\)|_\d+(?=\.|$)")) score += 5;
        score += nombre.Count(c => c == '_');
        return score;
    }

    private static void EnviarAPapelera(string ruta)
    {
        // Las unidades de red no suelen disponer de una Papelera recuperable.
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(ruta))!).DriveType != DriveType.Fixed)
            throw new IOException("El reciclado automático requiere una unidad local fija.");
        Exception? error = null;
        var hilo = new Thread(() =>
        {
            IFileOperation? op = null;
            IShellItem? item = null;
            try
            {
                op = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"))!)!;
                var iid = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
                Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(ruta, IntPtr.Zero, ref iid, out item));
                // RECYCLEONDELETE exige reciclar; EARLYFAILURE evita continuar tras un error.
                // https://learn.microsoft.com/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperation-setoperationflags
                op.SetOperationFlags(0x00080000 | 0x00100000 | 0x20000000 | 0x00000400 | 0x00000010 | 0x00000004);
                op.DeleteItem(item, IntPtr.Zero);
                op.PerformOperations();
                op.GetAnyOperationsAborted(out bool aborted);
                if (aborted || File.Exists(ruta)) throw new IOException("Windows no pudo enviar el duplicado a la Papelera.");
            }
            catch (Exception ex) { error = ex; }
            finally
            {
                if (item is not null) Marshal.ReleaseComObject(item);
                if (op is not null) Marshal.ReleaseComObject(op);
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        hilo.Join();
        if (error is not null) throw new IOException("No se pudo reciclar el archivo.", error);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem { }

    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOperation
    {
        void Advise(IntPtr sink, out uint cookie);
        void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetProgressDialog(IntPtr dialog);
        void SetProperties(IntPtr properties);
        void SetOwnerWindow(uint hwnd);
        void ApplyPropertiesToItem(IntPtr item);
        void ApplyPropertiesToItems(IntPtr items);
        void RenameItem(IntPtr item, [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr sink);
        void RenameItems(IntPtr items, [MarshalAs(UnmanagedType.LPWStr)] string name);
        void MoveItem(IntPtr item, IntPtr folder, [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr sink);
        void MoveItems(IntPtr items, IntPtr folder);
        void CopyItem(IntPtr item, IntPtr folder, [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr sink);
        void CopyItems(IntPtr items, IntPtr folder);
        void DeleteItem(IShellItem item, IntPtr sink);
        void DeleteItems(IntPtr items);
        void NewItem(IntPtr folder, uint attributes, [MarshalAs(UnmanagedType.LPWStr)] string name,
            [MarshalAs(UnmanagedType.LPWStr)] string template, IntPtr sink);
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }
}
