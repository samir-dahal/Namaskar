import { fetchDaily } from '../utils/api';
import { loadCalendar } from '../utils/calendar';
import { findTodayInCalendar, formatNumber, getNextNepalMidnight } from '../utils/nepalDate';
import { calendarCache, dailyCache, getSettings, userSettings } from '../utils/storage';

const REFRESH_ALARM = 'hourlyRefresh';
const MIDNIGHT_ALARM = 'nepalMidnight';
const BADGE_COLOR = '#b3202c';

export default defineBackground(() => {
  browser.runtime.onInstalled.addListener(start);
  browser.runtime.onStartup.addListener(start);

  browser.alarms.onAlarm.addListener((alarm) => {
    if (alarm.name === REFRESH_ALARM || alarm.name === MIDNIGHT_ALARM) refresh();
  });

  userSettings.watch(updateBadge);
  calendarCache.watch(updateBadge);
});

function start(): void {
  browser.alarms.create(REFRESH_ALARM, { periodInMinutes: 60 });
  browser.alarms.create(MIDNIGHT_ALARM, {
    when: getNextNepalMidnight(),
    periodInMinutes: 24 * 60,
  });
  refresh();
}

async function refresh(): Promise<void> {
  // Failures are fine here: the new tab page fetches again when it opens
  await Promise.allSettled([
    fetchDaily().then((data) => dailyCache.setValue({ data, cachedAt: Date.now() })),
    loadCalendar(),
  ]);
  await updateBadge();
}

/** Shows today's Nepali day on the toolbar icon. */
async function updateBadge(): Promise<void> {
  // Firefox builds use Manifest V2, which names this API browserAction
  const action = browser.action ?? browser.browserAction;
  const [settings, cached] = await Promise.all([getSettings(), calendarCache.getValue()]);
  const today = cached && findTodayInCalendar(cached.data.months);

  if (!settings.showBadge || !today) {
    await action.setBadgeText({ text: '' });
    return;
  }

  await action.setBadgeBackgroundColor({ color: BADGE_COLOR });
  await action.setBadgeTextColor?.({ color: '#ffffff' });
  await action.setBadgeText({ text: formatNumber(today.day, settings.dateLanguage) });
}
