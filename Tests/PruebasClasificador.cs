using Nomifix;

internal static class PruebasClasificador
{
    internal static void Verificar(Action<bool, string> check, string root)
    {
        foreach (var (name, categoria) in new[] { ("tema.mp3", "Audio"), ("foto.jpg", "Imagenes"),
            ("video.mkv", "Videos"), ("archivo.rar", "Comprimidos"), ("app.apk", "Software"),
            ("biblia.mybible", "Modulos_Software"), ("notas.docx", "Documentos"), ("libro.pdf", "PDF"), ("libro.epub", "EPUB") })
            check(Clasificador.Categoria(name) == categoria, "Categoría: " + name);
        var options = new OpcionesRenombrado { ClasificarArchivos = true, ClasificarPorIdioma = true,
            ClasificarPorInicial = true, CarpetaDestino = Path.Combine(root, "salida") };
        check(Clasificador.CarpetaDestino("no-se-lee", "foto.jpg", options, (_, _) => {}) ==
            Path.Combine(options.CarpetaDestino, "Imagenes"), "No libros: sin idioma ni inicial");
        string es = "La historia de este libro nos permite conocer la vida de las personas y comprender sus enseñanzas. Los lectores encontrarán una explicación detallada de los acontecimientos, las preguntas y las respuestas que forman parte de nuestra experiencia. Cada capítulo presenta una reflexión sobre el trabajo, la familia y las relaciones entre los seres humanos.";
        string en = "The history of this book allows us to understand the lives of people and learn from their experiences. Readers will find a detailed explanation of the events, questions and answers that are part of our daily lives. Every chapter presents a reflection on work, family and the relationships between human beings who are looking for meaning in their lives.";
        string pt = "A história deste livro nos permite conhecer a vida das pessoas e compreender seus ensinamentos. Os leitores encontrarão uma explicação detalhada dos acontecimentos, das perguntas e das respostas que fazem parte da nossa experiência. Cada capítulo apresenta uma reflexão sobre o trabalho, a família e as relações entre os seres humanos que procuram um sentido para suas vidas.";
        check(Clasificador.IdiomaTexto(es) == "Español", "Idioma español por contenido");
        check(Clasificador.IdiomaTexto(en) == "Inglés", "Idioma inglés por contenido");
        check(Clasificador.IdiomaTexto(pt) == "Portugués", "Idioma portugués por contenido");
        check(Clasificador.IdiomaTexto("Hola") == "Sin determinar", "Texto insuficiente sin idioma forzado");
        string dir = Path.Combine(root, "entrada-clasificar"); Directory.CreateDirectory(dir);
        var source = Path.Combine(dir, "Libro.pdf"); File.WriteAllText(source, "%PDF-1.7 ejemplo");
        options.ClasificarPorIdioma = false; options.EliminarDuplicados = false;
        var result = RenombradorCore.ProcesarCarpeta(dir, options, _ => {}, (_, _) => {});
        var target = Path.Combine(options.CarpetaDestino, "PDF", "L", "Libro.pdf");
        check(result.Clasificados == 1 && File.Exists(target) && !File.Exists(source), "Movimiento a PDF/L sin cambiar contenido");
        File.WriteAllText(source, "%PDF-1.7 otro");
        result = RenombradorCore.ProcesarCarpeta(dir, options, _ => {}, (_, _) => {});
        check(result.Clasificados == 1 && File.Exists(Path.Combine(options.CarpetaDestino, "PDF", "L", "Libro_1.pdf")) &&
            File.ReadAllText(target) == "%PDF-1.7 ejemplo", "Clasificación sin sobrescribir destino");
        var invalid = new OpcionesRenombrado { ClasificarArchivos = true, CarpetaDestino = dir };
        bool rejected = false;
        try { RenombradorCore.ProcesarCarpeta(dir, invalid, _ => {}, (_, _) => {}); }
        catch (ArgumentException) { rejected = true; }
        check(rejected, "Destino igual al origen rechazado antes de modificar");
    }
}
