using System.Windows;
using System.Windows.Forms;
using Namaskar.Widget.Services;
using Namaskar.Widget.ViewModels;
using Application = System.Windows.Application;

namespace Namaskar.Widget;

public partial class App : Application
{
    private NotifyIcon? _trayIcon;
    private ControlWindow? _controlWindow;
    private AppSettingsViewModel? _appSettings;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settingsService = new WidgetSettingsService();
        var settings = settingsService.Load();

        _appSettings = new AppSettingsViewModel(settingsService, settings);
        var todayInfo = new TodayInfoViewModel(_appSettings);

        var mainWindow = new MainWindow(todayInfo, _appSettings);
        mainWindow.Show();

        _controlWindow = new ControlWindow(_appSettings);
        _controlWindow.Show();

        SetupTrayIcon();
    }

    private void SetupTrayIcon()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Settings", null, (_, _) => ShowControlWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApplication());

        _trayIcon = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "Nepali Date Widget",
            ContextMenuStrip = menu,
        };
        _trayIcon.DoubleClick += (_, _) => ShowControlWindow();
    }

    private void ShowControlWindow()
    {
        _controlWindow?.Show();
        _controlWindow?.Activate();
    }

    private void ExitApplication()
    {
        _appSettings?.Save();
        _trayIcon!.Visible = false;
        _trayIcon.Dispose();
        Shutdown();
    }
}
