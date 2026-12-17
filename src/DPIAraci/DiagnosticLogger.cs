using System.Text;

namespace DPIAraci;

public sealed class DiagnosticLogger
{
    private readonly object _lock = new();
    private readonly string _logPath;
    private readonly long _maxBytes;

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "sorun_gunlugu.log");

    public DiagnosticLogger(string? logPath = null, long maxBytes = 512 * 1024)
    {
        _logPath = string.IsNullOrWhiteSpace(logPath) ? DefaultPath : logPath;
        _maxBytes = Math.Max(1024, maxBytes);
    }

    public string LogPath => _logPath;

    public void LogEvent(string category, string message)
    {
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{category}] {message}{Environment.NewLine}";
        WriteRaw(line);
    }

    public void LogIssue(string issueSummary, string likelyCause, string suggestedFix)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [SORUN] {issueSummary}");
        sb.AppendLine($"    Olası Neden : {likelyCause}");
        sb.AppendLine($"    Önerilen Çözüm: {suggestedFix}");
        WriteRaw(sb.ToString());
    }

    private void WriteRaw(string text)
    {
        lock (_lock)
        {
            try
            {
                string? dir = Path.GetDirectoryName(_logPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                RotateIfNeeded();
                File.AppendAllText(_logPath, text, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    private void RotateIfNeeded()
    {
        if (!File.Exists(_logPath))
            return;

        var info = new FileInfo(_logPath);
        if (info.Length <= _maxBytes)
            return;

        int keepBytes = (int)Math.Min(info.Length, Math.Max(512, _maxBytes / 4));
        byte[] all = File.ReadAllBytes(_logPath);
        int start = Math.Max(0, all.Length - keepBytes);

        // Advance to next newline so we don't slice mid-UTF8 or mid-line
        while (start < all.Length && all[start] != (byte)'\n')
            start++;
        if (start < all.Length && all[start] == (byte)'\n')
            start++;

        string tail = start < all.Length ? Encoding.UTF8.GetString(all, start, all.Length - start) : string.Empty;
        string header = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [BİLGİ] Eski günlük kayıtları boyut sınırı nedeniyle kırpıldı.{Environment.NewLine}";
        File.WriteAllText(_logPath, header + tail, Encoding.UTF8);
    }
}
