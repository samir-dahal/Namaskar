import { useState, useEffect, useRef } from 'react';
import type { CalendarMonth, CalendarResponse, UserSettings } from '../utils/storage';
import { findTodayInCalendar, formatNumber } from '../utils/nepalDate';

const TOTAL_CELLS = 42; // 6 rows × 7 cols, so the panel never changes height
const SATURDAY = 6;

const TEXT = {
  en: {
    locale: 'en-US',
    weekdays: ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'],
    calendar: 'Nepali calendar',
    today: 'Today',
    previous: 'Previous month',
    next: 'Next month',
    holiday: 'Public holiday',
    holidays: 'Public holidays this month',
    noHolidays: 'No public holidays listed for this month.',
    noEvents: 'No events on this day.',
    failed: "The calendar couldn't load. Check your connection, then open it again.",
  },
  ne: {
    locale: 'ne-NP',
    weekdays: ['आइत', 'सोम', 'मंगल', 'बुध', 'बिही', 'शुक्र', 'शनि'],
    calendar: 'नेपाली पात्रो',
    today: 'आज',
    previous: 'अघिल्लो महिना',
    next: 'अर्को महिना',
    holiday: 'सार्वजनिक बिदा',
    holidays: 'यस महिनाका सार्वजनिक बिदा',
    noHolidays: 'यस महिनाको सार्वजनिक बिदा सूचीमा छैन।',
    noEvents: 'यस दिन कुनै कार्यक्रम छैन।',
    failed: 'पात्रो लोड भएन। इन्टरनेट जाँचेर फेरि खोल्नुहोस्।',
  },
} as const;

interface Props {
  isOpen: boolean;
  onClose: () => void;
  calendar: CalendarResponse | null;
  hasFailed: boolean;
  language: UserSettings['dateLanguage'];
}

// Kept in UTC so the user's own timezone can't shift the day
function getEnglishDate(month: CalendarMonth, day: number): Date {
  const date = new Date(`${month.en_start}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + day - 1);
  return date;
}

function isPublicHoliday(month: CalendarMonth, day: number): boolean {
  return month.events[String(day)]?.some((event) => event.pub) ?? false;
}

export function CalendarWidget({ isOpen, onClose, calendar, hasFailed, language }: Props) {
  const [monthIdx, setMonthIdx] = useState(0);
  const [selectedDay, setSelectedDay] = useState<number | null>(null);
  const ref = useRef<HTMLDivElement>(null);

  const text = TEXT[language];
  const today = calendar ? findTodayInCalendar(calendar.months) : null;
  const month = calendar?.months[monthIdx];

  const showToday = () => {
    setMonthIdx(today?.monthIdx ?? 0);
    setSelectedDay(today?.day ?? null);
  };

  useEffect(() => {
    if (isOpen) showToday();
  }, [isOpen, calendar]);

  // Close on Escape or a click outside
  useEffect(() => {
    if (!isOpen) return;
    const handlePointer = (e: MouseEvent) => {
      const target = e.target as Element;
      // The toggle button closes the panel itself
      if (ref.current?.contains(target) || target.closest('[data-calendar-toggle]')) return;
      onClose();
    };
    const handleKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    document.addEventListener('mousedown', handlePointer);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handlePointer);
      document.removeEventListener('keydown', handleKey);
    };
  }, [isOpen, onClose]);

  const goTo = (delta: number) => {
    setMonthIdx((idx) => idx + delta);
    setSelectedDay(null);
  };

  return (
    <div
      ref={ref}
      className={`calendar-widget${isOpen ? ' calendar-widget--open' : ''}`}
      role="dialog"
      aria-label={text.calendar}
      lang={language}
      inert={!isOpen}
    >
      {!month && (hasFailed ? (
        <p className="cal-message" role="alert">{text.failed}</p>
      ) : (
        <div className="cal-loading">
          <div className="skeleton cal-skeleton-header" />
          <div className="cal-skeleton-grid">
            {Array.from({ length: TOTAL_CELLS }, (_, i) => (
              <div key={i} className="skeleton cal-skeleton-cell" />
            ))}
          </div>
        </div>
      ))}

      {calendar && month && (
        <>
          <div className="cal-header">
            <h2 className="cal-title" aria-live="polite">
              {language === 'ne' ? month.nn : month.n}{' '}
              <span className="cal-year">{formatNumber(month.y, language)}</span>
            </h2>
            {today && today.monthIdx !== monthIdx && (
              <button className="cal-today-btn" onClick={showToday}>{text.today}</button>
            )}
            <button
              className="cal-nav-btn"
              onClick={() => goTo(-1)}
              disabled={monthIdx === 0}
              aria-label={text.previous}
            >
              ‹
            </button>
            <button
              className="cal-nav-btn"
              onClick={() => goTo(1)}
              disabled={monthIdx === calendar.months.length - 1}
              aria-label={text.next}
            >
              ›
            </button>
          </div>

          <div className="cal-grid">
            {text.weekdays.map((weekday, i) => (
              <div key={weekday} className={`cal-dow${i === SATURDAY ? ' cal-dow--off' : ''}`}>
                {weekday}
              </div>
            ))}
            {Array.from({ length: TOTAL_CELLS }, (_, cell) => {
              const day = cell - month.start + 1;
              if (day < 1 || day > month.days) return <div key={cell} className="cal-day" />;

              const date = getEnglishDate(month, day);
              const enDay = date.getUTCDate();
              const isHoliday = isPublicHoliday(month, day);
              const isToday = today?.monthIdx === monthIdx && today.day === day;
              const isSelected = selectedDay === day;
              return (
                <button
                  key={cell}
                  className={[
                    'cal-day',
                    isHoliday || cell % 7 === SATURDAY ? 'cal-day--off' : '',
                    isToday ? 'cal-day--today' : '',
                    isSelected ? 'cal-day--selected' : '',
                  ].filter(Boolean).join(' ')}
                  onClick={() => setSelectedDay(isSelected ? null : day)}
                  aria-pressed={isSelected}
                  aria-current={isToday ? 'date' : undefined}
                  aria-label={[
                    formatNumber(day, language),
                    date.toLocaleDateString(text.locale, { dateStyle: 'full', timeZone: 'UTC' }),
                    isHoliday ? text.holiday : '',
                  ].filter(Boolean).join(', ')}
                >
                  <span className="cal-day-bs">{formatNumber(day, language)}</span>
                  <span className="cal-day-en">
                    {enDay === 1
                      ? date.toLocaleDateString('en-US', { day: 'numeric', month: 'short', timeZone: 'UTC' })
                      : enDay}
                  </span>
                  {month.events[String(day)] && <span className="cal-event-dot" aria-hidden="true" />}
                </button>
              );
            })}
          </div>

          <div className="cal-details" tabIndex={0} role="region" aria-live="polite" aria-label={text.calendar}>
            {selectedDay
              ? <DayDetails month={month} day={selectedDay} language={language} />
              : <MonthHolidays month={month} language={language} />}
          </div>
        </>
      )}
    </div>
  );
}

interface DetailsProps {
  month: CalendarMonth;
  language: UserSettings['dateLanguage'];
}

function DayDetails({ month, day, language }: DetailsProps & { day: number }) {
  const text = TEXT[language];
  const events = month.events[String(day)] ?? [];
  const date = getEnglishDate(month, day)
    .toLocaleDateString('en-US', { dateStyle: 'full', timeZone: 'UTC' });

  return (
    <>
      <p className="cal-details-title">
        {language === 'ne' ? month.nn : month.n} {formatNumber(day, language)}
        {isPublicHoliday(month, day) && <span className="cal-holiday-tag">{text.holiday}</span>}
      </p>
      <p className="cal-details-sub">{date}</p>
      {events.length === 0 && <p className="cal-details-sub">{text.noEvents}</p>}
      <ul className="cal-events">
        {events.map((event) => <li key={event.en}>{event[language]}</li>)}
      </ul>
    </>
  );
}

function MonthHolidays({ month, language }: DetailsProps) {
  const text = TEXT[language];
  const days = Array.from({ length: month.days }, (_, i) => i + 1)
    .filter((day) => isPublicHoliday(month, day));

  if (days.length === 0) return <p className="cal-details-sub">{text.noHolidays}</p>;
  return (
    <>
      <p className="cal-details-title">{text.holidays}</p>
      <ul className="cal-events">
        {days.map((day) => (
          <li key={day}>
            <span className="cal-event-day">{formatNumber(day, language)}</span>
            {month.events[String(day)].find((event) => event.pub)?.[language]}
          </li>
        ))}
      </ul>
    </>
  );
}
