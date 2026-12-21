using System.Runtime.InteropServices;

namespace SLib.DesktopApp;

internal static class DesktopShortcutHelper
{
    public const string ShortcutFileName = "SLib - Quản lý thư viện.lnk";

    public static string ShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        ShortcutFileName);

    public static void EnsureFirstRunDesktopShortcut()
    {
        if (AppSettings.Current.DesktopShortcutCreated) return;
        try
        {
            if (!File.Exists(ShortcutPath))
                CreateOrUpdateShortcut();

            AppSettings.Current.DesktopShortcutCreated = true;
            AppSettings.Save(AppSettings.Current);
        }
        catch
        {
        }
    }

    public static string CreateOrUpdateShortcut()
    {
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            exePath = Application.ExecutablePath;

        string workDir = Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory;
        string linkPath = ShortcutPath;

        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("Không thể khởi tạo WScript.Shell trên Windows.");

        object? shell = null;
        object? shortcut = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            dynamic dynShell = shell!;
            shortcut = dynShell.CreateShortcut(linkPath);
            dynamic dynShortcut = shortcut;
            dynShortcut.TargetPath = exePath;
            dynShortcut.WorkingDirectory = workDir;
            dynShortcut.IconLocation = $"{exePath},0";
            dynShortcut.Description = "SLib — Phần mềm Quản lý Thư viện";
            dynShortcut.Save();
        }
        finally
        {
            if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
            if (shell != null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
        }

        return linkPath;
    }
}
