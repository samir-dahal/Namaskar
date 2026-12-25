import assert from 'node:assert/strict';
import { test } from 'node:test';
import { mergePlaces, searchPlaces, type Place } from './places.ts';

const place = (id: number, name: string, region: string): Place => ({
  id, name, region, latitude: 0, longitude: 0,
});

test('keeps Nepal results first and drops look-alikes', () => {
  const nepal = [place(1, 'Damak', 'Jhapa, Koshi, Nepal'), place(2, 'Damak', 'Jhapa, Koshi, Nepal')];
  const world = [place(3, 'Damak', 'Yazd, Iran'), place(1, 'Damak', 'Jhapa, Koshi, Nepal')];
  assert.deepEqual(mergePlaces(nepal, world).map((p) => p.id), [1, 3]);
});

test('lists at most four places', () => {
  assert.equal(mergePlaces(Array.from({ length: 9 }, (_, i) => place(i, `P${i}`, ''))).length, 4);
});

test('returns an empty list when nothing matches', async (t) => {
  t.mock.method(globalThis, 'fetch', async () => Response.json({ generationtime_ms: 1 }));
  assert.deepEqual(await searchPlaces('Nowhere'), []);
});

test('throws when the search service fails', async (t) => {
  t.mock.method(globalThis, 'fetch', async () => new Response(null, { status: 500 }));
  await assert.rejects(searchPlaces('Birtamod'));
});
