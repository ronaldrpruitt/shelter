// What a drone flies over: the places on the chart at their true size, and rocks far beyond the base.
import { crossHeights, lowestAround, SIX_ANGLES } from '../ground/footing.js';
import { Astronaut } from '../crew.js';
import { Firefight } from '../outpost/firefight.js';
import { colonyPlan } from '../outpost/plans.js';
import { CITY, LOOK, REACH, turnOf } from '../map/places.js';
import { FULL_TURN } from '../maths.js';
import { models } from '../models/registry.js';
import { instanced, spawn, standing } from '../models/spawn.js';
import { rng } from '../noise.js';
import { Settlement, collapse } from './settlement.js';

const ROCK_SEED = 77,
  ROCK_LIMIT = 250; // metres from the base

const modelSize = ({ model, kind }) => {
  if (model) return CITY.size;
  return kind === 'Rival' ? 1.8 : 1.4;
};

/** The model of a place, set down on the ground. Null when there is nothing to see there. */
function placeModel(place, height) {
  const look = place.model ? [place.model] : LOOK[place.own && place.kind !== 'Rival' ? 'Own' : place.kind];
  if (!look) return null;
  const [name] = look,
    x = place.x * REACH,
    z = -place.y * REACH,
    size = modelSize(place),
    model = spawn(name);
  model.scale.setScalar(size);
  model.position.set(x, lowestAround(height, x, z, models[name].scale * size * 0.5, SIX_ANGLES), z);
  model.rotation.y = turnOf(x, z);
  return model;
}

const PEOPLE_ABOUT = [
  [5, 9],
  [-7, 5],
  [12, -4],
];

/** Another colony as it really is: every building in its place, and people about. */
function addColony(group, { x: east, y: north, base, ready }, height) {
  const x = east * REACH,
    z = -north * REACH;
  const pieces = [];
  for (const [i, [name, dx, dz, turn]] of colonyPlan(base).entries()) {
    const model = spawn(name);
    model.position.set(
      x + dx,
      lowestAround(height, x + dx, z + dz, models[name].scale * 0.55, SIX_ANGLES),
      z + dz,
    );
    model.rotation.y = turn;
    group.add(model);
    if (!base[i]) continue;
    const piece = { building: base[i].name, model, x: x + dx, z: z + dz };
    if (base[i].down) collapse(piece);
    pieces.push(piece);
  }
  const people = [];
  // after an attack from the air they stay in cover
  for (const [dx, dz] of ready ? [] : PEOPLE_ABOUT) {
    const figure = new Astronaut();
    figure.position.set(x + dx, height(x + dx, z + dz), z + dz);
    figure.rotation.y = dx * 2 + dz;
    figure.act('check', 0.1, 0);
    group.add(figure);
    people.push({ figure, x: x + dx, y: figure.position.y, z: z + dz });
  }
  return { x, y: height(x, z), z, pieces, people };
}

/** The rocks near the base stop well short of where a drone can go, so it gets its own. */
function addRocks(group, height) {
  const random = rng(ROCK_SEED);
  const scatter = (model, count, nearest, sizeOf) => {
    const matrices = [];
    for (let i = 0; i < count; i++) {
      const size = sizeOf(),
        angle = random() * FULL_TURN,
        distance = nearest + (ROCK_LIMIT - nearest) * Math.sqrt(random()),
        x = Math.cos(angle) * distance,
        z = Math.sin(angle) * distance,
        y = Math.min(...crossHeights(height, x, z, 3)) - size * 0.2;
      matrices.push(standing(x, y, z, random() * FULL_TURN, size));
    }
    group.add(instanced(model, matrices));
  };
  scatter('Crag0', 26, 70, () => 1 + random() * 2.2);
  scatter('Rock1', 150, 60, () => 0.6 + random() * random() * 3);
  scatter('Pebble', 1100, 80, () => 0.3 + random() * 0.8);
}

/** Puts a place where it belongs. Answers where that is, or null when there is nothing to see. */
function addPlace(group, place, height) {
  if (place.base) return addColony(group, place, height);
  const model = placeModel(place, height);
  if (model) group.add(model);
  return model?.position;
}

/**
 * Fills the group. Returns where each place is, by id, where the guns of unfriendly bases are,
 * the fighting going on out there, and the colonies that can be shot at.
 */
export function buildWilderness(world, group, places, onKnown) {
  const { height } = world.ground,
    fights = [],
    settlements = [],
    marks = new Map(),
    guns = [];
  for (const place of places) {
    const at = addPlace(group, place, height);
    if (!at) continue;
    const { x, y, z } = at;
    if (place.attack) {
      const { pieces } = at;
      fights.push(new Firefight(world, group, { id: place.id, x, z, pieces, ...place.attack }));
    }
    if (at.people && !place.own) settlements.push(new Settlement(group, at, place));
    if (place.known) onKnown(x, z);
    marks.set(place.id, [x, z]);
    if (place.kind === 'Rival' && !place.own) guns.push([x, y + 3, z]);
  }
  addRocks(group, height);
  return { marks, guns, fights, settlements };
}
