import { fetchCalendar } from './api';
import { findTodayInCalendar } from './nepalDate';
import { calendarCache, type CalendarCache, type CalendarResponse } from './storage';

// The API always starts at the current month, so refetch once that month has passed
function isCalendarFresh({ data, cachedAt }: CalendarCache): boolean {
  const withinTtl = Date.now() - cachedAt < data.cache_ttl_seconds * 1000;
  return withinTtl && findTodayInCalendar(data.months)?.monthIdx === 0;
}

/** Loads the calendar, using an older cached copy when the API can't be reached. */
export async function loadCalendar(): Promise<CalendarResponse> {
  const cached = await calendarCache.getValue();
  if (cached && isCalendarFresh(cached)) return cached.data;

  try {
    const data = await fetchCalendar();
    await calendarCache.setValue({ data, cachedAt: Date.now() });
    return data;
  } catch (error) {
    if (cached) return cached.data;
    throw error;
  }
}
