using System.Text.Json;
using WhatsAppChatNavigator.Core.Settings;

namespace WhatsAppChatNavigator.Core.Services;

public static class SessionStateService
{
    private static readonly string SettingsFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhatsAppChatNavigator");

    private static string StateFilePath =>
        Path.Combine(SettingsFolder, "state.json");

    private static string AppSettingsFilePath =>
        Path.Combine(SettingsFolder, "settings.json");

    public static SessionState LoadState()
    {
        try
        {
            if (!File.Exists(StateFilePath))
                return new SessionState();

            var json = File.ReadAllText(StateFilePath);
            return JsonSerializer.Deserialize<SessionState>(json) ?? new SessionState();
        }
        catch
        {
            return new SessionState();
        }
    }

    public static void SaveState(SessionState state)
    {
        EnsureFolderExists();
        state.SavedAt = DateTimeOffset.Now;
        var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(StateFilePath, json);
    }

    public static AppSettings LoadAppSettings()
    {
        try
        {
            if (!File.Exists(AppSettingsFilePath))
                return new AppSettings();

            var json = File.ReadAllText(AppSettingsFilePath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void SaveAppSettings(AppSettings settings)
    {
        EnsureFolderExists();
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(AppSettingsFilePath, json);
    }

    private static void EnsureFolderExists()
    {
        Directory.CreateDirectory(SettingsFolder);
    }
}