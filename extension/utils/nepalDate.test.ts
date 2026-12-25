import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  findNextHoliday,
  findTodayInCalendar,
  formatNumber,
  getNepalToday,
  getNextNepalMidnight,
} from './nepalDate.ts';
import type { CalendarMonth } from './storage';

const month = (m: number, days: number, en_start: string): CalendarMonth => ({
  y: 2083, m, days, en_start, n: '', nn: '', start: 0, events: {},
});

// Cached in Mangsir, so today's month (Poush) is no longer first
const months = [month(8, 29, '2026-11-17'), month(9, 30, '2026-12-16'), month(10, 29, '2027-01-15')];
const at = (iso: string) => findTodayInCalendar(months, getNepalToday(Date.parse(iso)));

test('finds the current month in a calendar cached last month', () => {
  assert.deepEqual(at('2026-12-25T05:00:00Z'), { monthIdx: 1, day: 10 });
});

test('changes month at midnight in Nepal, not UTC', () => {
  assert.deepEqual(at('2026-12-15T18:14:59Z'), { monthIdx: 0, day: 29 });
  assert.deepEqual(at('2026-12-15T18:15:00Z'), { monthIdx: 1, day: 1 });
});

test('returns null when the calendar does not cover today', () => {
  assert.equal(at('2026-11-01T00:00:00Z'), null);
  assert.equal(at('2027-03-01T00:00:00Z'), null);
});

test('finds the next public holiday after today, across months', () => {
  const holiday = { en: 'Maghe Sankranti', ne: 'माघे संक्रान्ति', pub: true, type: 'religious' };
  const observance = { ...holiday, en: 'Observance', pub: false };
  const withEvents = structuredClone(months);
  withEvents[1].events = { 10: [holiday], 12: [observance] };
  withEvents[2].events = { 1: [observance, holiday] };

  const today = getNepalToday(Date.parse('2026-12-25T05:00:00Z')); // Poush 10
  assert.deepEqual(findNextHoliday(withEvents, today), { event: holiday, daysAway: 21 });
  assert.equal(findNextHoliday(months, today), null);
});

test('schedules the next midnight in Nepal', () => {
  const now = Date.parse('2026-12-25T05:00:00Z');
  assert.equal(new Date(getNextNepalMidnight(now)).toISOString(), '2026-12-25T18:15:00.000Z');
});

test('writes numbers in the chosen language', () => {
  assert.equal(formatNumber(2083, 'en'), '2083');
  assert.equal(formatNumber(2083, 'ne'), '२०८३');
});
