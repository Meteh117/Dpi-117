namespace DPIAraci;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Global\DPIAraci_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Meto Dpi zaten arka planda çalışıyor.\nSaat yanındaki (sistem tepsisi) simgeden açabilirsiniz.",
                "Meto Dpi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
