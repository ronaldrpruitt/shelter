// Somebody who was shot, once nothing holds them up any more: joints that fall, sticks between them that keep their
// length, and the bones of the figure laid along the sticks.
import * as THREE from 'three';
import { jitter } from '../maths.js';
import { BONE } from '../crew/skeleton.js';

const LONGEST = 5, // seconds. Nobody goes on twitching
  GRAVITY = 5.6, // metres a second, every second. Faster than Mars, or it looks like slow motion
  STEP = 1 / 90,
  MOST_STEPS = 6, // in one frame
  ROUNDS = 7, // how often the sticks are put right each step
  AIR = 0.995, // what is left of a speed after a step
  GRIP = 0.35, // and of one along the ground
  STILL = 0.0006, // metres in a step
  ASLEEP_AFTER = 0.5; // seconds of lying still

/** Joints: the bone each belongs to, a spot on it in metres of the suit, and how thick somebody is there. */
const JOINTS = {
  hipL: ['thighL', [0, 0, 0], 0.075],
  hipR: ['thighR', [0, 0, 0], 0.075],
  shoulderL: ['armL', [0, 0, 0], 0.075],
  shoulderR: ['armR', [0, 0, 0], 0.075],
  head: ['head', [0, 0.2, 0], 0.1],
  kneeL: ['shinL', [0, 0, 0], 0.045],
  kneeR: ['shinR', [0, 0, 0], 0.045],
  ankleL: ['footL', [0, 0, 0], 0.05],
  ankleR: ['footR', [0, 0, 0], 0.05],
  elbowL: ['foreL', [0, 0, 0], 0.035],
  elbowR: ['foreR', [0, 0, 0], 0.035],
  handL: ['foreL', [0.02, -0.4, -0.02], 0.035],
  handR: ['foreR', [0.02, -0.4, 0.02], 0.035],
};
const TRUNK = ['hipL', 'hipR', 'shoulderL', 'shoulderR', 'head'];
const LIMBS = [
  ['hipL', 'kneeL', 'ankleL'],
  ['hipR', 'kneeR', 'ankleR'],
  ['shoulderL', 'elbowL', 'handL'],
  ['shoulderR', 'elbowR', 'handR'],
];
/** Which bone lies along which two joints. */
const LAID = [
  ['thighL', 'hipL', 'kneeL', 'hips'],
  ['thighR', 'hipR', 'kneeR', 'hips'],
  ['armL', 'shoulderL', 'elbowL', 'torso'],
  ['armR', 'shoulderR', 'elbowR', 'torso'],
  ['shinL', 'kneeL', 'ankleL', 'thighL'],
  ['shinR', 'kneeR', 'ankleR', 'thighR'],
  ['foreL', 'elbowL', 'handL', 'armL'],
  ['foreR', 'elbowR', 'handR', 'armR'],
];
const FOLDED = 0.62, // how short a bent arm or leg can get, of its full length
  NECK = 0.86;

const between = new THREE.Vector3(),
  forward = new THREE.Vector3(),
  up = new THREE.Vector3(),
  right = new THREE.Vector3(),
  basis = new THREE.Matrix4(),
  turned = new THREE.Quaternion();

export class Limp {
  /** push: which way the shot went, at what speed. ground: height(x, z) and the rocks lying on it. */
  constructor(figure, { push, isHead, speed }, { height, rocks }) {
    Object.assign(this, { figure, height, rocks });
    figure.updateMatrixWorld(true);
    this.joints = Object.fromEntries(
      Object.entries(JOINTS).map(([name, [bone, spot, thick]]) => {
        const at = this.spotOn(bone, spot);
        return [name, { at, was: at.clone(), thick }];
      }),
    );
    this.toBone = this.restingDirections();
    this.sticks = this.measure();
    this.late = 0;
    this.age = 0;
    this.quiet = 0;
    this.shove(push, speed, isHead);
  }

  spotOn(bone, spot) {
    const { figure } = this;
    return figure.bones[BONE[bone]].localToWorld(new THREE.Vector3(...spot).divideScalar(figure.unit));
  }

  /** Which way each bone points when it is not bent, seen from the bone itself. */
  restingDirections() {
    return Object.fromEntries(
      LAID.map(([bone, , end]) => {
        const [child, spot] = JOINTS[end],
          offset = new THREE.Vector3(...spot);
        if (child !== bone) offset.copy(this.figure.bones[BONE[child]].position);
        return [bone, offset.normalize()];
      }),
    );
  }

  measure() {
    const far = (a, b) => this.joints[a].at.distanceTo(this.joints[b].at),
      sticks = [];
    TRUNK.forEach((a, i) =>
      TRUNK.slice(i + 1).forEach((b) => {
        const long = far(a, b),
          isNeck = b === 'head' && a.startsWith('hip');
        sticks.push({ a, b, long, least: isNeck ? long * NECK : long });
      }),
    );
    for (const [root, bend, end] of LIMBS) {
      const upper = far(root, bend),
        lower = far(bend, end);
      sticks.push(
        { a: root, b: bend, long: upper, least: upper },
        { a: bend, b: end, long: lower, least: lower },
      );
      sticks.push({ a: root, b: end, long: upper + lower, least: (upper + lower) * FOLDED });
    }
    return sticks;
  }

  /** The hit throws the chest back, the legs give way under it, and they still have the speed they ran at. */
  shove(push, speed, isHead) {
    const shoveOne = (name, share, down = 0) => {
      const { was } = this.joints[name];
      was.addScaledVector(push, -share * STEP).addScaledVector(speed, -STEP);
      was.y += down * STEP;
    };
    const side = Math.random() < 0.5 ? 'L' : 'R',
      other = side === 'L' ? 'R' : 'L';
    shoveOne('head', isHead ? 1.9 : 0.7);
    shoveOne(`shoulder${side}`, isHead ? 0.9 : 1.5);
    shoveOne(`shoulder${other}`, isHead ? 0.7 : 0.6);
    for (const name of ['hipL', 'hipR']) shoveOne(name, 0.35, 0.8);
    for (const name of ['kneeL', 'kneeR']) {
      shoveOne(name, 0);
      this.joints[name].was.addScaledVector(this.facing(), -(0.8 + Math.random() * 0.9) * STEP);
    }
    for (const name of ['handL', 'handR', 'elbowL', 'elbowR']) shoveOne(name, 0.3 + jitter(0.5), -0.3);
  }

  get isAsleep() {
    return this.quiet > ASLEEP_AFTER || this.age > LONGEST;
  }

  step(dt) {
    if (this.isAsleep) return;
    this.age += dt;
    this.late = Math.min(this.late + dt, STEP * MOST_STEPS);
    for (; this.late >= STEP; this.late -= STEP) this.fall();
    this.layBones();
  }

  fall() {
    let fastest = 0;
    for (const joint of Object.values(this.joints)) {
      const { at, was } = joint;
      between.subVectors(at, was).multiplyScalar(AIR);
      was.copy(at);
      at.add(between);
      at.y -= GRAVITY * STEP * STEP;
    }
    for (let round = 0; round < ROUNDS; round++) {
      for (const stick of this.sticks) this.putRight(stick);
      this.bendTheRightWay();
      for (const joint of Object.values(this.joints)) this.land(joint);
    }
    for (const { at, was } of Object.values(this.joints)) fastest = Math.max(fastest, at.distanceTo(was));
    this.quiet = fastest < STILL ? this.quiet + STEP : 0;
  }

  putRight({ a, b, long, least }) {
    const from = this.joints[a].at,
      to = this.joints[b].at;
    between.subVectors(to, from);
    const now = between.length() || 0.001,
      wanted = Math.min(long, Math.max(least, now));
    if (wanted === now) return;
    between.multiplyScalar((now - wanted) / now / 2);
    from.add(between);
    to.sub(between);
  }

  facing() {
    const { hipL, hipR, shoulderL, shoulderR } = this.joints;
    up.addVectors(shoulderL.at, shoulderR.at).sub(hipL.at).sub(hipR.at);
    right.subVectors(hipR.at, hipL.at).add(shoulderR.at).sub(shoulderL.at);
    return forward.crossVectors(up, right).normalize();
  }

  /** Knees only bend forward, and elbows back. */
  bendTheRightWay() {
    this.facing();
    LIMBS.forEach(([root, bend, end], i) => {
      const { at } = this.joints[bend],
        a = this.joints[root].at,
        b = this.joints[end].at,
        way = i < 2 ? 1 : -1,
        ahead = (at.dot(forward) - (a.dot(forward) + b.dot(forward)) / 2) * way;
      if (ahead >= 0) return;
      at.addScaledVector(forward, -ahead * way * 0.5);
      a.addScaledVector(forward, ahead * way * 0.25);
      b.addScaledVector(forward, ahead * way * 0.25);
    });
  }

  land({ at, was, thick }) {
    for (const { x, z, radius, top } of this.rocks) {
      const dx = at.x - x,
        dz = at.z - z,
        far = Math.hypot(dx, dz) || 0.001,
        inside = radius + thick - far;
      if (inside <= 0 || at.y > top) continue;
      at.x += (dx / far) * inside;
      at.z += (dz / far) * inside;
    }
    const floor = this.height(at.x, at.z) + thick;
    if (at.y >= floor) return;
    at.y = floor;
    was.x = at.x - (at.x - was.x) * GRIP;
    was.z = at.z - (at.z - was.z) * GRIP;
    was.y = at.y;
  }

  // ------------------------------------------------------------- the bones ---
  layBones() {
    const { figure, joints } = this,
      { bones } = figure,
      { hipL, hipR, shoulderL, shoulderR, head } = joints,
      hips = new THREE.Vector3().addVectors(hipL.at, hipR.at).multiplyScalar(0.5),
      chest = new THREE.Vector3().addVectors(shoulderL.at, shoulderR.at).multiplyScalar(0.5),
      world = {},
      root = figure.quaternion.clone(),
      turnTo = (bone, parent, wanted) => {
        world[bone] = wanted.clone();
        bones[BONE[bone]].quaternion.copy(parent).invert().multiply(wanted);
      };
    figure.updateMatrixWorld(true);
    bones[0].position.copy(figure.inner.worldToLocal(hips.clone()));
    const spine = chest.clone().sub(hips);
    turnTo('hips', root, this.standing(spine, right.subVectors(hipR.at, hipL.at)));
    turnTo('torso', world.hips, this.standing(spine, right.subVectors(shoulderR.at, shoulderL.at)));
    turnTo(
      'head',
      world.torso,
      this.standing(head.at.clone().sub(chest), right.subVectors(shoulderR.at, shoulderL.at)),
    );
    for (const [bone, from, to, parent] of LAID) {
      between.subVectors(joints[to].at, joints[from].at).normalize();
      between.applyQuaternion(turned.copy(world[parent]).invert());
      const bent = bones[BONE[bone]].quaternion.setFromUnitVectors(this.toBone[bone], between);
      world[bone] = world[parent].clone().multiply(bent);
    }
    bones[BONE.footL].rotation.set(0, 0, -0.5);
    bones[BONE.footR].rotation.set(0, 0, -0.35);
  }

  /** The turn that puts y along `upward` and z as near `across` as it goes. */
  standing(upward, across) {
    const y = upward.clone().normalize(),
      x = new THREE.Vector3().crossVectors(y, across).normalize(),
      z = new THREE.Vector3().crossVectors(x, y);
    return new THREE.Quaternion().setFromRotationMatrix(basis.makeBasis(x, y, z));
  }
}
