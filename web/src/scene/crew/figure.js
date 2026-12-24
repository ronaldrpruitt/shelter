// Anything on two legs that can be posed. What it looks like is up to whoever extends it.
import * as THREE from 'three';
import { FULL_TURN } from '../maths.js';
import { models } from '../models/registry.js';
import { carriedGun } from '../guns.js';
import { makeCrate } from './gear.js';
import { POSES, rest, stride } from './poses.js';
import { ANKLE, BONE, HIP, makeBones, SHIN, SUIT_SCALE, THIGH } from './skeleton.js';

const RUNNING = 0.5, // ground speed at which the stride is at its longest
  EASE_WALKING = 18, // how quickly a body follows its pose, per second
  EASE = 6,
  ACROSS = 1.35, // a gun at rest is held over the chest, pointing up past the left shoulder
  UPWARD = 0.65;

/** How far the lower of a bent knee and a foot is off the ground. */
const footHeight = (thigh, knee) => {
  const kneeHeight = HIP - THIGH * Math.cos(thigh);
  return Math.min(kneeHeight - SHIN * Math.cos(thigh + knee) - ANKLE, kneeHeight - 0.1);
};

/** Feet on the ground, facing +x. */
export class Figure extends THREE.Group {
  constructor(size = 1.15) {
    super();
    this.unit = models.Crew.scale / SUIT_SCALE;
    this.scale.setScalar(size);
    this.bones = makeBones(this.unit);
    this.inner = new THREE.Group();
    this.inner.scale.setScalar(models.Crew.scale);
    this.inner.add(this.bones[0]);
    this.add(this.inner);
    this.skeleton = this.restingSkeleton();
    /** Where in the stride the legs are, and a clock of its own, so no two people move in step. */
    this.phase = Math.random() * 6;
    this.beat = Math.random() * 50;
    this.wanted = {};
    this.pose = null;
    this.crate = makeCrate();
    this.gun = new THREE.Group();
    this.add(this.crate, this.gun);
  }

  /** Taken before anything bends: the shape of a body is given for somebody standing up straight. */
  restingSkeleton() {
    this.bones[0].updateMatrixWorld(true);
    const toBones = this.bones.map((bone) => bone.matrixWorld.clone().invert());
    return new THREE.Skeleton(this.bones, toBones);
  }

  /** Replaces the body. The shape has to be tied to the bones in skeleton.js. */
  setBody(geometry, material) {
    if (this.body) this.inner.remove(this.body);
    this.body = new THREE.SkinnedMesh(geometry, material);
    this.body.bind(this.skeleton, new THREE.Matrix4());
    this.body.castShadow = this.body.receiveShadow = true;
    this.body.frustumCulled = false;
    this.inner.add(this.body);
  }

  /** A gun from the wall, or what everybody is issued. */
  carry(item) {
    const id = item?.id ?? '';
    if (id === this.carried) return;
    const wasCarrying = this.carried;
    this.carried = id;
    if (item) this.setGun(carriedGun(item));
    else if (wasCarrying) this.setGun(this.issuedGun());
  }

  setGun(gun) {
    this.remove(this.gun);
    this.gun = gun;
    this.gun.visible = false;
    this.add(gun);
  }

  /** Eases towards an action. `speed` is ground speed, which drives the legs so feet do not slide. */
  act(name, dt, speed = 0) {
    this.beat += dt;
    const walking = speed > 0.02;
    rest(this.wanted, this.beat);
    if (walking) {
      const groundPerCycle = this.scale.x * SUIT_SCALE * 4 * 0.4 * 0.82;
      this.phase += ((dt * speed) / groundPerCycle) * FULL_TURN;
      stride(this.wanted, this.phase, Math.min(1, speed / RUNNING));
    }
    POSES[name]?.(this.wanted, this.beat);
    this.ease(1 - Math.exp(-dt * (walking ? EASE_WALKING : EASE)));
    this.bend();
    this.hold(name, this.plantFeet());
  }

  ease(amount) {
    const { wanted } = this;
    this.pose ??= { ...wanted };
    for (const angle in wanted) this.pose[angle] += (wanted[angle] - this.pose[angle]) * amount;
  }

  bend() {
    const { pose } = this;
    this.turn('torso', pose.lean, pose.sway);
    this.turn('head', pose.head, pose.tilt, pose.look);
    this.turn('thighL', pose.thL);
    this.turn('shinL', pose.knL);
    this.turn('footL', -(pose.thL + pose.knL) * 0.75);
    this.turn('thighR', pose.thR);
    this.turn('shinR', pose.knR);
    this.turn('footR', -(pose.thR + pose.knR) * 0.75);
    this.turn('armL', pose.arL, pose.spL);
    this.turn('foreL', pose.foL, pose.twL);
    this.turn('armR', pose.arR, pose.spR);
    this.turn('foreR', pose.foR, pose.twR);
  }

  turn(bone, forward, sideways = 0, round = 0) {
    this.bones[BONE[bone]].rotation.set(sideways, round, forward);
  }

  /** Stands on whichever foot or knee is lowest. Returns how far the hips came down. */
  plantFeet() {
    const { thL, knL, thR, knR } = this.pose,
      drop = Math.min(footHeight(thL, knL), footHeight(thR, knR)) + 0.02;
    this.bones[0].position.y = (HIP - drop) / this.unit;
    /** How far the hips came down, in metres. */
    this.sunk = drop * SUIT_SCALE * this.scale.x;
    return drop;
  }

  /** Puts the right thing in their hands. */
  hold(name, drop) {
    const { crate, gun } = this,
      aiming = name === 'aim';
    crate.visible = name === 'carry';
    crate.position.set(0.2, 0.545 - drop * SUIT_SCALE, 0);
    gun.visible = aiming || name === 'watch';
    if (aiming) {
      gun.position.set(0.19, 0.575 - drop * SUIT_SCALE, 0.075);
      gun.rotation.set(0, 0, 0);
    } else {
      gun.position.set(0.15, 0.53 - drop * SUIT_SCALE, 0.01);
      gun.rotation.set(0, ACROSS, UPWARD);
    }
  }
}
