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
        try
        {
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            try
            {
                new DiagnosticLogger().LogIssue(
                    "Beklenmeyen uygulama hatası",
                    ex.ToString(),
                    "Ayrıntılar için sorun_gunlugu.log dosyasını kontrol edin.");
            }
            catch
            {
            }

            MessageBox.Show(
                $"Uygulama başlatılırken beklenmeyen bir hata oluştu:\n\n{ex.Message}\n\nAyrıntılar sorun_gunlugu.log dosyasına kaydedildi.",
                "Dpi-117 — Hata",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
