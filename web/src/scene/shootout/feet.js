// Moving about in a shootout: how fast, how far, and round the rocks instead of through them.
import { clamp } from '../maths.js';

const RUN = 2.7, // metres a second
  CROUCHED = 0.4, // of that
  BACKWARDS = 0.65,
  QUICK = 9, // how fast somebody gets going and stops
  WAIST = 0.32, // metres round a body
  STRIDE = 7.5,
  BOB = 0.028,
  FARTHEST = 9; // metres from where it began

export class Feet {
  constructor({ x, z }, rocks) {
    this.start = { x, z };
    this.rocks = rocks;
    this.x = x;
    this.z = z;
    /** What the thumb or the keys ask for: -1 to 1 each. */
    this.wanted = { ahead: 0, right: 0 };
    this.going = { ahead: 0, right: 0 };
    this.stride = 0;
  }

  get speed() {
    return Math.hypot(this.going.ahead, this.going.right);
  }

  get isRunning() {
    return this.speed > 0.5;
  }

  /** How far up or down the eyes are from the step just taken. */
  get bob() {
    return Math.sin(this.stride) * BOB * Math.min(1, this.speed);
  }

  ask(ahead, right) {
    const long = Math.max(1, Math.hypot(ahead, right));
    this.wanted = { ahead: clamp(ahead / long, -1, 1), right: clamp(right / long, -1, 1) };
  }

  step(dt, yaw, isDucked) {
    const { going, wanted } = this,
      catchUp = Math.min(1, dt * QUICK);
    going.ahead += (wanted.ahead * (wanted.ahead < 0 ? BACKWARDS : 1) - going.ahead) * catchUp;
    going.right += (wanted.right - going.right) * catchUp;
    const pace = RUN * (isDucked ? CROUCHED : 1) * dt;
    this.x += (Math.cos(yaw) * going.ahead - Math.sin(yaw) * going.right) * pace;
    this.z += (Math.sin(yaw) * going.ahead + Math.cos(yaw) * going.right) * pace;
    this.stride += dt * STRIDE * Math.min(1, this.speed) * (isDucked ? 0.6 : 1);
    for (const { x, z, radius } of this.rocks) this.keepAway(x, z, radius + WAIST);
    this.stayNear();
  }

  keepAway(x, z, distance) {
    const dx = this.x - x,
      dz = this.z - z,
      far = Math.hypot(dx, dz) || 0.001;
    if (far >= distance) return;
    this.x = x + (dx / far) * distance;
    this.z = z + (dz / far) * distance;
  }

  stayNear() {
    const { x, z } = this.start,
      far = Math.hypot(this.x - x, this.z - z);
    if (far <= FARTHEST) return;
    this.x = x + ((this.x - x) / far) * FARTHEST;
    this.z = z + ((this.z - z) / far) * FARTHEST;
  }
}
