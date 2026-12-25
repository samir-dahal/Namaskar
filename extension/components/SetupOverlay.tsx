import { useState } from 'react';
import { userSettings, type UserSettings } from '../utils/storage';
import type { Place } from '../utils/places';
import { PlaceSearch } from './PlaceSearch';

interface SetupOverlayProps {
  settings: UserSettings;
  onLanguageChange: (language: UserSettings['dateLanguage']) => void;
  onComplete: (settings: UserSettings) => void;
}

const LANGUAGES = [
  { value: 'en', label: 'English' },
  { value: 'ne', label: 'नेपाली' },
] as const;

export function SetupOverlay({ settings, onLanguageChange, onComplete }: SetupOverlayProps) {
  const [name, setName] = useState('');
  const [place, setPlace] = useState<Place | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const updated: UserSettings = {
      ...settings,
      ...(place && { city: place.name, latitude: place.latitude, longitude: place.longitude }),
      name: name.trim(),
      isSetupComplete: true,
    };
    await userSettings.setValue(updated);
    onComplete(updated);
  };

  return (
    <section className="setup-panel" aria-labelledby="setup-title">
      <h1 id="setup-title" className="setup-title">Namaskar</h1>
      <p className="setup-intro">
        A new photo of Nepal every day, with today's Nepali date, festivals and weather.
      </p>

      <form onSubmit={handleSubmit} className="setup-form">
        <div className="setup-field">
          <label htmlFor="setup-name" className="setup-label">
            Your name <span className="setup-optional">(optional)</span>
          </label>
          <input
            id="setup-name"
            type="text"
            className="setup-input"
            value={name}
            onChange={(e) => setName(e.target.value)}
            maxLength={40}
            autoFocus
            autoComplete="off"
            spellCheck={false}
            aria-describedby="setup-name-hint"
          />
          <p id="setup-name-hint" className="setup-hint">
            Used in your greeting. It stays on this device.
          </p>
        </div>

        <div className="setup-field">
          <label htmlFor="setup-place" className="setup-label">
            Weather location <span className="setup-optional">(optional)</span>
          </label>
          <PlaceSearch
            id="setup-place"
            inputClassName="setup-input"
            onSelect={setPlace}
            onClear={() => setPlace(null)}
          />
          <p className="setup-hint" aria-live="polite">
            {place
              ? `✓ Weather will show for ${place.name}.`
              : `Shows ${settings.city} unless you pick a place.`}
          </p>
        </div>

        <fieldset className="setup-field">
          <legend className="setup-label">Show dates in</legend>
          <div className="setup-choices">
            {LANGUAGES.map(({ value, label }) => (
              <label key={value} className="setup-choice" lang={value}>
                <input
                  type="radio"
                  name="language"
                  value={value}
                  checked={settings.dateLanguage === value}
                  onChange={() => onLanguageChange(value)}
                />
                <span>{label}</span>
              </label>
            ))}
          </div>
        </fieldset>

        <button type="submit" className="setup-btn">Start using Namaskar</button>
      </form>
    </section>
  );
}
