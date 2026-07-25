using Microsoft.Extensions.Caching.Memory;
using NepDate;
using Namaskar.Api.Models;
using Namaskar.Api.Services;

namespace Namaskar.Api.Endpoints;

public static class CalendarEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/calendar", GetCalendar)
           .RequireRateLimiting("default")
           .WithName("GetCalendar")
           .Produces<CalendarResponse>()
           .Produces(StatusCodes.Status500InternalServerError);
    }

    private static IResult GetCalendar(
        CalendarService calendarService,
        IMemoryCache cache)
    {
        try
        {
            var nst = NepaliDateService.GetNepalTime();
            var today = new NepaliDate(nst);
            var cacheKey = $"calendar:{today.Year}-{today.Month}";

            if (!cache.TryGetValue<CalendarResponse>(cacheKey, out var response) || response is null)
            {
                response = calendarService.BuildYear();
                cache.Set(cacheKey, response, TimeSpan.FromSeconds(response.CacheTtlSeconds));
            }

            return Results.Ok(response);
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
