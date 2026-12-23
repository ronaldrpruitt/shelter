// Loose rock: many small, few large, in clusters, and a handful of outcrops.
import * as THREE from 'three';
import { FULL_TURN, smoothstep } from '../maths.js';
import { noise } from '../noise.js';
import { standing } from '../models/spawn.js';
import { wildness } from './relief.js';

const ROCK_MODELS = 5,
  MOST_TRIES = 40000,
  PEBBLE_LIMIT = 0.42; // anything smaller is drawn as a pebble
/** Outcrops framing the expedition stop: angle from straight out, distance, size. */
const STOP_CRAGS = [
  [-0.75, 13, 1.5],
  [0.7, 15, 2.3],
  [0.1, 24, 3.2],
  [-1.6, 10, 0.8],
  [1.9, 11, 0.7],
];

/** The largest rock allowed here: none to stand inside where a team lands, small ones round the base. */
function largestAt(relief, x, z, wild) {
  if (Math.hypot(x - relief.clearing.x, z - relief.clearing.z) < 9) return 0.16;
  return wild > 0.8 ? 1.9 : 0.34;
}

function rockMatrix(relief, x, z, size, random) {
  const tilt = new THREE.Euler((random() - 0.5) * 0.6, random() * FULL_TURN, (random() - 0.5) * 0.6);
  return new THREE.Matrix4().compose(
    new THREE.Vector3(x, relief.height(x, z) - size * 0.1, z),
    new THREE.Quaternion().setFromEuler(tilt),
    new THREE.Vector3(size * (0.8 + random() * 0.5), size * (0.7 + random() * 0.4), size),
  );
}

/** Matrices for the pebbles, and for each of the rock models. */
export function scatterRocks(relief, density, random) {
  const rocks = Array.from({ length: ROCK_MODELS }, () => []),
    pebbles = [],
    wanted = Math.round(2600 * density);
  for (let placed = 0, tries = 0; placed < wanted && tries < MOST_TRIES; tries++) {
    const angle = random() * FULL_TURN,
      distance = 9 + 100 * Math.sqrt(random()),
      x = Math.cos(angle) * distance,
      z = Math.sin(angle) * distance - 2,
      wild = wildness(x, z),
      cluster = smoothstep(0.35, 0.7, noise(x * 0.09 + relief.offsetX, z * 0.09 + relief.offsetZ));
    if (random() > (0.22 + 0.78 * wild) * cluster + 0.03) continue;
    const size = Math.min(largestAt(relief, x, z, wild), 0.11 / Math.pow(1 - random(), 0.72)),
      matrix = rockMatrix(relief, x, z, size, random);
    (size < PEBBLE_LIMIT ? pebbles : rocks[(random() * ROCK_MODELS) | 0]).push(matrix);
    placed++;
  }
  return { rocks, pebbles };
}

/** Matrices for the two outcrop models, round the camp for the foreground and round the expedition stop. */
export function placeCrags(relief, random) {
  const crags = [[], []];
  const add = (x, z, size) => {
    const turn = random() * FULL_TURN;
    crags[crags[0].length > crags[1].length ? 1 : 0].push(
      standing(x, relief.height(x, z) - size * 0.25, z, turn, size),
    );
  };
  for (let i = 0; i < 9; i++) {
    const angle = (i / 9) * FULL_TURN + random() * 0.5,
      distance = 31 + random() * 22,
      inTheRoad = Math.abs(((angle + FULL_TURN) % FULL_TURN) - 2.1) <= 0.4;
    if (!inTheRoad)
      add(Math.cos(angle) * distance, Math.sin(angle) * distance - 3, 0.9 + random() * random() * 2.4);
  }
  const { x, z } = relief.clearing,
    outward = Math.atan2(z, x);
  for (const [angle, distance, size] of STOP_CRAGS)
    add(x + Math.cos(outward + angle) * distance, z + Math.sin(outward + angle) * distance, size);
  return crags;
}

/** What is big enough to walk into or hide behind, near enough to the base to matter. */
export function obstacles(rocks, crags) {
  const boulders = rocks
    .flat()
    .map(({ elements }) => ({
      x: elements[12],
      z: elements[14],
      r: Math.hypot(elements[0], elements[2]) * 0.8,
    }))
    .filter((rock) => Math.abs(rock.x) < 49 && Math.abs(rock.z) < 47);
  const outcrops = crags.flatMap((matrices, i) =>
    matrices
      .filter(({ elements }) => Math.hypot(elements[12], elements[14]) < 52)
      .map((matrix) => ({ model: 'Crag' + i, matrix })),
  );
  return [...boulders, ...outcrops];
}
