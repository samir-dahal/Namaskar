using System.ComponentModel;
using System.Windows;
using Namaskar.Widget.Models;
using Namaskar.Widget.Services;
using Namaskar.Widget.ViewModels;

namespace Namaskar.Widget;

/// <summary>
/// Ordinary interactive settings window for moving/scaling the widget and
/// switching language. Closing it hides it rather than exiting the app -
/// the tray icon reopens it.
/// </summary>
public partial class ControlWindow : Window
{
    private readonly AppSettingsViewModel _appSettings;
    private readonly StartupService _startupService = new();

    public ControlWindow(AppSettingsViewModel appSettings)
    {
        // DataContext must be set before InitializeComponent() - setting it
        // afterward left the XAML-declared {Binding ...} expressions
        // Unattached in this project's WPF/.NET setup, so every slider and
        // text binding silently showed 0/empty instead of the real value.
        _appSettings = appSettings;
        DataContext = _appSettings;

        InitializeComponent();

        if (appSettings.Language == WidgetLanguage.English)
        {
            EnglishRadio.IsChecked = true;
        }
        else
        {
            NepaliRadio.IsChecked = true;
        }

        if (appSettings.BackgroundMode == WidgetBackgroundMode.TransparentBlur)
        {
            TransparentBlurRadio.IsChecked = true;
        }
        else
        {
            DailyImageRadio.IsChecked = true;
        }

        if (_startupService.IsEnabled())
        {
            AutoStartOnRadio.IsChecked = true;
        }
        else
        {
            AutoStartOffRadio.IsChecked = true;
        }
    }

    private void NepaliRadio_OnChecked(object sender, RoutedEventArgs e) => _appSettings.Language = WidgetLanguage.Nepali;

    private void EnglishRadio_OnChecked(object sender, RoutedEventArgs e) => _appSettings.Language = WidgetLanguage.English;

    private void DailyImageRadio_OnChecked(object sender, RoutedEventArgs e) => _appSettings.BackgroundMode = WidgetBackgroundMode.DailyImage;

    private void TransparentBlurRadio_OnChecked(object sender, RoutedEventArgs e) => _appSettings.BackgroundMode = WidgetBackgroundMode.TransparentBlur;

    private void AutoStartOnRadio_OnChecked(object sender, RoutedEventArgs e) => _startupService.SetEnabled(true);

    private void AutoStartOffRadio_OnChecked(object sender, RoutedEventArgs e) => _startupService.SetEnabled(false);

    private void Window_OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
