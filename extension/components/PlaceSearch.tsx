import { useEffect, useState } from 'react';
import { searchPlaces, type Place } from '../utils/places';
import './PlaceSearch.css';

const MIN_QUERY_LENGTH = 2;
const TYPING_PAUSE_MS = 300;

type SearchState = 'idle' | 'searching' | 'done' | 'failed';

interface PlaceSearchProps {
  id: string;
  inputClassName: string;
  onSelect: (place: Place) => void;
  /** Called when the user edits the text of a place they had picked. */
  onClear?: () => void;
}

export function PlaceSearch({ id, inputClassName, onSelect, onClear }: PlaceSearchProps) {
  const [query, setQuery] = useState('');
  const [isPicked, setIsPicked] = useState(false);
  const [places, setPlaces] = useState<Place[]>([]);
  const [activeIdx, setActiveIdx] = useState(0);
  const [state, setState] = useState<SearchState>('idle');

  useEffect(() => {
    const name = query.trim();
    setPlaces([]);
    setActiveIdx(0);
    if (isPicked || name.length < MIN_QUERY_LENGTH) {
      setState('idle');
      return;
    }

    setState('searching');
    const controller = new AbortController();
    const timer = setTimeout(async () => {
      try {
        const found = await searchPlaces(name, controller.signal);
        if (controller.signal.aborted) return;
        setPlaces(found);
        setState('done');
      } catch {
        if (!controller.signal.aborted) setState('failed');
      }
    }, TYPING_PAUSE_MS);

    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [query, isPicked]);

  const changeQuery = (text: string) => {
    setQuery(text);
    if (isPicked) {
      setIsPicked(false);
      onClear?.();
    }
  };

  const select = (place: Place) => {
    onSelect(place);
    setQuery(`${place.name}, ${place.region}`);
    setIsPicked(true);
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter') {
      e.preventDefault(); // pick a place rather than submit the form
      if (places[activeIdx]) select(places[activeIdx]);
    } else if (e.key === 'Escape') {
      changeQuery('');
    } else if (places.length > 0 && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
      e.preventDefault();
      const step = e.key === 'ArrowDown' ? 1 : -1;
      setActiveIdx((idx) => (idx + step + places.length) % places.length);
    }
  };

  const listId = `${id}-results`;
  const message = {
    idle: '',
    searching: 'Searching…',
    done: places.length === 0 ? 'No match. Try another spelling or a nearby town.' : '',
    failed: "Couldn't search. Check your connection and try again.",
  }[state];

  return (
    <div className="place-search">
      <input
        id={id}
        type="text"
        className={inputClassName}
        value={query}
        onChange={(e) => changeQuery(e.target.value)}
        onFocus={(e) => isPicked && e.target.select()} // typing starts a new search
        onKeyDown={handleKeyDown}
        placeholder="Search in English, e.g. Birtamod"
        autoComplete="off"
        spellCheck={false}
        role="combobox"
        aria-autocomplete="list"
        aria-expanded={places.length > 0}
        aria-controls={listId}
        aria-activedescendant={places.length > 0 ? `${listId}-${activeIdx}` : undefined}
      />
      <div className="place-dropdown" hidden={!message && places.length === 0}>
        <p className="place-message" role="status" hidden={!message}>{message}</p>
        <ul id={listId} role="listbox" aria-label="Places" className="place-list">
          {places.map((place, i) => (
            <li
              key={place.id}
              id={`${listId}-${i}`}
              role="option"
              aria-selected={i === activeIdx}
              className="place-option"
              onMouseEnter={() => setActiveIdx(i)}
              onMouseDown={(e) => e.preventDefault()} // keep focus in the input
              onClick={() => select(place)}
            >
              <span className="place-name">{place.name}</span>
              <span className="place-region">{place.region}</span>
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
