using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NepDate;
using Namaskar.Widget.Helpers;
using Namaskar.Widget.Models;
using Namaskar.Widget.Services;

namespace Namaskar.Widget.ViewModels;

/// <summary>
/// Holds today's Nepali/Gregorian date, a compact month-at-a-glance grid,
/// and a rolling 5-entry "next upcoming events" list (skipping event-less
/// days), plus the daily background photo. Everything here is read-only
/// display data - the widget itself is click-through.
/// </summary>
public sealed class TodayInfoViewModel : ViewModelBase
{
    private const int MaxUpcomingEvents = 5;
    private const int MaxUpcomingScanDays = 60;
    private const int EventTextMaxLength = 30;
    private const int CityNameMaxLength = 16;
    private static readonly TimeSpan SafetyCheckInterval = TimeSpan.FromSeconds(60);

    private static readonly string[] NepaliWeekdayHeaders = { "आ", "सो", "मं", "बु", "बि", "शु", "श" };
    private static readonly string[] EnglishWeekdayHeaders = { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };

    private static readonly TimeSpan WeatherRefreshInterval = TimeSpan.FromMinutes(20);

    private readonly AppSettingsViewModel _appSettings;
    private readonly BackgroundImageService _backgroundImageService = new();
    private readonly WeatherService _weatherService = new();
    private WeatherReading? _lastWeatherReading;
    private readonly DispatcherTimer _midnightTimer;
    private readonly DispatcherTimer _safetyTimer;
    private readonly DispatcherTimer _weatherTimer;

    private NepaliDate _today;

    private string _bigDayNumber = string.Empty;
    private string _weekdayLine = string.Empty;
    private string _monthYearLine = string.Empty;
    private string _secondaryDateText = string.Empty;
    private string _summaryLine = string.Empty;
    private bool _isPublicHoliday;
    private string _holidayBadgeText = string.Empty;
    private ImageSource? _backgroundImage;
    private string _weatherText = string.Empty;
    private bool _hasWeather;

    public TodayInfoViewModel(AppSettingsViewModel appSettings)
    {
        _appSettings = appSettings;
        _appSettings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppSettingsViewModel.Language))
            {
                Render();
                BuildMiniCalendar();
            }
            else if (e.PropertyName is nameof(AppSettingsViewModel.Latitude) or nameof(AppSettingsViewModel.Longitude))
            {
                _ = LoadWeatherAsync();
            }
            else if (e.PropertyName == nameof(AppSettingsViewModel.CityName))
            {
                RenderWeatherText();
            }
            else if (e.PropertyName == nameof(AppSettingsViewModel.BackgroundMode))
            {
                OnPropertyChanged(nameof(UseDailyBackgroundImage));
            }
            else if (e.PropertyName == nameof(AppSettingsViewModel.BackgroundBlurRadius))
            {
                OnPropertyChanged(nameof(BackgroundBlurRadius));
            }
        };

        MiniCalendarWeekdayHeaders = _appSettings.Language == WidgetLanguage.English
            ? EnglishWeekdayHeaders
            : NepaliWeekdayHeaders;

        MiniCalendarCells = new ObservableCollection<MiniCalendarCell>();
        UpcomingEvents = new ObservableCollection<UpcomingEventItem>();

        _midnightTimer = new DispatcherTimer();
        _midnightTimer.Tick += (_, _) => Refresh();

        _safetyTimer = new DispatcherTimer { Interval = SafetyCheckInterval };
        _safetyTimer.Tick += (_, _) =>
        {
            if (NepaliDate.Today != _today)
            {
                Refresh();
            }
        };
        _safetyTimer.Start();

        _weatherTimer = new DispatcherTimer { Interval = WeatherRefreshInterval };
        _weatherTimer.Tick += (_, _) => _ = LoadWeatherAsync();
        _weatherTimer.Start();

        Refresh();
        _ = LoadBackgroundImageAsync();
        _ = LoadWeatherAsync();
    }

    public string BigDayNumber
    {
        get => _bigDayNumber;
        private set => SetField(ref _bigDayNumber, value);
    }

    public string WeekdayLine
    {
        get => _weekdayLine;
        private set => SetField(ref _weekdayLine, value);
    }

    public string MonthYearLine
    {
        get => _monthYearLine;
        private set => SetField(ref _monthYearLine, value);
    }

    public string WeatherText
    {
        get => _weatherText;
        private set => SetField(ref _weatherText, value);
    }

    public bool HasWeather
    {
        get => _hasWeather;
        private set => SetField(ref _hasWeather, value);
    }

    public string SecondaryDateText
    {
        get => _secondaryDateText;
        private set => SetField(ref _secondaryDateText, value);
    }

    public string SummaryLine
    {
        get => _summaryLine;
        private set => SetField(ref _summaryLine, value);
    }

    public bool IsPublicHoliday
    {
        get => _isPublicHoliday;
        private set => SetField(ref _isPublicHoliday, value);
    }

    public string HolidayBadgeText
    {
        get => _holidayBadgeText;
        private set => SetField(ref _holidayBadgeText, value);
    }

    public ImageSource? BackgroundImage
    {
        get => _backgroundImage;
        private set => SetField(ref _backgroundImage, value);
    }

    public bool UseDailyBackgroundImage => _appSettings.BackgroundMode == WidgetBackgroundMode.DailyImage;

    public double BackgroundBlurRadius => _appSettings.BackgroundBlurRadius;

    public string[] MiniCalendarWeekdayHeaders { get; private set; }

    public ObservableCollection<MiniCalendarCell> MiniCalendarCells { get; }

    public ObservableCollection<UpcomingEventItem> UpcomingEvents { get; }

    public bool HasUpcomingEvents => UpcomingEvents.Count > 0;

    private async Task LoadBackgroundImageAsync()
    {
        string? path = await _backgroundImageService.GetImagePathAsync();
        if (path is null)
        {
            return;
        }

        try
        {
            byte[] bytes = await File.ReadAllBytesAsync(path);
            var bitmap = new BitmapImage();
            using var stream = new MemoryStream(bytes);
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            BackgroundImage = bitmap;
        }
        catch (IOException)
        {
        }
    }

    private async Task LoadWeatherAsync()
    {
        if (_appSettings.Latitude is not double lat || _appSettings.Longitude is not double lon)
        {
            HasWeather = false;
            return;
        }

        var reading = await _weatherService.GetCurrentWeatherAsync(lat, lon);
        if (reading is null)
        {
            return; // keep showing the last known reading rather than blanking out on a transient failure
        }

        _lastWeatherReading = reading;
        RenderWeatherText();
    }

    // Re-formats the cached reading with the current city name, without
    // re-fetching - editing the city label shouldn't need a fresh API call.
    private void RenderWeatherText()
    {
        if (_lastWeatherReading is null)
        {
            return;
        }

        string icon = WeatherIcons.GetGlyph(_lastWeatherReading.WeatherCode, _lastWeatherReading.IsDay);
        string temp = $"{Math.Round(_lastWeatherReading.TemperatureCelsius)}°C";
        string cityName = Truncate(_appSettings.CityName.Trim(), CityNameMaxLength);
        string city = string.IsNullOrWhiteSpace(cityName) ? string.Empty : $"{cityName}, ";
        WeatherText = $"{icon} {city}{temp}";
        HasWeather = true;
    }

    private void Refresh()
    {
        _today = NepaliDate.Today;
        Render();
        BuildMiniCalendar();
        BuildUpcomingEvents();
        ScheduleMidnightRefresh();
        _ = LoadBackgroundImageAsync();
    }

    private void Render()
    {
        bool isEnglish = _appSettings.Language == WidgetLanguage.English;

        // "<Weekday>, <Month> <Day>, <Year>" - split it into three pieces:
        // a big standalone day number, a weekday line, and a month+year
        // line, rather than hand-formatting any of the tokens ourselves.
        string longDate = isEnglish
            ? _today.ToLongDateString(leadingZeros: false, displayDayName: true, displayYear: true)
            : _today.ToLongDateUnicodeString(leadingZeros: false, displayDayName: true, displayYear: true);
        var segments = longDate.Split(", ");
        string weekday = segments.Length >= 1 ? segments[0] : string.Empty;
        string monthDay = segments.Length >= 2 ? segments[1] : string.Empty;
        string year = segments.Length >= 3 ? segments[2] : string.Empty;
        string month = monthDay.Contains(' ') ? monthDay[..monthDay.LastIndexOf(' ')] : monthDay;
        string dayOnly = monthDay.Contains(' ') ? monthDay[(monthDay.LastIndexOf(' ') + 1)..] : monthDay;

        BigDayNumber = dayOnly;
        WeekdayLine = weekday;
        MonthYearLine = $"{month} {year}";

        SecondaryDateText = _today.EnglishDate.ToString("d MMMM yyyy");

        IsPublicHoliday = _today.IsPublicHoliday;
        HolidayBadgeText = isEnglish ? "Public Holiday" : "सार्वजनिक बिदा";

        string tithi = isEnglish ? _today.TithiEn : _today.TithiNp;
        string? firstEvent = _today.EventsNp.Length > 0 ? SelectLanguage(0, isEnglish) : null;
        SummaryLine = tithi; //only show tithi for now
        //SummaryLine = firstEvent is null ? tithi : $"{tithi}, {firstEvent}";

        MiniCalendarWeekdayHeaders = isEnglish ? EnglishWeekdayHeaders : NepaliWeekdayHeaders;
        OnPropertyChanged(nameof(MiniCalendarWeekdayHeaders));

        // Event/date-label text in the upcoming list is also language-dependent.
        BuildUpcomingEvents();
    }

    private string SelectLanguage(int eventIndex, bool isEnglish) =>
        isEnglish ? _today.EventsEn[eventIndex] : _today.EventsNp[eventIndex];

    private void BuildMiniCalendar()
    {
        bool isEnglish = _appSettings.Language == WidgetLanguage.English;
        var monthStart = new NepaliDate(_today.Year, _today.Month, 1);
        int leadingBlanks = (int)monthStart.DayOfWeek;
        int daysInMonth = monthStart.MonthEndDay;

        var prevMonth = monthStart.AddDays(-1);
        int prevMonthLastDay = prevMonth.Day;

        var cells = new List<MiniCalendarCell>();

        for (int i = 0; i < leadingBlanks; i++)
        {
            int dimmedDay = prevMonthLastDay - (leadingBlanks - 1 - i);
            cells.Add(new MiniCalendarCell
            {
                Text = FormatDayNumber(prevMonth.Year, prevMonth.Month, dimmedDay, isEnglish),
                IsDimmed = true,
            });
        }

        for (int day = 1; day <= daysInMonth; day++)
        {
            var date = new NepaliDate(_today.Year, _today.Month, day);
            cells.Add(new MiniCalendarCell
            {
                Text = FormatDayNumber(_today.Year, _today.Month, day, isEnglish),
                IsToday = day == _today.Day,
            });
        }

        // Pad the final week out with the next month's leading days, dimmed
        // the same way the previous month's trailing days are above.
        int trailingBlanks = (7 - cells.Count % 7) % 7;
        var nextMonthStart = monthStart.AddDays(daysInMonth);
        for (int i = 0; i < trailingBlanks; i++)
        {
            var date = nextMonthStart.AddDays(i);
            cells.Add(new MiniCalendarCell
            {
                Text = FormatDayNumber(date.Year, date.Month, date.Day, isEnglish),
                IsDimmed = true,
            });
        }

        MiniCalendarCells.Clear();
        foreach (var cell in cells)
        {
            MiniCalendarCells.Add(cell);
        }
    }

    private static string FormatDayNumber(int year, int month, int day, bool isEnglish)
    {
        if (isEnglish)
        {
            return day.ToString();
        }

        var date = new NepaliDate(year, month, day);
        // ToUnicodeString(DateFormats...) renders the month as a NUMBER, not
        // its name (that's what DateFormats does for both ToString and
        // ToUnicodeString). ToLongDateUnicodeString is the one that spells
        // out the month name; with day-name and year both off it reduces to
        // "<MonthName> <Day>", and we just want the day token.
        string monthDay = date.ToLongDateUnicodeString(leadingZeros: false, displayDayName: false, displayYear: false);
        return monthDay.Split(' ')[^1];
    }

    private void BuildUpcomingEvents()
    {
        bool isEnglish = _appSettings.Language == WidgetLanguage.English;
        var items = new List<UpcomingEventItem>();

        var cursor = _today;
        int offset = 0;
        while (items.Count < MaxUpcomingEvents && offset < MaxUpcomingScanDays)
        {
            if (cursor.EventsNp.Length > 0)
            {
                string eventText = Truncate(isEnglish ? cursor.EventsEn[0] : cursor.EventsNp[0], EventTextMaxLength);
                items.Add(new UpcomingEventItem
                {
                    DateLabel = FormatMonthDayLabel(cursor, isEnglish),
                    EventText = eventText,
                    RelativeLabel = FormatRelativeLabel(offset, isEnglish),
                    IsPublicHoliday = cursor.IsPublicHoliday,
                });
            }

            cursor = cursor.AddDays(1);
            offset++;
        }

        UpcomingEvents.Clear();
        foreach (var item in items)
        {
            UpcomingEvents.Add(item);
        }

        OnPropertyChanged(nameof(HasUpcomingEvents));
    }

    private static string FormatMonthDayLabel(NepaliDate date, bool isEnglish)
    {
        if (isEnglish)
        {
            return date.ToString("MMMM d");
        }

        return date.ToLongDateUnicodeString(leadingZeros: false, displayDayName: false, displayYear: false);
    }

    private static string FormatRelativeLabel(int offsetDays, bool isEnglish)
    {
        if (offsetDays == 0)
        {
            return isEnglish ? "Today" : "आज";
        }

        if (offsetDays == 1)
        {
            return isEnglish ? "Tomorrow" : "भोली";
        }

        return isEnglish ? $"in {offsetDays} days" : $"{DevanagariNumerals.Convert(offsetDays)} दिन पछी";
    }

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..(maxLength - 1)] + "…";

    private void ScheduleMidnightRefresh()
    {
        var now = DateTime.Now;
        var nextMidnight = now.Date.AddDays(1);
        _midnightTimer.Stop();
        _midnightTimer.Interval = nextMidnight - now;
        _midnightTimer.Start();
    }
}
