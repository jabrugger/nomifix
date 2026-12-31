using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Nomifix;

public partial class MainForm : Form
{
    private static readonly string RutaLog =
        Path.Combine(AppContext.BaseDirectory, "nomifix.log");

    private bool _procesando;

    public MainForm()
    {
        InitializeComponent();
        AplicarPreferencias(ConfiguracionPersistente.Cargar());
    }

    // ------------------------------------------------------------------
    // Preferencias
    // ------------------------------------------------------------------

    private void AplicarPreferencias(Preferencias pref)
    {
        chkCorregir.Checked = pref.CorregirCaracteres;
        chkNormalizar.Checked = pref.NormalizarNombres;
        chkExtension.Checked = pref.DetectarExtensionPorContenido;
        chkUnico.Checked = pref.GenerarNombreUnico;
        chkMetadatosEpub.Checked = pref.UsarMetadatosEpub;
        chkDuplicados.Checked = pref.EliminarDuplicados;
        chkIdioma.Checked = pref.ClasificarPorIdioma;
        chkInicial.Checked = pref.ClasificarPorInicial;
        chkSubcarpetas.Checked = pref.IncluirSubcarpetas;
        numIntentos.Value = pref.MaxIntentos;
        numEspera.Value = (decimal)pref.EsperaSegundos;
    }

    private Preferencias LeerPreferencias() => new()
    {
        CorregirCaracteres = chkCorregir.Checked,
        NormalizarNombres = chkNormalizar.Checked,
        DetectarExtensionPorContenido = chkExtension.Checked,
        GenerarNombreUnico = chkUnico.Checked,
        UsarMetadatosEpub = chkMetadatosEpub.Checked,
        EliminarDuplicados = chkDuplicados.Checked,
        ClasificarPorIdioma = chkIdioma.Checked,
        ClasificarPorInicial = chkInicial.Checked,
        IncluirSubcarpetas = chkSubcarpetas.Checked,
        MaxIntentos = (int)numIntentos.Value,
        EsperaSegundos = (double)numEspera.Value
    };

    // ------------------------------------------------------------------
    // Carpetas
    // ------------------------------------------------------------------

    private void btnAgregar_Click(object? sender, EventArgs e)
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Seleccione la carpeta a procesar",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            if (!lstCarpetas.Items.Contains(dlg.SelectedPath))
                lstCarpetas.Items.Add(dlg.SelectedPath);
            else
                MessageBox.Show(this, "Esa carpeta ya está en la lista.", "Nomifix",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            ActualizarCarpetas();
        }
    }

    private void btnQuitar_Click(object? sender, EventArgs e)
    {
        if (lstCarpetas.SelectedIndex >= 0)
            lstCarpetas.Items.RemoveAt(lstCarpetas.SelectedIndex);
        ActualizarCarpetas();
    }

    private void btnLimpiar_Click(object? sender, EventArgs e)
    {
        lstCarpetas.Items.Clear();
        ActualizarCarpetas();
    }

    private void ActualizarCarpetas()
    {
        int total = lstCarpetas.Items.Count;
        lblCarpetas.Text = total == 0 ? "Todavía no agregaste carpetas" :
            $"{total} {(total == 1 ? "carpeta seleccionada" : "carpetas seleccionadas")}";
        lblVacio.Visible = total == 0;
        btnQuitar.Enabled = !_procesando && lstCarpetas.SelectedIndex >= 0;
        btnLimpiar.Enabled = !_procesando && total > 0;
        btnProcesar.Enabled = !_procesando && total > 0;
        lstCarpetas.HorizontalExtent = lstCarpetas.Items.Cast<string>()
            .Select(path => TextRenderer.MeasureText(path, lstCarpetas.Font).Width + 24).DefaultIfEmpty(0).Max();
    }

    // ------------------------------------------------------------------
    // Procesamiento
    // ------------------------------------------------------------------

    private async void btnProcesar_Click(object? sender, EventArgs e)
    {
        if (lstCarpetas.Items.Count == 0)
        {
            MessageBox.Show(this,
                "Agregue al menos una carpeta para procesar.",
                "Nomifix", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (chkClasificar.Checked && string.IsNullOrWhiteSpace(txtDestino.Text))
        {
            MessageBox.Show(this, "Elegí la carpeta de destino en la pestaña Clasificación.", "Nomifix", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var carpetas = lstCarpetas.Items.Cast<string>().ToList();
        var opciones = new OpcionesRenombrado
        {
            ClasificarArchivos = chkClasificar.Checked,
            ClasificarPorIdioma = chkIdioma.Checked,
            ClasificarPorInicial = chkInicial.Checked,
            CarpetaDestino = txtDestino.Text,
            IncluirSubcarpetas = chkSubcarpetas.Checked,
            CorregirCaracteres = chkCorregir.Checked,
            NormalizarNombres = chkNormalizar.Checked,
            DetectarExtensionPorContenido = chkExtension.Checked,
            GenerarNombreUnico = chkUnico.Checked,
            EliminarDuplicados = chkDuplicados.Checked,
            UsarMetadatosEpub = chkMetadatosEpub.Checked,
            MaxIntentos = (int)numIntentos.Value,
            EsperaSegundos = (double)numEspera.Value
        };

        SetProcesando(true);
        Log("═══════════════════════════════════════════════");
        Log("Inicio del proceso");

        try
        {
            var resumen = await Task.Run(() =>
            {
                var total = new ResultadoProceso();
                var unicas = carpetas.Select(Path.GetFullPath).Select(p => Path.TrimEndingDirectorySeparator(p))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                foreach (var carpeta in unicas)
                {
                    if (opciones.IncluirSubcarpetas && unicas.Any(otra =>
                        !otra.Equals(carpeta, StringComparison.OrdinalIgnoreCase) &&
                        carpeta.StartsWith(Path.TrimEndingDirectorySeparator(otra) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    try { total.Sumar(RenombradorCore.ProcesarCarpeta(carpeta, opciones, LogSeguro, LogSeguro)); }
                    catch (Exception ex)
                    {
                        total.Errores++;
                        LogSeguro("ERROR", $"No se pudo procesar '{carpeta}': {ex.Message}");
                    }
                }
                return total;
            });
            Log(resumen.ToString(), resumen.Errores > 0 ? "WARNING" : "INFO");
            lblEstado.Text = resumen.ToString();
        }
        catch (Exception ex)
        {
            Log($"Proceso interrumpido: {ex.Message}", "ERROR");
            lblEstado.Text = "Proceso interrumpido · Revisá el registro";
        }
        finally
        {
            string estado = lblEstado.Text;
            SetProcesando(false);
            lblEstado.Text = estado;
        }
    }
    private void SetProcesando(bool procesando)
    {
        _procesando = procesando;
        btnProcesar.Enabled = !procesando;
        btnAgregar.Enabled = !procesando;
        btnQuitar.Enabled = !procesando;
        btnLimpiar.Enabled = !procesando;
        chkSubcarpetas.Enabled = !procesando;
        chkCorregir.Enabled = !procesando;
        chkNormalizar.Enabled = !procesando;
        chkExtension.Enabled = !procesando;
        chkUnico.Enabled = !procesando;
        chkMetadatosEpub.Enabled = !procesando;
        chkDuplicados.Enabled = !procesando;
        chkClasificar.Enabled = !procesando;
        chkIdioma.Enabled = !procesando;
        chkInicial.Enabled = !procesando;
        numIntentos.Enabled = !procesando;
        numEspera.Enabled = !procesando;
        btnDestino.Enabled = !procesando;
        progressBar.Visible = procesando;
        btnProcesar.Text = procesando ? "Procesando…" : "Procesar archivos";
        lblEstado.Text = procesando ? "●  Procesando archivos…" : "●  En espera";
        ActualizarCarpetas();
    }

    // ------------------------------------------------------------------
    // Logging (consola dentro de la app + archivo nomifix.log)
    // ------------------------------------------------------------------

    private void LogSeguro(string mensaje) => BeginInvoke(new Action(() => Log(mensaje)));

    private void LogSeguro(string nivel, string mensaje) => BeginInvoke(new Action(() => Log(mensaje, nivel)));

    private void Log(string mensaje, string nivel = "INFO")
    {
        // Archivo de log
        try
        {
            File.AppendAllText(RutaLog,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {nivel} - {mensaje}{Environment.NewLine}",
                Encoding.UTF8);
        }
        catch
        {
            // Si el log está bloqueado, no interrumpir el proceso
        }

        // Consola de la app
        txtLog.SelectionStart = txtLog.TextLength;
        txtLog.SelectionColor = nivel == "ERROR" || mensaje.Contains("❌")
            ? System.Drawing.Color.FromArgb(255, 161, 157)
            : nivel == "WARNING" || mensaje.Contains("⚠")
                ? System.Drawing.Color.FromArgb(242, 207, 135)
                : System.Drawing.Color.FromArgb(218, 230, 235);
        txtLog.AppendText($"{DateTime.Now:HH:mm:ss}  {mensaje}{Environment.NewLine}");
        txtLog.ScrollToCaret();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_procesando && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            MessageBox.Show(this, "Hay un proceso en curso. Esperá a que termine.",
                "Nomifix", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        base.OnFormClosing(e);
        if (!e.Cancel) ConfiguracionPersistente.Guardar(LeerPreferencias());
    }

    private void btnAcercaDe_Click(object? sender, EventArgs e)
    {
        using var dlg = new AcercaDe();
        dlg.ShowDialog(this);
    }

    private void btnCerrar_Click(object? sender, EventArgs e)
    {
        if (_procesando)
        {
            MessageBox.Show(this,
                "Hay un proceso en curso. Espere a que termine.",
                "Nomifix", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Close();
    }
}




