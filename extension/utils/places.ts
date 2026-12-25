export interface Place {
  id: number;
  name: string;
  /** District, province and country, to tell same-named places apart. */
  region: string;
  latitude: number;
  longitude: number;
}

interface GeocodingResult {
  id: number;
  name: string;
  latitude: number;
  longitude: number;
  admin1?: string;
  admin2?: string;
  country?: string;
}

const GEOCODING_URL = 'https://geocoding-api.open-meteo.com/v1/search';
const MAX_PLACES = 4;

/** Finds places by name, listing those in Nepal first. */
export async function searchPlaces(query: string, signal?: AbortSignal): Promise<Place[]> {
  const [inNepal, worldwide] = await Promise.all([
    fetchPlaces({ name: query, countryCode: 'NP' }, signal),
    fetchPlaces({ name: query }, signal),
  ]);
  return mergePlaces(inNepal, worldwide);
}

/** Joins result lists in order, dropping entries that would look identical. */
export function mergePlaces(...lists: Place[][]): Place[] {
  const byLabel = new Map<string, Place>();
  for (const place of lists.flat()) {
    const label = `${place.name}|${place.region}`;
    if (!byLabel.has(label)) byLabel.set(label, place);
  }
  return [...byLabel.values()].slice(0, MAX_PLACES);
}

async function fetchPlaces(params: Record<string, string>, signal?: AbortSignal): Promise<Place[]> {
  const res = await fetch(`${GEOCODING_URL}?${new URLSearchParams(params)}`, { signal });
  if (!res.ok) throw new Error(`Place search failed: ${res.status}`);

  const { results = [] } = await res.json() as { results?: GeocodingResult[] };
  return results.map(({ id, name, latitude, longitude, admin1, admin2, country }) => ({
    id,
    name,
    region: [admin2, admin1, country].filter(Boolean).join(', '),
    latitude,
    longitude,
  }));
}
