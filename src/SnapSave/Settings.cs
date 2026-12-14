using System.IO;
using System.Text.Json;

namespace SnapSave;

/// <summary>User settings persisted as JSON in %APPDATA%\SnapSave.</summary>
public class AppSettings
{
    public uint Modifiers { get; set; } = NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT;
    public uint VirtualKey { get; set; } = 0x2C; // VK_SNAPSHOT (PrintScreen)
    public string SaveFolder { get; set; } = DefaultFolder;
    public string Format { get; set; } = "PNG";
    public bool ShowNotifications { get; set; } = true;

    public static string DefaultFolder
    {
        get
        {
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            return Path.Combine(pictures, "SnapSave");
        }
    }

    private static string FilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnapSave", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    if (string.IsNullOrWhiteSpace(settings.SaveFolder) || !Directory.Exists(Path.GetPathRoot(settings.SaveFolder) ?? ""))
                        settings.SaveFolder = DefaultFolder;
                    return settings;
                }
            }
        }
        catch
        {
            // corrupted settings -> fall back to defaults
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // ignore persistence errors
        }
    }
}