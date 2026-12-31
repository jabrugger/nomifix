#nullable enable
using System.Drawing;
using System.Windows.Forms;

namespace Nomifix;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;
    private Button btnAgregar = null!, btnQuitar = null!, btnLimpiar = null!, btnProcesar = null!, btnCerrar = null!;
    private ListBox lstCarpetas = null!;
    private CheckBox chkSubcarpetas = null!, chkCorregir = null!, chkNormalizar = null!, chkExtension = null!, chkUnico = null!, chkMetadatosEpub = null!, chkDuplicados = null!;
    private CheckBox chkClasificar = null!, chkIdioma = null!, chkInicial = null!;
    private TextBox txtDestino = null!;
    private Button btnDestino = null!;
    private RichTextBox txtLog = null!;
    private ProgressBar progressBar = null!;
    private NumericUpDown numIntentos = null!, numEspera = null!;
    private Label lblEstado = null!, lblCarpetas = null!, lblVacio = null!;
    internal static readonly Color Ink = Color.FromArgb(29, 42, 55);
    internal static readonly Color Muted = Color.FromArgb(94, 110, 123);
    internal static readonly Color Accent = Color.FromArgb(16, 112, 102);
    private static readonly Color Canvas = Color.FromArgb(242, 245, 247);

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    internal static Label Texto(string text, float size, Color color, bool bold = false) => new()
    {
        Text = text, AutoSize = false, Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty
    };

    internal static Button Boton(string text, bool primary = false)
    {
        var button = new Button
        {
            Text = text, AutoSize = false, Size = new Size(primary ? 190 : 108, 40),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = primary ? Accent : Color.White, ForeColor = primary ? Color.White : Ink,
            Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 0, 8, 0),
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(214, 222, 227);
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(12, 91, 84) : Canvas;
        return button;
    }

    internal static TableLayoutPanel Filas(params RowStyle[] rows)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1,
            RowCount = rows.Length, Margin = Padding.Empty, Padding = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var row in rows) panel.RowStyles.Add(row);
        return panel;
    }
    internal static RowStyle Fija(float height) => new(SizeType.Absolute, height);
    internal static RowStyle Flexible() => new(SizeType.Percent, 100);

    private static Control Opcion(out CheckBox check, string title, string description, bool selected)
    {
        var panel = Filas(Fija(30), Flexible());
        panel.Padding = new Padding(14, 5, 14, 6);
        panel.BackColor = Color.FromArgb(247, 249, 250);
        panel.Margin = new Padding(0, 0, 0, 7);
        check = new CheckBox { Text = title, Checked = selected, Dock = DockStyle.Fill,
            AutoSize = false, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Ink,
            Cursor = Cursors.Hand, Margin = Padding.Empty, AccessibleDescription = description };
        panel.Controls.Add(check, 0, 0);
        var detail = Texto(description, 9, Muted);
        detail.Padding = new Padding(19, 0, 0, 0);
        detail.TextAlign = ContentAlignment.TopLeft;
        panel.Controls.Add(detail, 0, 1);
        return panel;
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = Canvas;
        ForeColor = Ink;
        Text = "Nomifix Beta · Renombrar y organizar";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        ClientSize = new Size(1080, 900);
        MinimumSize = new Size(1040, 860);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        var page = Filas(Fija(96), Flexible(), Fija(150), Fija(86));
        page.Padding = new Padding(28, 12, 28, 12);
        Controls.Add(page);

        var header = Filas(Fija(22), Fija(42), Fija(25));
        header.Controls.Add(Texto("UTILIDADES  /  ARCHIVOS", 9, Accent, true), 0, 0);
        header.Controls.Add(Texto("Un nombre mejor para cada archivo.", 24, Ink, true), 0, 1);
        header.Controls.Add(Texto("Elegí tus carpetas, configurá las reglas y seguí cada cambio.", 10, Muted), 0, 2);
        page.Controls.Add(header, 0, 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 6, 0, 16) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        body.RowStyles.Add(Flexible());
        page.Controls.Add(body, 0, 1);

        var folders = Filas(Fija(34), Fija(28), Flexible(), Fija(52), Fija(34), Fija(78));
        folders.BackColor = Color.White;
        folders.Padding = new Padding(20, 14, 20, 14);
        folders.Margin = new Padding(0, 0, 16, 0);
        folders.Controls.Add(Texto("01   Carpetas", 14, Ink, true), 0, 0);
        lblCarpetas = Texto("Todavía no agregaste carpetas", 9, Muted);
        folders.Controls.Add(lblCarpetas, 0, 1);
        var listHost = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Margin = new Padding(0, 10, 0, 14) };
        lstCarpetas = new ListBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None,
            BackColor = Canvas, ForeColor = Ink, Font = new Font("Segoe UI", 10),
            IntegralHeight = false, HorizontalScrollbar = true, ItemHeight = 32,
            DrawMode = DrawMode.OwnerDrawFixed, AccessibleName = "Carpetas a procesar" };
        lstCarpetas.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using var brush = new SolidBrush(selected ? Color.FromArgb(218, 238, 232) : Canvas);
            e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, lstCarpetas.Items[e.Index].ToString(), lstCarpetas.Font,
                new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height), Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            e.DrawFocusRectangle();
        };
        lblVacio = Texto("Tu próxima limpieza empieza acá.\n\nAgregá una o más carpetas\npara preparar el renombrado.", 11, Muted);
        lblVacio.TextAlign = ContentAlignment.MiddleCenter;
        listHost.Controls.Add(lstCarpetas);
        listHost.Controls.Add(lblVacio);
        folders.Controls.Add(listHost, 0, 2);
        var folderActions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        btnAgregar = Boton("+ Agregar"); btnQuitar = Boton("Quitar"); btnLimpiar = Boton("Vaciar lista");
        btnAgregar.Click += btnAgregar_Click; btnQuitar.Click += btnQuitar_Click; btnLimpiar.Click += btnLimpiar_Click;
        folderActions.Controls.AddRange([btnAgregar, btnQuitar, btnLimpiar]);
        folders.Controls.Add(folderActions, 0, 3);
        chkSubcarpetas = new CheckBox { Text = "Incluir subcarpetas", Checked = true, Dock = DockStyle.Fill, AutoSize = true, Cursor = Cursors.Hand };
        folders.Controls.Add(chkSubcarpetas, 0, 4);
        body.Controls.Add(folders, 0, 0);

        var rules = Filas(Fija(34), Fija(26), Flexible());
        rules.BackColor = Color.White; rules.Padding = new Padding(20, 14, 20, 10);
        rules.Controls.Add(Texto("02   Opciones de procesamiento", 14, Ink, true), 0, 0);
        rules.Controls.Add(Texto("Combiná las opciones que necesitás.", 9, Muted), 0, 1);
        var options = Filas(Flexible(), Flexible(), Flexible(), Flexible(), Flexible());
        options.Controls.Add(Opcion(out chkNormalizar, "Normalizar nombres", "Ordena espacios y guiones; quita «versión N» al final.", true), 0, 0);
        options.Controls.Add(Opcion(out chkCorregir, "Corregir caracteres", "Repara nombres como JosÃ© → José y NiÃ±o → Niño.", true), 0, 1);
        options.Controls.Add(Opcion(out chkExtension, "Detectar y corregir extensiones", "Reconoce formatos por su contenido y recupera extensiones.", true), 0, 2);
        options.Controls.Add(Opcion(out chkUnico, "Resolver nombres repetidos", "Agrega _1, _2… cuando el nombre de destino está ocupado.", true), 0, 3);
        options.Controls.Add(Opcion(out chkMetadatosEpub, "Usar los metadatos del EPUB", "Título — Autor, según los datos disponibles dentro del libro.", false), 0, 4);
        folders.Controls.Add(Opcion(out chkDuplicados, "Retirar duplicados idénticos", "En cada carpeta: conserva uno y envía copias a la Papelera.", true), 0, 5);
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 7) };
        var tabNames = new TabPage("Nombres") { BackColor = Color.White, Padding = new Padding(0, 6, 0, 0) };
        // Alturas mínimas y scroll para pantallas pequeñas o escalado de Windows.
        options.Dock = DockStyle.Fill;
        tabNames.AutoScroll = true;
        tabNames.Controls.Add(options);
        var tabSort = new TabPage("Clasificación") { BackColor = Color.White, Padding = new Padding(10), AutoScroll = true };
        var sort = Filas(Fija(64), Fija(64), Fija(64), Fija(24), Fija(42), Fija(42));
        sort.Dock = DockStyle.Top; sort.Height = 300;
        sort.Controls.Add(Opcion(out chkClasificar, "Clasificar al terminar", "Mueve los archivos a las categorías de la carpeta de destino.", false), 0, 0);
        sort.Controls.Add(Opcion(out chkIdioma, "Separar libros por idioma", "Español/PDF, Inglés/EPUB, Portugués… según su contenido.", true), 0, 1);
        sort.Controls.Add(Opcion(out chkInicial, "Agrupar libros por inicial", "Agrega A, B, C… dentro de cada formato.", false), 0, 2);
        sort.Controls.Add(Texto("CARPETA DE DESTINO", 9, Muted, true), 0, 3);
        var dest = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        dest.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); dest.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        txtDestino = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, PlaceholderText = "Elegí dónde guardar los archivos", AccessibleName = "Carpeta de destino", Margin = new Padding(0, 6, 8, 0) };
        btnDestino = Boton("Elegir…");
        btnDestino.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Carpeta de destino de la clasificación", UseDescriptionForTitle = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) txtDestino.Text = dialog.SelectedPath;
        };
        dest.Controls.Add(txtDestino, 0, 0); dest.Controls.Add(btnDestino, 1, 0);
        sort.Controls.Add(dest, 0, 4);
        sort.Controls.Add(Texto("Los nombres repetidos se conservan con un sufijo.\nEl idioma pendiente de revisión va a «Sin determinar».", 9, Muted), 0, 5);
        tabSort.Controls.Add(sort);
        var tabRetry = new TabPage("Reintentos") { BackColor = Color.White, Padding = new Padding(10), AutoScroll = true };
        var retry = Filas(Fija(24), Fija(42), Fija(24), Fija(42), Fija(44));
        retry.Dock = DockStyle.Top; retry.Height = 176;
        retry.Controls.Add(Texto("CANTIDAD DE INTENTOS", 9, Muted, true), 0, 0);
        numIntentos = new NumericUpDown { Minimum = ConfiguracionPersistente.MinIntentos, Maximum = ConfiguracionPersistente.MaxIntentosPermitidos,
            Width = 110, Margin = new Padding(0, 4, 0, 0), AccessibleName = "Cantidad de intentos" };
        retry.Controls.Add(numIntentos, 0, 1);
        retry.Controls.Add(Texto("ESPERA ENTRE INTENTOS (SEGUNDOS)", 9, Muted, true), 0, 2);
        numEspera = new NumericUpDown { Minimum = (decimal)ConfiguracionPersistente.MinEspera, Maximum = (decimal)ConfiguracionPersistente.MaxEspera,
            DecimalPlaces = 1, Increment = 0.5m, Width = 110, Margin = new Padding(0, 4, 0, 0), AccessibleName = "Segundos de espera entre intentos" };
        retry.Controls.Add(numEspera, 0, 3);
        retry.Controls.Add(Texto("Se usan cuando otro programa tiene un archivo bloqueado.", 9, Muted), 0, 4);
        tabRetry.Controls.Add(retry);
        tabs.TabPages.AddRange([tabNames, tabSort, tabRetry]);
        rules.Controls.Add(tabs, 0, 2);
        body.Controls.Add(rules, 1, 0);

        var activity = Filas(Fija(36), Flexible());
        activity.BackColor = Color.FromArgb(25, 38, 49);
        activity.Padding = new Padding(20, 10, 20, 16);
        activity.Controls.Add(Texto("ACTIVIDAD   /   Registro de esta sesión", 10, Color.FromArgb(187, 210, 215), true), 0, 0);
        txtLog = new RichTextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, ReadOnly = true,
            BackColor = activity.BackColor, ForeColor = Color.FromArgb(218, 230, 235),
            Font = new Font("Consolas", 9.5f), DetectUrls = false, AccessibleName = "Registro de actividad",
            Text = "Todo listo. Agregá carpetas para comenzar.\n", TabStop = true };
        activity.Controls.Add(txtLog, 0, 1);
        page.Controls.Add(activity, 0, 2);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 14, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 428));
        var status = Filas(Fija(48), Fija(5));
        lblEstado = Texto("●  En espera · Los cambios se aplican a los archivos", 9, Muted);
        status.Controls.Add(lblEstado, 0, 0);
        progressBar = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, Visible = false, Margin = Padding.Empty };
        status.Controls.Add(progressBar, 0, 1);
        footer.Controls.Add(status, 0, 0);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        var btnAcercaDe = Boton("Acerca de"); btnCerrar = Boton("Cerrar"); btnProcesar = Boton("Procesar archivos", true);
        btnAcercaDe.Click += btnAcercaDe_Click; btnCerrar.Click += btnCerrar_Click; btnProcesar.Click += btnProcesar_Click;
        actions.Controls.AddRange([btnAcercaDe, btnCerrar, btnProcesar]);
        footer.Controls.Add(actions, 1, 0);
        page.Controls.Add(footer, 0, 3);
        lstCarpetas.SelectedIndexChanged += (_, _) => ActualizarCarpetas();
        ActualizarCarpetas();
        ResumeLayout(true);
    }
}







