using System.IO.Compression;
using Nomifix;

if (args.Length == 1 && args[0] == "--papelera")
{
    string prueba = Path.Combine(Path.GetTempPath(), "RenombradorRecycle-" + Guid.NewGuid());
    Directory.CreateDirectory(prueba);
    try
    {
        string conservar = Path.Combine(prueba, "Prueba.txt"), duplicado = Path.Combine(prueba, "Prueba (1).txt");
        File.WriteAllText(conservar, "Prueba sintética de reciclado Renombrador");
        File.Copy(conservar, duplicado);
        var r = new ResultadoProceso();
        Duplicados.Retirar([conservar, duplicado], r, (_, msg) => Console.WriteLine(msg));
        if (r.Duplicados != 1 || File.Exists(duplicado) || !File.Exists(conservar)) throw new Exception("Falló reciclado real");
        Console.WriteLine("OK: reciclado real de una copia sintética; original conservado.");
    }
    finally { Directory.Delete(prueba, true); }
    return;
}

if (args.Length == 2 && args[0] == "--idiomas")
{
    var muestras = Directory.GetFiles(args[1]).Where(p =>
        Path.GetFileName(p).StartsWith("Aliéntame") || Path.GetFileName(p).StartsWith("Mas de 1001") ||
        Path.GetFileName(p).StartsWith("A Cura de Cristo") || Path.GetFileName(p).StartsWith("12 Sermones") ||
        Path.GetFileName(p).StartsWith("What Faith Is") || Path.GetFileName(p).StartsWith("The Theology of Death"));
    foreach (string ruta in muestras)
    {
        string name = RenombradorCore.ProponerNombre(ruta, Path.GetFileName(ruta), new() { UsarMetadatosEpub = true }, (_, _) => {});
        Console.WriteLine($"{Path.GetFileName(ruta)} => {Clasificador.DetectarIdioma(ruta, name, (_, msg) => Console.WriteLine(msg))}/{Clasificador.Categoria(name)}");
    }
    return;
}

if (args.Length == 3 && args[0] == "--ejemplos")
{
    Ejemplos.Revisar(args[1], args[2]);
    return;
}

if (args.Contains("--auditoria"))
{
    Auditoria.Ejecutar();
    return;
}

string root = Path.Combine(Path.GetTempPath(), "RenombradorTests-" + Guid.NewGuid());
Directory.CreateDirectory(root);
int count = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception("FALLÓ: " + name);
    Console.WriteLine("OK: " + name);
    count++;
}
void Epub(string path, string metadata, bool mime = true)
{
    using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
    void Entry(string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.Optimal).Open());
        writer.Write(text);
    }
    Entry("padding", new string('x', 5000));
    if (mime) Entry("mimetype", "application/epub+zip");
    Entry("META-INF/container.xml", "<container xmlns='urn:oasis:names:tc:opendocument:xmlns:container'><rootfiles><rootfile full-path='OEBPS/book.opf'/></rootfiles></container>");
    Entry("OEBPS/book.opf", "<package xmlns='http://www.idpf.org/2007/opf'><metadata xmlns:dc='http://purl.org/dc/elements/1.1/' xmlns:opf='http://www.idpf.org/2007/opf'>" + metadata + "</metadata></package>");
}
try
{
    var path = Path.Combine(root, "Título completo.enc");
    Epub(path, "<dc:title id='sub'>Subtítulo</dc:title><dc:title id='main'>Título completo: del libro</dc:title><meta property='title-type' refines='#main'>main</meta><dc:creator id='t'>Traductor</dc:creator><meta property='role' refines='#t'>trl</meta><dc:creator opf:role='aut'>Autor Uno</dc:creator><dc:creator>Autora Dos</dc:creator>");
    Check(RenombradorCore.ObtenerExtensionPorContenido(path, "Título completo.enc") == "epub", "EPUB comprimido con extensión ENC");
    const string expected = "Título completo del libro - Autor Uno; Autora Dos";
    Check(MetadatosEpub.ObtenerNombre(path, (_, _) => {}) == expected, "Título principal, autores y caracteres Windows");
    var options = new OpcionesRenombrado { UsarMetadatosEpub = true };
    Check(RenombradorCore.ProcesarUnArchivo(path, Path.GetFileName(path), root, options, _ => {}, (_, _) => {}), "Renombrado integrado");
    string result = Path.Combine(root, expected + ".epub");
    Check(File.Exists(result) && !File.Exists(path), "Destino título - autor");
    byte[] before = File.ReadAllBytes(result);
    Check(RenombradorCore.ProcesarUnArchivo(result, Path.GetFileName(result), root, options, _ => {}, (_, _) => {}) && File.ReadAllBytes(result).SequenceEqual(before), "Segunda ejecución estable y contenido intacto");
    Epub(path, "<dc:title>Título completo: del libro</dc:title><dc:creator>Autor Uno</dc:creator><dc:creator>Autora Dos</dc:creator>");
    Check(RenombradorCore.ProcesarUnArchivo(path, Path.GetFileName(path), root, options, _ => {}, (_, _) => {}) && File.Exists(Path.Combine(root, expected + "_1.epub")), "Colisión sin sobrescritura");
    string duplicate = Path.Combine(root, expected + "_1.epub");
    Check(RenombradorCore.ProcesarUnArchivo(duplicate, Path.GetFileName(duplicate), root, options, _ => {}, (_, _) => {}) && File.Exists(duplicate) && !File.Exists(Path.Combine(root, expected + "_2.epub")), "Sufijo de duplicado estable al repetir");
    var solo = Path.Combine(root, "solo.epub");
    Epub(solo, "<dc:title>Solo título</dc:title>", false);
    Check(RenombradorCore.ObtenerExtensionPorContenido(solo, "solo.enc") == "epub", "EPUB por contenedor sin mimetype");
    Check(MetadatosEpub.ObtenerNombre(solo, (_, _) => {}) == "Solo título", "Sin autor");
    Check(RenombradorCore.ProcesarUnArchivo(solo, "solo.epub", root, new OpcionesRenombrado(), _ => {}, (_, _) => {}) && File.Exists(solo), "Opción desactivada conserva nombre");
    var missing = Path.Combine(root, "Sin titulo.epub");
    Epub(missing, "<dc:creator>Autor</dc:creator>");
    Check(RenombradorCore.ProcesarUnArchivo(missing, Path.GetFileName(missing), root, options, _ => {}, (_, _) => {}) && File.Exists(missing), "Sin título conserva nombre");
    var broken = Path.Combine(root, "Roto.epub");
    File.WriteAllBytes(broken, [0x50, 0x4b, 0x03, 0x04, 0]);
    Check(MetadatosEpub.ObtenerNombre(broken, (_, _) => {}) is null, "EPUB corrupto sin excepción");
    Check(RenombradorCore.ProcesarUnArchivo(broken, Path.GetFileName(broken), root, options, _ => {}, (_, _) => {}) && File.Exists(broken), "EPUB corrupto conserva nombre");
    var reserved = Path.Combine(root, "reservado.epub");
    Epub(reserved, "<dc:title>CON</dc:title>");
    Check(MetadatosEpub.ObtenerNombre(reserved, (_, _) => {}) == "_CON", "Nombre reservado Windows");
    var contradictorio = Path.Combine(root, "Título español - Autor.epub");
    Epub(contradictorio, "<dc:title>A completely different English title</dc:title><dc:creator>Autor</dc:creator>");
    Check(RenombradorCore.ProponerNombre(contradictorio, Path.GetFileName(contradictorio), options, (_, _) => {}) == Path.GetFileName(contradictorio), "Título contradictorio conserva nombre actual");
    Check(RenombradorCore.NormalizarNombre("JM 002_Libro") == "002 Libro", "Quita JM y conserva prefijo numérico");
    Reglas.Verificar(Check, root);
    PruebasDuplicados.Verificar(Check, root);
    PruebasClasificador.Verificar(Check, root);
    PruebasPersistencia.Verificar(Check, root);
    Console.WriteLine($"{count} comprobaciones correctas.");
}
finally
{
    Directory.Delete(root, recursive: true);
}


