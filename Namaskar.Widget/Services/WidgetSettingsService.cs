using System.IO;
using System.Text.Json;

namespace Namaskar.Widget.Services;

/// <summary>
/// Persists the widget's window position and scale across sessions.
/// </summary>
public sealed class WidgetSettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Namaskar.Widget",
        "settings.json");

    public WidgetSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<WidgetSettings>(json);
                if (settings is not null)
                {
                    return settings;
                }
            }
        }
        catch (IOException)
        {
        }
        catch (JsonException)
        {
        }

        return new WidgetSettings();
    }

    public void Save(WidgetSettings settings)
    {
        try
        {
            string? directory = Path.GetDirectoryName(SettingsPath);
            if (directory is not null)
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(settings);
            File.WriteAllText(SettingsPath, json);
        }
        catch (IOException)
        {
        }
    }
}
