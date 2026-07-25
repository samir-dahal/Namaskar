using NepDate;
using Namaskar.Api.Models;

namespace Namaskar.Api.Services;

public class CalendarService
{
    private static readonly string[] MonthNepali =
        ["", "बैशाख", "जेठ", "असार", "साउन", "भदौ", "असोज", "कार्तिक", "मंसिर", "पुस", "माघ", "फागुन", "चैत"];

    private static readonly HashSet<string> NationalKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "Republic", "Constitution", "Democracy", "National", "Prithvi", "Martyr",
        "Revolution", "Unification", "Loktantra", "Janajati", "Dalit", "Minority"
    };

    public CalendarResponse BuildYear()
    {
        var nst = NepaliDateService.GetNepalTime();
        var today = new NepaliDate(nst);

        var months = new List<CalendarMonthDto>(13);
        var cursor = new NepaliDate(today.Year, today.Month, 1);

        for (int i = 0; i < 13; i++)
        {
            months.Add(BuildMonth(cursor.Year, cursor.Month));
            cursor = cursor.AddMonths(1);
        }

        // Cache until Baishakh 1 of the next BS year (calendar data is fixed per BS year)
        var nextYearStart = new NepaliDate(today.Year + 1, 1, 1).EnglishDate;
        var ttl = (int)(nextYearStart.Date - nst.Date).TotalSeconds;
        ttl = Math.Max(ttl, 86400); // minimum 1 day

        return new CalendarResponse
        {
            GeneratedAt = DateTimeOffset.UtcNow
                .ToOffset(TimeSpan.FromHours(5) + TimeSpan.FromMinutes(45))
                .ToString("o"),
            CacheTtlSeconds = ttl,
            Months = months,
        };
    }

    private static CalendarMonthDto BuildMonth(int year, int month)
    {
        var firstDay = new NepaliDate(year, month, 1);
        var daysInMonth = firstDay.MonthEndDay;
        var events = new Dictionary<string, List<CalendarEventDto>>();

        for (int day = 1; day <= daysInMonth; day++)
        {
            var cal = new NepaliDate(year, month, day).GetCalendarInfo();
            var dayEvents = cal.EventsEn
                .Zip(cal.EventsNp, (en, ne) => new CalendarEventDto
                {
                    En = en,
                    Ne = ne,
                    Pub = cal.IsPublicHoliday,
                    Type = ClassifyEvent(en),
                })
                .ToList();

            if (dayEvents.Count > 0)
                events[day.ToString()] = dayEvents;
        }

        return new CalendarMonthDto
        {
            Y = year,
            M = month,
            N = firstDay.MonthName.ToString(),
            Nn = MonthNepali[month],
            Days = daysInMonth,
            Start = (int)firstDay.DayOfWeek,
            EnStart = firstDay.EnglishDate.ToString("yyyy-MM-dd"),
            Events = events,
        };
    }

    private static string ClassifyEvent(string nameEn)
    {
        foreach (var kw in NationalKeywords)
            if (nameEn.Contains(kw, StringComparison.OrdinalIgnoreCase))
                return "national";
        return "religious";
    }
}
