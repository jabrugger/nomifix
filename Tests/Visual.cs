using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Nomifix;

internal static class Visual
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        using var form = new MainForm();
        form.ShowInTaskbar = false; form.StartPosition = FormStartPosition.Manual; form.Location = new Point(-32000, -32000); form.Show();
        form.PerformLayout();
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.GetFullPath(args[0]));
        foreach (var check in Descendants(form).OfType<CheckBox>())
            Console.WriteLine($"{check.Text}: {check.Width}x{check.Height}, parent={check.Parent.Size}");
        var list = Descendants(form).OfType<ListBox>().Single();
        list.Items.Add(@"C:\Biblioteca\Libros para organizar");
        list.SelectedIndex = 0;
        form.Size = form.MinimumSize;
        form.PerformLayout();
        using var small = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(small, new Rectangle(Point.Empty, small.Size));
        small.Save(Path.GetFullPath(args[1]));
        var tabs = Descendants(form).OfType<TabControl>().Single(); tabs.SelectedIndex = 1; form.PerformLayout();
        using var sorting = new Bitmap(form.Width, form.Height); form.DrawToBitmap(sorting, new Rectangle(Point.Empty, sorting.Size)); sorting.Save(Path.GetFullPath("interfaz-clasificacion.png"));
    }
    private static IEnumerable<Control> Descendants(Control control)
    {
        foreach (Control child in control.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}


