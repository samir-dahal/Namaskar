import { useState, useEffect, useRef } from 'react';
import {
  calendarCache,
  type CalendarResponse,
  type CalendarEvent,
} from '../utils/storage';
import { fetchCalendar } from '../utils/api';

const DOW_NE = ['आइ', 'सो', 'मं', 'बु', 'बि', 'शु', 'श'];
const EN_MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const TOTAL_CELLS = 42; // 6 rows × 7 cols — always fixed

interface Props {
  isOpen: boolean;
  onClose: () => void;
  todayYear: number;
  todayMonth: number;
  todayDay: number;
}

// Parse en_start via UTC to avoid timezone-offset bugs
function getEnDate(enStart: string, bsDay: number): { day: number; month: string; isMonthStart: boolean } {
  const [y, m, d] = enStart.split('-').map(Number);
  const utc = new Date(Date.UTC(y, m - 1, d + bsDay - 1));
  const day = utc.getUTCDate();
  const isMonthStart = day === 1;
  return { day, month: EN_MONTHS[utc.getUTCMonth()], isMonthStart };
}

export function CalendarWidget({ isOpen, onClose, todayYear, todayMonth, todayDay }: Props) {
  const [data, setData] = useState<CalendarResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [monthIdx, setMonthIdx] = useState(0);
  const [selectedDay, setSelectedDay] = useState<number | null>(null);
  const ref = useRef<HTMLDivElement>(null);

  // Fetch calendar on first open
  useEffect(() => {
    if (!isOpen || data) return;

    (async () => {
      setLoading(true);
      try {
        const cached = await calendarCache.getValue();
        if (cached) {
          const ttlMs = cached.data.cache_ttl_seconds * 1000;
          if (Date.now() - cached.cachedAt < ttlMs) {
            setData(cached.data);
            setLoading(false);
            return;
          }
        }
        const fresh = await fetchCalendar();
        await calendarCache.setValue({ data: fresh, cachedAt: Date.now() });
        setData(fresh);
      } catch {
        // silently fail — widget stays empty
      } finally {
        setLoading(false);
      }
    })();
  }, [isOpen, data]);

  // Reset to current month when re-opened
  useEffect(() => {
    if (isOpen) {
      setMonthIdx(0);
      setSelectedDay(null);
    }
  }, [isOpen]);

  // Close on outside click
  useEffect(() => {
    if (!isOpen) return;
    const handler = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) onClose();
    };
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, [isOpen, onClose]);

  const month = data?.months[monthIdx];
  const selectedEvents: CalendarEvent[] = month && selectedDay
    ? (month.events[String(selectedDay)] ?? [])
    : [];

  const handleDayClick = (day: number) => {
    if (!month) return;
    const hasEvents = !!month.events[String(day)];
    if (!hasEvents) { setSelectedDay(null); return; }
    setSelectedDay(prev => prev === day ? null : day);
  };

  const goTo = (delta: number) => {
    setMonthIdx(i => i + delta);
    setSelectedDay(null);
  };

  const canPrev = monthIdx > 0;
  const canNext = data ? monthIdx < data.months.length - 1 : false;

  // Always 42 cells: leading empties + days + trailing empties
  const cells = month
    ? [
        ...Array.from({ length: month.start }, (_, i) => ({ type: 'empty' as const, key: `e${i}` })),
        ...Array.from({ length: month.days }, (_, i) => ({ type: 'day' as const, day: i + 1, key: `d${i + 1}` })),
        ...Array.from({ length: Math.max(0, TOTAL_CELLS - month.start - month.days) }, (_, i) => ({ type: 'empty' as const, key: `t${i}` })),
      ]
    : [];

  return (
    <div
      ref={ref}
      className={`calendar-widget${isOpen ? ' calendar-widget--open' : ''}`}
      aria-hidden={!isOpen}
    >
      {loading && (
        <div className="cal-loading">
          <div className="skeleton cal-skeleton-header" />
          <div className="cal-skeleton-grid">
            {Array.from({ length: TOTAL_CELLS }, (_, i) => (
              <div key={i} className="skeleton cal-skeleton-cell" />
            ))}
          </div>
        </div>
      )}

      {!loading && month && (
        <>
          {/* Header */}
          <div className="cal-header">
            <button
              className="cal-nav-btn"
              onClick={() => goTo(-1)}
              disabled={!canPrev}
              aria-label="Previous month"
            >
              ‹
            </button>
            <div className="cal-title">
              <span className="cal-month-name">{month.nn}</span>
              <span className="cal-year">{month.y}</span>
            </div>
            <button
              className="cal-nav-btn"
              onClick={() => goTo(1)}
              disabled={!canNext}
              aria-label="Next month"
            >
              ›
            </button>
          </div>

          {/* Grid — always 6 rows */}
          <div className="cal-grid">
            {DOW_NE.map(d => (
              <div key={d} className="cal-dow">{d}</div>
            ))}
            {cells.map(cell => {
              if (cell.type === 'empty') return <div key={cell.key} className="cal-day cal-day--empty" />;
              const { day } = cell;
              const isToday = month.y === todayYear && month.m === todayMonth && day === todayDay;
              const hasEvents = !!month.events[String(day)];
              const isSelected = selectedDay === day;
              const { day: enDay, month: enMonth, isMonthStart } = getEnDate(month.en_start, day);
              return (
                <button
                  key={cell.key}
                  className={[
                    'cal-day',
                    isToday ? 'cal-day--today' : '',
                    hasEvents ? 'cal-day--has-events' : '',
                    isSelected ? 'cal-day--selected' : '',
                  ].filter(Boolean).join(' ')}
                  onClick={() => handleDayClick(day)}
                  aria-pressed={isSelected}
                >
                  <span className="cal-day-bs">{day}</span>
                  <span className={`cal-day-en${isMonthStart ? ' cal-day-en--new-month' : ''}`}>
                    {isMonthStart ? `${enDay} ${enMonth}` : enDay}
                  </span>
                  {hasEvents && <span className="cal-event-dot" aria-hidden="true" />}
                </button>
              );
            })}
          </div>

          {/* Event panel — fixed max-height with scroll */}
          <div className={`cal-events-panel${selectedEvents.length > 0 ? ' cal-events-panel--open' : ''}`}>
            {selectedEvents.map((e, i) => (
              <div key={i} className="cal-event-row">
                {e.type === 'national' && <span className="cal-event-badge">🇳🇵</span>}
                <div className="cal-event-names">
                  <span className="cal-event-ne">{e.ne}</span>
                  <span className="cal-event-en">{e.en}</span>
                </div>
              </div>
            ))}
          </div>
        </>
      )}
    </div>
  );
}
