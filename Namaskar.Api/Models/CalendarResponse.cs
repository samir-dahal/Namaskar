namespace Namaskar.Api.Models;

public class CalendarResponse
{
    public string GeneratedAt { get; set; } = string.Empty;
    public int CacheTtlSeconds { get; set; }
    public List<CalendarMonthDto> Months { get; set; } = [];
}

public class CalendarMonthDto
{
    public int Y { get; set; }
    public int M { get; set; }
    public string N { get; set; } = string.Empty;
    public string Nn { get; set; } = string.Empty;
    public int Days { get; set; }
    public int Start { get; set; }
    public string EnStart { get; set; } = string.Empty;
    public Dictionary<string, List<CalendarEventDto>> Events { get; set; } = [];
}

public class CalendarEventDto
{
    public string En { get; set; } = string.Empty;
    public string Ne { get; set; } = string.Empty;
    public bool Pub { get; set; }
    public string Type { get; set; } = string.Empty;
}
