// Where a shootout happens: the camp, the rocks the outlaws hide behind, and the ground somebody creeps up over.
import * as THREE from 'three';
import { EIGHT_ANGLES, lowestAround } from '../ground/footing.js';
import { FULL_TURN } from '../maths.js';
import { models } from '../models/registry.js';
import { spawn } from '../models/spawn.js';

export const EYE = 1.12; // metres above the ground
/** Low enough to shoot over, high enough to duck behind: [ahead, right]. The first is where it begins. */
const LOW_ROCKS = [
  [1.15, -0.1],
  [3.4, -3.1],
  [3.7, 2.9],
  [0.9, 4.6],
  [0.7, -4.7],
  [5.6, 0.4],
];
const DIRECTIONS = 24,
  CAMP_BEHIND = 9, // metres from the middle of the fight to the camp
  STAND_OFF = 11, // and from there back to the player
  ROCK_HEIGHT = 1.45,
  LOW_ROCK_HEIGHT = 0.66,
  /** Cover, as [metres ahead of the player, metres to the right, how tall it is]. */
  COVER = [
    [7.4, -2.2, 1],
    [9.4, 1.5, 1.05],
    [12, -0.4, 1.15],
    [11.4, 4.3, 1.1],
    [12.6, -4.8, 1.15],
    [15.5, 2.6, 1.25],
    [15.2, -2.6, 1.25],
  ],
  SCENERY = [
    ['Clutter0', 13.6, 1.4, 0.9],
    ['Pod', 17.5, -6.4, 1.6],
    ['Clutter1', 16.6, 6.2, 1.1],
    ['RaidRover', 20.5, 7.4, 2.1],
  ],
  ROCKS = ['Rock1', 'Rock2', 'Rock0', 'Rock3'],
  FAR_ROCKS = 34;

/** Every place in the fight, counted from the player: ahead and to the right. */
const placeAt = ({ x, z, heading }, ahead, right) => ({
  x: x + Math.cos(heading) * ahead - Math.sin(heading) * right,
  z: z + Math.sin(heading) * ahead + Math.cos(heading) * right,
});

/** How much of the ground ahead stands in the way, and how steep it is. */
function badness(height, stand, sun) {
  const eye = height(stand.x, stand.z) + EYE,
    // light from the side shows everybody best. Straight into the sun they are only shapes
    towardSun = Math.cos(stand.heading) * sun.x + Math.sin(stand.heading) * sun.z;
  let sum = Math.max(0, towardSun + 0.25) * 14;
  for (const [ahead, right] of COVER) {
    const there = placeAt(stand, ahead, right),
      ground = height(there.x, there.z);
    sum += Math.abs(ground - eye + EYE) * 0.3;
    for (const share of [0.3, 0.55, 0.8]) {
      const between = placeAt(stand, ahead * share, right * share),
        sight = eye + (ground + 0.5 - eye) * share;
      sum += Math.max(0, height(between.x, between.z) - sight) * 6;
    }
  }
  return sum;
}

/** Somewhere round x, z with a clear view of the whole fight. */
export function findStand(height, x, z, sun) {
  let best = null;
  for (let i = 0; i < DIRECTIONS; i++) {
    const heading = (i / DIRECTIONS) * FULL_TURN,
      stand = { x: x - Math.cos(heading) * STAND_OFF, z: z - Math.sin(heading) * STAND_OFF, heading };
    stand.score = badness(height, stand, sun);
    if (!best || stand.score < best.score) best = stand;
  }
  return best;
}

const box = new THREE.Box3();
function heightOf(name) {
  const { solid, scale } = models[name];
  box.setFromBufferAttribute(solid.attributes.position);
  const across = Math.max(box.max.x - box.min.x, box.max.z - box.min.z);
  return { low: box.min.y * scale, tall: (box.max.y - box.min.y) * scale, wide: across * scale };
}

/** Metres across, as it stands there. */
function widthOf(model) {
  model.updateMatrixWorld(true);
  const size = box.setFromObject(model).getSize(new THREE.Vector3());
  return { usual: (size.x + size.z) / 2, most: Math.max(size.x, size.z) };
}

/** Sets a model down so it is `tall` metres high and a little sunk in. */
function setDown(group, height, name, { x, z }, tall, turn) {
  const model = spawn(name),
    size = heightOf(name),
    scale = tall / size.tall;
  model.scale.setScalar(scale);
  model.position.set(
    x,
    lowestAround(height, x, z, size.wide * scale * 0.38, EIGHT_ANGLES) - size.low * scale - tall * 0.04,
    z,
  );
  model.rotation.y = turn;
  group.add(model);
  return model;
}

/** What stands in the way of shots and of feet. */
function inTheWay(rock, place, height, tall) {
  const { usual, most } = widthOf(rock);
  // shots pass its corners, but nobody walks through them
  return { ...place, radius: usual * 0.42, girth: most * 0.48, top: height(place.x, place.z) + tall * 0.88 };
}

/** Builds it all. Answers the rocks the outlaws hide behind, the low ones out in front, and what else is in the way. */
export function buildCamp(group, height, stand) {
  const cover = COVER.map(([ahead, right, size], i) => {
    const place = placeAt(stand, ahead, right);
    const rock = setDown(group, height, ROCKS[i % ROCKS.length], place, ROCK_HEIGHT * size, i * 2.1);
    rock.scale.x *= 1.15;
    rock.scale.z *= 1.15;
    return { ...inTheWay(rock, place, height, ROCK_HEIGHT * size), taken: null };
  });
  const scenery = SCENERY.map(([name, ahead, right, tall]) => {
    const place = placeAt(stand, ahead, right);
    return inTheWay(setDown(group, height, name, place, tall, ahead + right), place, height, tall);
  });
  setDown(group, height, 'Lost', placeAt(stand, STAND_OFF + CAMP_BEHIND, 0), 3.4, 1.1 - stand.heading);
  for (let i = 0; i < FAR_ROCKS; i++) {
    const side = i % 2 ? 1 : -1,
      place = placeAt(stand, 3 + ((i * 7.3) % 27), side * (8 + ((i * 5.1) % 15)));
    setDown(group, height, ROCKS[i % ROCKS.length], place, 0.3 + ((i * 3.7) % 10) * 0.09, i * 1.7);
  }
  const low = LOW_ROCKS.map(([ahead, right], i) => {
    const place = placeAt(stand, ahead, right),
      rock = setDown(group, height, ROCKS[(i + 1) % 2], place, LOW_ROCK_HEIGHT, i * 1.3);
    return inTheWay(rock, place, height, LOW_ROCK_HEIGHT);
  });
  return { cover, low, scenery };
}
