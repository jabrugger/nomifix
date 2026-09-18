# Próximas mejoras

## Identificación bibliográfica mediante búsqueda web (solicitada; no implementar todavía)

- Identificar títulos completos y autores para EPUB y PDF; incorporar edición cuando esté verificada.
- Aprovechar primero metadatos internos, ISBN, portada y página de créditos. Después contrastar con fuentes bibliográficas y editoriales en la web.
- Proponer nombres en formato `Título - Autor`; incluir edición cuando corresponda, sin confundir reimpresión, traducción o volumen con una edición distinta.
- Mostrar candidatos y fuente cuando exista ambigüedad; consultar al usuario antes de adoptar una regla nueva. No inventar títulos ni ediciones a partir de una coincidencia parcial.
- Definir con el usuario el formato exacto de edición, subtítulos, varios autores y volúmenes usando ejemplos reales.

## Reglas acordadas

- Duplicados: opción activada por defecto. Tamaño como filtro y contenido completo como prueba; exclusivamente dentro de cada carpeta.
- Conservar el nombre más limpio: priorizar extensión no provisional, ausencia de marcas de origen, emojis y sufijos de copia. Desempate alfabético.
- Enviar duplicados a la Papelera; no borrado permanente como alternativa.
- Normalización: quitar marcas reconocidas `(JM)`, `[JM]`, `PDFDrive`, `b-ok.xyz` y emojis. Ampliar la lista solo con ejemplos y criterios acordados.
- La carpeta `C:\temp\TestRenamer` es la colección de ejemplos. Preparar propuestas sin modificar originales mientras se definen casos ambiguos.
- Conservar el título actual si contradice los metadatos; registrar para revisión. Quitar la marca inicial `JM ` y conservar prefijos numéricos.
- Clasificación: primero categorías para los no libros. Solo los libros se organizan por idioma/formato y, opcionalmente, inicial (`Español/PDF/A`).

## OCR para PDF escaneados (solicitado; no implementar todavía)

- Evaluar una biblioteca o motor OCR integrable con .NET.
- Procesar solo las primeras páginas para obtener muestras de texto y estimar idioma; evitar OCR completo de cada libro.
- Reutilizar la extracción para identificar título, autor y edición cuando corresponda.
- Definir cantidad de páginas, tiempo máximo y tratamiento de baja confianza. Mantener «Sin determinar» cuando la muestra no alcance.
