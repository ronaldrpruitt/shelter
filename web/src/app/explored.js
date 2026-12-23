// Every piece of ground somebody has seen: round the base, along each road driven, over each place visited.
import { buildingsOf, rivalById } from '../viewmodel/colony.js';
import { placesOnMap } from '../viewmodel/map-places.js';

const BASE_RADIUS = 58;
const MAST_BONUS = 22;
const ROAD_START = 60;
const ROAD_STEP = 13;
const ROAD_RADIUS = 15;

function radiusAround(place, wasVisited) {
  if (place.kind === 'HighGround' && wasVisited) return 58;
  return place.state === 'Exploited' ? 42 : 30;
}

function roadTo(x, z) {
  const length = Math.hypot(x, z);
  const patches = [];
  for (let d = ROAD_START; d < length; d += ROAD_STEP)
    patches.push([(x * d) / length, (z * d) / length, ROAD_RADIUS]);
  return patches;
}

/** Patches of known ground: [[x, z, radius]]. `flownOver` comes from the drone. */
export function exploredGround(state, map, flownOver = []) {
  const mastTier = Math.max(0, ...buildingsOf(state, 'Watchtower').map((m) => m.tier));
  const patches = [[0, 0, BASE_RADIUS + mastTier * MAST_BONUS]];
  for (const place of placesOnMap(state)) {
    const wasVisited = place.state === 'Surveyed' || place.state === 'Exploited';
    const wasSpiedOn = place.kind === 'Rival' && rivalById(state, place.id)?.intel;
    if (!wasVisited && !place.charted && !wasSpiedOn) continue;
    const [x, z] = map.at(place);
    patches.push([x, z, radiusAround(place, wasVisited)], ...roadTo(x, z));
  }
  return [...patches, ...flownOver];
}
