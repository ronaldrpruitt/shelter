// The bones of the suit, and which of them move each point of it.
import * as THREE from 'three';
import { smoothstep } from '../maths.js';
import { models } from '../models/registry.js';

/** The suit was modelled at life size; this is how big it is drawn, in metres of the game. */
export const SUIT_SCALE = 0.42;
// Joints of the suit as modelled, in its own units: forward x, up y, right z.
export const SHIN = 0.41,
  THIGH = 0.41,
  HIP = 0.93,
  ANKLE = 0.13;
const KNEE = 0.52,
  LEAST_WEIGHT = 0.004,
  BONES_PER_POINT = 4;

const joint = (x, y, z) => new THREE.Vector3(x, y, z);
const BONES = [
  // name, index of its parent, position
  ['hips', -1, joint(0, HIP, 0)],
  ['torso', 0, joint(0, 0.98, 0)],
  ['head', 1, joint(0.02, 1.57, 0)],
  ['thighL', 0, joint(0, HIP, -0.115)],
  ['shinL', 3, joint(0.03, KNEE, -0.14)],
  ['footL', 4, joint(0, ANKLE, -0.16)],
  ['thighR', 0, joint(0, HIP, 0.115)],
  ['shinR', 6, joint(0.03, KNEE, 0.14)],
  ['footR', 7, joint(0, ANKLE, 0.16)],
  ['armL', 1, joint(0, 1.45, -0.27)],
  ['foreL', 9, joint(-0.02, 1.17, -0.37)],
  ['armR', 1, joint(0, 1.45, 0.27)],
  ['foreR', 11, joint(-0.05, 1.17, 0.36)],
];
export const BONE = Object.fromEntries(BONES.map(([name], i) => [name, i]));

/** A fresh set of bones. `unit` is how many model units there are to one of the mesh. */
export function makeBones(unit) {
  const bones = BONES.map(([, parent, position]) => {
    const bone = new THREE.Bone();
    bone.position.copy(position);
    if (parent >= 0) bone.position.sub(BONES[parent][2]);
    bone.position.divideScalar(unit);
    return bone;
  });
  BONES.forEach(([, parent], i) => parent >= 0 && bones[parent].add(bones[i]));
  return bones;
}

const SLEEVE = 1.12, // below this there is a clear gap between an arm and the hips
  FINGERTIPS = 0.7,
  GAP = 0.262;

/** How much of a point belongs to an arm. The pack on the back is as wide as the arms, but behind them. */
function armShare(x, y, across) {
  if (y <= FINGERTIPS || x <= -0.19) return 0;
  if (y < SLEEVE) return across > GAP ? 1 : 0;
  return smoothstep(0.215, 0.285, across);
}

function weighTrunk(add, x, y, share) {
  const head = smoothstep(1.565, 1.6, y) * (x > -0.17 ? 1 : 0),
    aboveHips = smoothstep(0.94, 1.06, y);
  add('torso', share * (1 - head) * aboveHips);
  add('hips', share * (1 - aboveHips));
  add('head', share * head);
}

function weighLeg(add, y, across, side, share) {
  const other = side === 'L' ? 'R' : 'L',
    belowKnee = smoothstep(KNEE + 0.08, KNEE - 0.08, y),
    belowAnkle = smoothstep(0.25, 0.19, y),
    ownSide = smoothstep(0, 0.05, across) * 0.5 + 0.5; // the two thighs share the seam between them
  add('thigh' + side, share * (1 - belowKnee) * ownSide);
  add('thigh' + other, share * (1 - belowKnee) * (1 - ownSide));
  add('shin' + side, share * belowKnee * (1 - belowAnkle));
  add('foot' + side, share * belowKnee * belowAnkle);
}

/** The bones that move one point, heaviest first: [bone, weight]. */
function weightsAt(x, y, z) {
  const weights = {},
    side = z < 0 ? 'L' : 'R',
    across = Math.abs(z);
  const add = (name, weight) => {
    if (weight > LEAST_WEIGHT) weights[BONE[name]] = (weights[BONE[name]] || 0) + weight;
  };
  const arm = armShare(x, y, across),
    body = 1 - arm,
    leg = smoothstep(1.02, 0.86, y);
  if (arm) {
    const belowElbow = smoothstep(1.24, 1.1, y);
    add('arm' + side, arm * (1 - belowElbow));
    add('fore' + side, arm * belowElbow);
  }
  if (body && leg < 1) weighTrunk(add, x, y, body * (1 - leg));
  if (body && leg) weighLeg(add, y, across, side, leg * body);
  const heaviest = Object.entries(weights)
    .sort((a, b) => b[1] - a[1])
    .slice(0, BONES_PER_POINT);
  return heaviest.length ? heaviest : [[BONE.torso, 1]];
}

/** The suit with its bones attached. */
export function rigSuit() {
  const { solid, scale } = models.Crew,
    suit = solid.clone(),
    position = suit.attributes.position,
    toModel = scale / SUIT_SCALE,
    boneIndex = new Uint8Array(position.count * BONES_PER_POINT),
    boneWeight = new Float32Array(position.count * BONES_PER_POINT);
  for (let i = 0; i < position.count; i++) {
    const weights = weightsAt(
        position.getX(i) * toModel,
        position.getY(i) * toModel,
        position.getZ(i) * toModel,
      ),
      total = weights.reduce((sum, [, weight]) => sum + weight, 0);
    weights.forEach(([bone, weight], slot) => {
      boneIndex[i * BONES_PER_POINT + slot] = +bone;
      boneWeight[i * BONES_PER_POINT + slot] = weight / total;
    });
  }
  suit.setAttribute('skinIndex', new THREE.BufferAttribute(boneIndex, BONES_PER_POINT));
  suit.setAttribute('skinWeight', new THREE.BufferAttribute(boneWeight, BONES_PER_POINT));
  return suit;
}

/** The same suit in somebody else's colours. */
export function dyeSuit(suit, [red, green, blue]) {
  const dyed = suit.clone(),
    { tint } = dyed.attributes;
  for (let i = 0; i < tint.count; i++) {
    const grey = (tint.getX(i) + tint.getY(i) + tint.getZ(i)) / 3;
    tint.setXYZ(i, grey * red + 0.05, grey * green, grey * blue);
  }
  return dyed;
}
