using System.Text.Json;
using Minicraft.Engine.Configuration;

namespace Minicraft.Applications.Client;

public static class SettingsStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static GameSettings Load(string? path = null)
    {
        var filePath = path ?? DefaultPath;
        if (!File.Exists(filePath))
        {
            var defaults = new GameSettings();
            Save(defaults, filePath);
            return defaults;
        }

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<GameSettings>(json, JsonOptions) ?? new GameSettings();
    }

    public static void Save(GameSettings settings, string? path = null)
    {
        var filePath = path ?? DefaultPath;
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(filePath, json);
    }
}
