import { useState, useEffect, useCallback, useRef } from 'react';
import { GlassCard } from '../../components/GlassCard';
import { BottomBar } from '../../components/BottomBar';
import { WeatherWidget } from '../../components/WeatherWidget';
import { SetupOverlay } from '../../components/SetupOverlay';
import { CalendarWidget } from '../../components/CalendarWidget';
import {
  userSettings,
  getSettings,
  dailyCache,
  isDailyFresh,
  type UserSettings,
  type DailyResponse,
  type CalendarResponse,
} from '../../utils/storage';
import { fetchDaily } from '../../utils/api';
import { loadCalendar } from '../../utils/calendar';
import { fetchWeather, type WeatherResult } from '../../utils/weather';
import { getGreeting } from '../../utils/greeting';

type AppState = 'loading' | 'setup' | 'ready' | 'refreshing';

export default function App() {
  const [appState, setAppState] = useState<AppState>('loading');
  const [settings, setSettings] = useState<UserSettings>(userSettings.fallback!);
  const [dailyData, setDailyData] = useState<DailyResponse | null>(null);
  const [weather, setWeather] = useState<WeatherResult | null>(null);
  const [isOffline, setIsOffline] = useState(false);
  const [bgReady, setBgReady] = useState(false);
  const [greeting] = useState(getGreeting);
  const [isCalendarOpen, setIsCalendarOpen] = useState(false);
  const [calendar, setCalendar] = useState<CalendarResponse | null>(null);
  const [hasCalendarFailed, setHasCalendarFailed] = useState(false);

  // Load for the holiday line, then again on open in case the month has changed
  useEffect(() => {
    setHasCalendarFailed(false);
    loadCalendar()
      .then(setCalendar)
      .catch(() => setHasCalendarFailed(true));
  }, [isCalendarOpen]);

  const closeCalendar = useCallback(() => setIsCalendarOpen(false), []);

  const latestPhoto = useRef('');

  // Preload background image and apply it to the document
  const applyBackground = useCallback((url: string) => {
    if (!url) return;
    latestPhoto.current = url;
    const img = new Image();
    img.onload = () => {
      if (latestPhoto.current !== url) return; // a newer photo was requested meanwhile
      document.documentElement.style.setProperty(
        '--bg-image',
        `url("${url.replace(/"/g, '%22')}")`,
      );
      setBgReady(true);
    };
    img.onerror = () => setBgReady(true); // still reveal even if image fails
    img.src = url;
  }, []);

  const doFetch = useCallback(async (s: UserSettings) => {
    try {
      const [data, w] = await Promise.allSettled([
        fetchDaily(),
        fetchWeather(s.latitude, s.longitude),
      ]);

      if (data.status === 'fulfilled') {
        const resolved = data.value;
        await dailyCache.setValue({ data: resolved, cachedAt: Date.now() });
        setDailyData(resolved);
        applyBackground(resolved.background.url);
        setIsOffline(false);
      } else {
        setIsOffline(true);
      }
      if (w.status === 'fulfilled') {
        setWeather(w.value);
      }
    } catch {
      setIsOffline(true);
    }
  }, [applyBackground]);

  // Boot sequence
  useEffect(() => {
    Promise.all([
      getSettings(),
      dailyCache.getValue(),
    ]).then(([s, cached]) => {
      setSettings(s);

      if (!s.isSetupComplete) {
        setAppState('setup');
        doFetch(s); // the photo and date preview sit behind setup
        return;
      }

      if (cached && isDailyFresh(cached)) {
        setDailyData(cached.data);
        applyBackground(cached.data.background.url);
        setAppState('ready');
        // Refresh weather in background
        fetchWeather(s.latitude, s.longitude)
          .then(setWeather)
          .catch(() => setIsOffline(true));
      } else {
        // Show stale data while fetching
        if (cached) {
          setDailyData(cached.data);
          applyBackground(cached.data.background.url);
        }
        setAppState('loading');
        doFetch(s).then(() => setAppState('ready'));
      }
    });
  }, [applyBackground, doFetch]);

  const handleRefresh = useCallback(async () => {
    setAppState('refreshing');
    await dailyCache.setValue(null);
    setBgReady(false);
    await doFetch(settings);
    setAppState('ready');
  }, [doFetch, settings]);

  const handleSetupComplete = useCallback((newSettings: UserSettings) => {
    setSettings(newSettings);
    setAppState('ready');
    setWeather(null); // the preview loaded weather for the default city
    fetchWeather(newSettings.latitude, newSettings.longitude)
      .then(setWeather)
      .catch(() => setIsOffline(true));
  }, []);

  const bg = dailyData?.background;
  const isSetup = appState === 'setup';
  const isLoading = appState === 'loading' || appState === 'refreshing';

  return (
    <>
      {/* Background fade — hides dark body until image loads */}
      <div
        className={`bg-fade${bgReady ? ' bg-fade--hidden' : ''}`}
        aria-hidden="true"
      />

      {/* Gradient overlay */}
      <div className="gradient-overlay" aria-hidden="true" />

      {/* Top-center greeting */}
      {!isSetup && (settings.name || appState === 'ready') && (
        <div className="top-center">
          <p className="greeting">
            {greeting}{settings.name ? <span className="greeting-name">, {settings.name}.</span> : '.'}
          </p>
        </div>
      )}

      {/* Top-right weather */}
      {!isSetup && settings.showWeather && weather && (
        <div className="top-bar">
          <WeatherWidget weather={weather} city={settings.city} isOffline={isOffline} />
        </div>
      )}

      {/* Bottom-left date display (Windows lock screen style) */}
      <div className="content-block">
        <GlassCard
          greeting=""
          name=""
          nepaliDate={dailyData?.nepali_date ?? null}
          gregorianDate={dailyData?.gregorian_date ?? null}
          events={dailyData?.events ?? []}
          holidayMonths={settings.showNextHoliday && calendar ? calendar.months : []}
          showTithi={settings.showTithi}
          dateLanguage={settings.dateLanguage}
          isLoading={isLoading}
        />
      </div>

      {/* Calendar widget — anchored above bottom-right buttons */}
      <CalendarWidget
        isOpen={isCalendarOpen}
        onClose={closeCalendar}
        calendar={calendar}
        hasFailed={hasCalendarFailed}
        language={settings.dateLanguage}
      />

      {/* Bottom bar — attribution left, buttons right */}
      {!isSetup && <BottomBar
        location={bg?.location ?? ''}
        photographer={bg?.photographer ?? ''}
        source={bg?.source ?? ''}
        sourceUrl={bg?.source_url ?? ''}
        isRefreshing={appState === 'refreshing'}
        isOffline={isOffline}
        onRefresh={handleRefresh}
        isCalendarOpen={isCalendarOpen}
        onCalendarToggle={() => setIsCalendarOpen(o => !o)}
      />}

      {/* First-run setup */}
      {isSetup && (
        <SetupOverlay
          settings={settings}
          onLanguageChange={(dateLanguage) => setSettings((s) => ({ ...s, dateLanguage }))}
          onComplete={handleSetupComplete}
        />
      )}
    </>
  );
}
