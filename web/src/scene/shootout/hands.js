// What you see of yourself: the gun you really own and the arms that hold it, and how they move.
import * as THREE from 'three';
import { jitter, smoothstep } from '../maths.js';
import { GUNS } from '../../content/guns.js';
import { buildCollected } from '../guns.js';
import { buildArms } from './arms.js';
import { buildGun } from './gun.js';
import { surfaces } from './surfaces.js';

const HOLD = [0.078, -0.128, -0.42], // right, up, ahead of the eyes
  AT_ARMS_LENGTH = [-0.022, 0.018, -0.17], // how much further out a pistol is held
  UNDER_THE_GRIP = [-0.285, -0.062, 0.004], // where the left hand holds a pistol
  STIFF = 210, // the spring a shot pushes against
  DAMPED = 17,
  PUSH = [0.95, 5.6, 2.2]; // how hard: back, muzzle up, and sideways

/** 0 outside a stretch of time, 1 in the middle of it, easing in and out. */
const during = (share, from, to, ease = 0.08) =>
  smoothstep(from, from + ease, share) * (1 - smoothstep(to - ease, to, share));

/** Something on a spring: pushed by every shot, pulled back in between. */
class Spring {
  constructor() {
    this.at = 0;
    this.speed = 0;
  }
  push(amount) {
    this.speed += amount;
  }
  step(dt) {
    const steps = Math.ceil(dt / 0.008),
      small = dt / steps;
    for (let i = 0; i < steps; i++) {
      this.speed += (-STIFF * this.at - DAMPED * this.speed) * small;
      this.at += this.speed * small;
    }
  }
}

export class Hands {
  constructor(group, shooter, renderer) {
    const looks = surfaces(renderer);
    this.root = new THREE.Group();
    this.held = new THREE.Group();
    this.gun = shooter.gun
      ? buildCollected(shooter.gun, looks.metal)
      : buildGun(Math.min(3, shooter.weapon || 0), looks);
    const isPistol = shooter.gun && GUNS[shooter.gun.id].family === 'pistol';
    this.support = isPistol ? UNDER_THE_GRIP : [0, 0, 0];
    this.hold = HOLD.map((at, i) => at + (isPistol ? AT_ARMS_LENGTH[i] : 0));
    const { right, left } = buildArms(shooter, looks);
    this.left = left;
    this.held.add(this.gun, right, left);
    this.root.add(this.held);
    this.root.traverse((part) => (part.frustumCulled = false));
    group.add(this.root);
    [this.back, this.rise, this.twist] = [new Spring(), new Spring(), new Spring()];
    this.low = 0;
    this.time = 0;
    this.lag = { yaw: 0, pitch: 0 };
  }

  fire(strength) {
    const [back, rise, twist] = PUSH;
    this.back.push(back * strength);
    this.rise.push(rise * strength);
    this.twist.push(jitter(twist * 2) * strength);
  }

  /** Follows the eyes a moment late, breathes and kicks. `reload`: 0 to 1 while a magazine is changed. */
  step(dt, camera, { turn, tilt, isDucked, reload, ammo }) {
    this.time += dt;
    for (const spring of [this.back, this.rise, this.twist]) spring.step(dt);
    this.low += ((isDucked ? 1 : 0) - this.low) * Math.min(1, dt * 9);
    this.lag.yaw += (turn * 0.9 - this.lag.yaw) * Math.min(1, dt * 10);
    this.lag.pitch += (tilt * 0.9 - this.lag.pitch) * Math.min(1, dt * 10);
    this.root.position.copy(camera.position);
    this.root.quaternion.copy(camera.quaternion);
    this.place(during(reload, 0, 1, 0.16));
    this.swapMagazine(reload);
    this.gun.counter?.show(reload > 0 ? '--' : String(ammo));
    this.root.updateMatrixWorld(true);
  }

  place(open) {
    const [right, up, ahead] = this.hold,
      breath = Math.sin(this.time * 1.7) * 0.002;
    this.held.position.set(
      right - this.lag.yaw - open * 0.018,
      up + breath - this.lag.pitch - this.low * 0.05 + open * 0.034,
      ahead + this.back.at,
    );
    this.held.rotation.set(0, Math.PI / 2, 0);
    this.held.rotateY(this.lag.yaw);
    this.held.rotateZ(this.rise.at * 0.55 - this.low * 0.16 + open * 0.24);
    this.held.rotateX(this.twist.at * 0.3 - open * 0.55);
  }

  /** The left hand takes the empty one down out of sight and comes back up with a full one. */
  swapMagazine(reload) {
    const { left, gun } = this,
      reach = during(reload, 0.06, 0.94, 0.12),
      away = during(reload, 0.24, 0.72, 0.15);
    const [along, up, aside] = this.support;
    left.position.set(along - 0.135 * reach, up - 0.055 * reach - 0.26 * away, aside - 0.012 * reach);
    left.rotation.z = -0.1 * reach;
    gun.magazine.position.y = -0.026 - 0.26 * away;
    // it clicks home, and the whole gun feels it
    const isHome = reload > 0.74;
    if (isHome && !this.wasHome) this.rise.push(1.7);
    this.wasHome = isHome;
  }

  /** Where shots leave from, in the world. */
  muzzle(into) {
    return this.gun.muzzle.getWorldPosition(into);
  }
}
