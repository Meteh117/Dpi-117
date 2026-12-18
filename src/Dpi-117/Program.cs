namespace Dpi117;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Global\Dpi117_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Dpi-117 zaten arka planda çalışıyor.\nSaat yanındaki (sistem tepsisi) simgeden açabilirsiniz.",
                "Dpi-117",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
