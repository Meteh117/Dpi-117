using System.Text.Json;
using System.Text.Json.Serialization;

namespace DPIAraci;

public sealed class AppUserSettings
{
    public DpiPreset Preset { get; set; } = DpiPreset.TurkiyeVarsayilan;
    public DnsProvider DnsProvider { get; set; } = DnsProvider.YandexPrimary;
    public bool EnableDnsBypass { get; set; } = true;
    public bool BlockQuic { get; set; } = true;
    public bool MinimizeToTray { get; set; } = false;
    public bool AutoDetectCompleted { get; set; } = false;
    public string ThemeName { get; set; } = "Fluent 2 Koyu";
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "ayarlar.json");

    public static AppUserSettings Load(string? path = null)
    {
        string targetPath = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
        try
        {
            if (!File.Exists(targetPath))
                return new AppUserSettings();

            string json = File.ReadAllText(targetPath);
            if (string.IsNullOrWhiteSpace(json))
                return new AppUserSettings();

            return JsonSerializer.Deserialize<AppUserSettings>(json, JsonOptions) ?? new AppUserSettings();
        }
        catch
        {
            return new AppUserSettings();
        }
    }

    public static void Save(AppUserSettings settings, string? path = null)
    {
        string targetPath = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
        try
        {
            string? dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(targetPath, json);
        }
        catch
        {
        }
    }
}
