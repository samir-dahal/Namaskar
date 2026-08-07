using Microsoft.Win32;

namespace Namaskar.Widget.Services;

/// <summary>
/// Enables/disables launching the widget when the user signs in, via the
/// per-user Run registry key. The registry is the single source of truth -
/// nothing about this is mirrored into settings.json - so there's no state
/// to drift out of sync with what Windows will actually do.
/// </summary>
public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Namaskar.Widget";

    public bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) is string existing && existing == GetQuotedExecutablePath();
    }

    public void SetEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

        if (enabled)
        {
            key.SetValue(ValueName, GetQuotedExecutablePath());
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    private static string GetQuotedExecutablePath()
    {
        string path = Environment.ProcessPath ?? Environment.GetCommandLineArgs()[0];
        return $"\"{path}\"";
    }
}
