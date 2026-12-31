using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Nomifix;

internal sealed class AcercaDe : Form
{
    private const string Sitio = "https://ideaworks.com.ar/software/nomifix/";

    public AcercaDe()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.White;
        ForeColor = MainForm.Ink;
        Text = "Acerca de Nomifix";
        ClientSize = new Size(420, 302);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;

        var page = MainForm.Filas(MainForm.Fija(42), MainForm.Fija(26), MainForm.Fija(34),
            MainForm.Fija(26), MainForm.Fija(26), MainForm.Fija(26), MainForm.Flexible(), MainForm.Fija(40));
        page.Padding = new Padding(28, 18, 28, 18);
        Controls.Add(page);

        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            .Replace("-beta.", " Beta ");
        page.Controls.Add(MainForm.Texto("Nomifix", 24, MainForm.Ink, true), 0, 0);
        page.Controls.Add(MainForm.Texto($"Versión {version}", 10, MainForm.Muted), 0, 1);
        page.Controls.Add(MainForm.Texto("Jorge Andrés Brugger · ideaworks", 10, MainForm.Ink), 0, 2);

        page.Controls.Add(MainForm.Texto("Licencia MIT", 10, MainForm.Muted), 0, 3);

        var enlace = new LinkLabel
        {
            Text = Sitio, Dock = DockStyle.Fill, Margin = Padding.Empty,
            TextAlign = ContentAlignment.MiddleLeft, LinkColor = MainForm.Accent,
            ActiveLinkColor = MainForm.Accent, VisitedLinkColor = MainForm.Accent
        };
        enlace.LinkClicked += (_, _) => AbrirSitio();
        page.Controls.Add(enlace, 0, 5);
        page.Controls.Add(MainForm.Texto("Usa PdfPig y SearchPioneer.Lingua (Apache-2.0)", 9, MainForm.Muted), 0, 4);

        var cerrar = MainForm.Boton("Cerrar");
        cerrar.Anchor = AnchorStyles.Right;
        cerrar.Margin = Padding.Empty;
        cerrar.DialogResult = DialogResult.OK;
        page.Controls.Add(cerrar, 0, 7);
        AcceptButton = CancelButton = cerrar;
        ActiveControl = cerrar;
        ResumeLayout(true);
    }

    private void AbrirSitio()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Sitio) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"No se pudo abrir {Sitio}\n{ex.Message}", "Nomifix",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
