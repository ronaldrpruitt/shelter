// Joins each building to the ones nearer the middle: a walkway between two that hold air, a cable otherwise.
import * as THREE from 'three';
import { lerp } from '../maths.js';
import { isSealed } from './layout.js';

const EAST = new THREE.Vector3(1, 0, 0);

const heightOf = (item) => item.group.position.y;
const distanceBetween = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);

function nearestInside(list, item, clear) {
  const isInTheWay = (third, other) =>
    third !== item && third !== other && passesBy(item, other, third, third.size * 0.7);
  const isBlocked = (other) =>
    isSealed(item.kind) &&
    (passesBy(item, other, clear, clear.room) || list.some((third) => isInTheWay(third, other)));
  return list
    .filter(
      (other) =>
        other !== item && other.ring < item.ring && isSealed(other.kind) && !other.build && !isBlocked(other),
    )
    .sort((a, b) => distanceBetween(a, item) - distanceBetween(b, item))[0];
}

/** Lengths of tube between two buildings, one every metre or so. */
function layTube(from, to) {
  const dx = to.x - from.x,
    dz = to.z - from.z,
    distance = Math.hypot(dx, dz),
    start = from.size * 0.6,
    length = distance - start - to.size * 0.8,
    count = Math.max(1, Math.round(length)),
    turn = new THREE.Quaternion().setFromUnitVectors(
      EAST,
      new THREE.Vector3(dx / distance, 0, dz / distance),
    );
  return Array.from({ length: count }, (_, i) => {
    const along = start + (length * i) / count;
    return new THREE.Matrix4().compose(
      new THREE.Vector3(
        from.x + (dx / distance) * along,
        lerp(heightOf(from), heightOf(to), along / distance),
        from.z + (dz / distance) * along,
      ),
      turn,
      new THREE.Vector3(length / count, 1, 1),
    );
  });
}

/** Whether a straight line from one to the other comes within `room` metres of a spot. */
function passesBy(from, to, spot, room) {
  const dx = to.x - from.x,
    dz = to.z - from.z,
    share = ((spot.x - from.x) * dx + (spot.z - from.z) * dz) / (dx * dx + dz * dz),
    along = Math.min(1, Math.max(0, share));
  return Math.hypot(from.x + dx * along - spot.x, from.z + dz * along - spot.z) < room;
}

/** `clear` is { x, z, room }, ground no walkway may cross. { plain, windowed, cables }: matrices for the two kinds of tube, and lines of points for cables. */
export function joinUp(list, clear) {
  const plain = [],
    windowed = [],
    cables = [];
  for (const item of list) {
    if (item.kind === 'Generator') {
      cables.push([
        [item.x, item.z],
        [item.x * 0.55, -17],
        [0, -4],
      ]);
      continue;
    }
    const near = item.ring && nearestInside(list, item, clear);
    if (!near) continue;
    if (isSealed(item.kind) && !item.build)
      layTube(item, near).forEach((matrix, i) => (i % 3 === 1 ? windowed : plain).push(matrix));
    else
      cables.push([
        [item.x, item.z],
        [(item.x + near.x) / 2 + 0.7, (item.z + near.z) / 2],
        [near.x, near.z],
      ]);
  }
  return { plain, windowed, cables };
}
