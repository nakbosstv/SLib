using System.Text.Json;

namespace SLib.DesktopApp;

public sealed class AppSettings
{
    public string Language { get; set; } = "vi";
    public string LibraryName { get; set; } = "SLib — Quản lý thư viện";
    public string StartupScreen { get; set; } = "dashboard";
    public decimal OverdueFinePerDay { get; set; } = 5000m;
    public decimal DamagedFineFallback { get; set; } = 50000m;
    public decimal LostFineFallback { get; set; } = 100000m;
    public int DefaultHoldMinutes { get; set; } = 15;
    public bool DesktopShortcutCreated { get; set; } = false;

    static string SettingsFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SLib", "settings.json");

    public static AppSettings Current { get; private set; } = new();

    public static void Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile));
                if (loaded != null) Current = loaded;
            }
        }
        catch
        {
            Current = new AppSettings();
        }
        ApplyRuntime();
    }

    public static void Save(AppSettings updated)
    {
        Current = updated;
        ApplyRuntime();
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
        var json = JsonSerializer.Serialize(updated, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsFile, json);
    }

    public static void ResetDefaults() => Save(new AppSettings());

    static void ApplyRuntime()
    {
        if (Current.Language is not ("vi" or "en")) Current.Language = "vi";
        if (Current.OverdueFinePerDay < 0) Current.OverdueFinePerDay = 5000m;
        if (Current.DamagedFineFallback < 0) Current.DamagedFineFallback = 50000m;
        if (Current.LostFineFallback < 0) Current.LostFineFallback = 100000m;
        if (Current.DefaultHoldMinutes is not (15 or 30 or 60)) Current.DefaultHoldMinutes = 15;

        SqlLibrary.DefaultOverdueFinePerDay = Current.OverdueFinePerDay;
        SqlLibrary.DefaultDamagedFineFallback = Current.DamagedFineFallback;
        SqlLibrary.DefaultLostFineFallback = Current.LostFineFallback;
    }
}
