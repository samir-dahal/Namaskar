import type { CalendarEvent, CalendarMonth } from './storage';

const NEPAL_OFFSET_MS = (5 * 60 + 45) * 60_000;
const DAY_MS = 24 * 60 * 60 * 1000;

/** Today's Gregorian date in Nepal, as midnight-UTC milliseconds. */
export function getNepalToday(now: number = Date.now()): number {
  return Math.floor((now + NEPAL_OFFSET_MS) / DAY_MS) * DAY_MS;
}

/**
 * Finds today's position in the calendar from each month's Gregorian start date.
 * Returns null when the months don't cover today.
 */
export function findTodayInCalendar(
  months: CalendarMonth[],
  today: number = getNepalToday(),
): { monthIdx: number; day: number } | null {
  for (const [monthIdx, month] of months.entries()) {
    const dayOffset = (today - Date.parse(month.en_start)) / DAY_MS;
    if (dayOffset >= 0 && dayOffset < month.days) {
      return { monthIdx, day: dayOffset + 1 };
    }
  }
  return null;
}

/** The first public holiday after today, or null when none is listed. */
export function findNextHoliday(
  months: CalendarMonth[],
  today: number = getNepalToday(),
): { event: CalendarEvent; daysAway: number } | null {
  for (const month of months) {
    const monthOffset = (Date.parse(month.en_start) - today) / DAY_MS;
    for (let day = 1; day <= month.days; day++) {
      const daysAway = monthOffset + day - 1;
      const event = month.events[String(day)]?.find((e) => e.pub);
      if (daysAway > 0 && event) return { event, daysAway };
    }
  }
  return null;
}

/** Milliseconds timestamp of the next midnight in Nepal. */
export function getNextNepalMidnight(now: number = Date.now()): number {
  return getNepalToday(now) + DAY_MS - NEPAL_OFFSET_MS;
}

/** Writes a number in the digits of the chosen language. */
export function formatNumber(value: number, language: 'en' | 'ne'): string {
  if (language === 'en') return String(value);
  return String(value).replace(/\d/g, (digit) => '०१२३४५६७८९'[Number(digit)]);
}
