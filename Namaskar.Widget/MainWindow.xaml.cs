using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Namaskar.Widget.Interop;
using Namaskar.Widget.ViewModels;

namespace Namaskar.Widget;

/// <summary>
/// Purely informational, click-through Nepali date widget attached to the
/// desktop's WorkerW wallpaper layer (immune to Win+D). All configuration
/// happens in the separate <see cref="ControlWindow"/>; this window never
/// receives mouse input.
/// </summary>
public partial class MainWindow : Window
{
    private readonly AppSettingsViewModel _appSettings;

    public MainWindow(TodayInfoViewModel todayInfo, AppSettingsViewModel appSettings)
    {
        // DataContext must be set before InitializeComponent() - see the
        // comment in ControlWindow's constructor for why.
        _appSettings = appSettings;
        DataContext = todayInfo;

        InitializeComponent();

        Panel.SizeChanged += (_, _) => UpdatePanelClip();

        _appSettings.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(AppSettingsViewModel.Left):
                    Left = _appSettings.Left;
                    break;
                case nameof(AppSettingsViewModel.Top):
                    Top = _appSettings.Top;
                    break;
                case nameof(AppSettingsViewModel.Scale):
                    RootScaleTransform.ScaleX = _appSettings.Scale;
                    RootScaleTransform.ScaleY = _appSettings.Scale;
                    break;
            }
        };
    }

    private void Window_OnLoaded(object sender, RoutedEventArgs e)
    {
        RootScaleTransform.ScaleX = _appSettings.Scale;
        RootScaleTransform.ScaleY = _appSettings.Scale;

        new WindowInteropHelper(this).EnsureHandle();

        bool attached = DesktopWallpaperHost.AttachToDesktop(this, clickThrough: true);
        if (!attached)
        {
            System.Diagnostics.Debug.WriteLine(
                "DesktopWallpaperHost: failed to locate WorkerW; widget will behave as a normal window.");
        }

        // Setting Left/Top before SizeToContent has resolved the window's
        // real (post-scale, post-content) size causes WPF to reposition it
        // once that size lands, throwing off the final on-screen position.
        // Deferring to after layout has settled keeps it exactly where set.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            Left = _appSettings.Left;
            Top = _appSettings.Top;
        }), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    // Border.CornerRadius only clips the border's own background/border
    // brush - a BlurEffect/DropShadowEffect on a child still renders past
    // that rounded edge and bleeds onto the real desktop in the corners.
    // A UIElement.Clip, unlike CornerRadius, clips the fully-rendered
    // (post-effect) output, so this is applied on the outer panel instead.
    private void UpdatePanelClip()
    {
        if (Panel.ActualWidth <= 0 || Panel.ActualHeight <= 0)
        {
            return;
        }

        Panel.Clip = new RectangleGeometry(new Rect(0, 0, Panel.ActualWidth, Panel.ActualHeight), 22, 22);
    }
}
