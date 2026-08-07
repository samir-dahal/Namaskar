using System.Windows.Threading;
using Namaskar.Widget.Models;
using Namaskar.Widget.Services;

namespace Namaskar.Widget.ViewModels;

/// <summary>
/// Shared, bindable state for the widget's position/scale/language.
/// The control window edits it live; the widget observes it. Changes are
/// persisted to disk after a short debounce so dragging a slider doesn't
/// hit the filesystem on every tick.
/// </summary>
public sealed class AppSettingsViewModel : ViewModelBase
{
    private const double MinScale = 0.6;
    private const double MaxScale = 2.0;
    private const double MinBackgroundBlurRadius = 0;
    private const double MaxBackgroundBlurRadius = 30;
    private static readonly TimeSpan StartupGuardDuration = TimeSpan.FromMilliseconds(800);

    private readonly WidgetSettingsService _settingsService;
    private readonly DispatcherTimer _saveDebounceTimer;

    // Some combination of the WPF/WinForms interop in this app (a tray
    // NotifyIcon plus a reparented wallpaper window) occasionally causes a
    // spurious Slider-driven write during the very first layout pass,
    // overwriting the loaded position/scale with a bogus value. This
    // ignores writes for a brief window after startup - real user
    // interaction never happens that fast - rather than chasing the exact
    // WPF internals responsible.
    private bool _isStartupGuardActive = true;

    private double _left;
    private double _top;
    private double _scale;
    private WidgetLanguage _language;
    private WidgetBackgroundMode _backgroundMode;
    private double _backgroundBlurRadius;
    private string _cityName;
    private double? _latitude;
    private double? _longitude;

    public AppSettingsViewModel(WidgetSettingsService settingsService, WidgetSettings initial)
    {
        _settingsService = settingsService;
        _left = initial.Left;
        _top = initial.Top;
        _scale = initial.Scale;
        _language = initial.Language;
        _backgroundMode = initial.BackgroundMode;
        _backgroundBlurRadius = initial.BackgroundBlurRadius;
        _cityName = initial.CityName;
        _latitude = initial.Latitude;
        _longitude = initial.Longitude;

        _saveDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _saveDebounceTimer.Tick += (_, _) =>
        {
            _saveDebounceTimer.Stop();
            Save();
        };

        var startupGuardTimer = new DispatcherTimer { Interval = StartupGuardDuration };
        startupGuardTimer.Tick += (_, _) =>
        {
            startupGuardTimer.Stop();
            _isStartupGuardActive = false;
        };
        startupGuardTimer.Start();
    }

    public double Left
    {
        get => _left;
        set
        {
            if (_isStartupGuardActive)
            {
                return;
            }

            if (SetField(ref _left, value))
            {
                ScheduleSave();
            }
        }
    }

    public double Top
    {
        get => _top;
        set
        {
            if (_isStartupGuardActive)
            {
                return;
            }

            if (SetField(ref _top, value))
            {
                ScheduleSave();
            }
        }
    }

    public double Scale
    {
        get => _scale;
        set
        {
            if (_isStartupGuardActive)
            {
                return;
            }

            double clamped = Math.Clamp(value, MinScale, MaxScale);
            if (SetField(ref _scale, clamped))
            {
                ScheduleSave();
            }
        }
    }

    public WidgetLanguage Language
    {
        get => _language;
        set
        {
            if (SetField(ref _language, value))
            {
                ScheduleSave();
            }
        }
    }

    public WidgetBackgroundMode BackgroundMode
    {
        get => _backgroundMode;
        set
        {
            if (SetField(ref _backgroundMode, value))
            {
                ScheduleSave();
            }
        }
    }

    public double BackgroundBlurRadius
    {
        get => _backgroundBlurRadius;
        set
        {
            double clamped = Math.Clamp(value, MinBackgroundBlurRadius, MaxBackgroundBlurRadius);
            if (SetField(ref _backgroundBlurRadius, clamped))
            {
                ScheduleSave();
            }
        }
    }

    public string CityName
    {
        get => _cityName;
        set
        {
            if (SetField(ref _cityName, value))
            {
                ScheduleSave();
            }
        }
    }

    public double? Latitude
    {
        get => _latitude;
        set
        {
            if (SetField(ref _latitude, value))
            {
                ScheduleSave();
            }
        }
    }

    public double? Longitude
    {
        get => _longitude;
        set
        {
            if (SetField(ref _longitude, value))
            {
                ScheduleSave();
            }
        }
    }

    private void ScheduleSave()
    {
        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    public void Save()
    {
        _settingsService.Save(new WidgetSettings
        {
            Left = Left,
            Top = Top,
            Scale = Scale,
            Language = Language,
            BackgroundMode = BackgroundMode,
            BackgroundBlurRadius = BackgroundBlurRadius,
            CityName = CityName,
            Latitude = Latitude,
            Longitude = Longitude,
        });
    }
}
