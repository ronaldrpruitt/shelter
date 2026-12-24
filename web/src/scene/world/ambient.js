// Life in the still parts of the scene: vented steam, wandering dust devils, and the odd thing falling from the sky.
import { air } from '../air.js';
import { FULL_TURN, jitter, randomBetween } from '../maths.js';

const VENT_EVERY = 0.16, // seconds
  STEAM = { life: 2.8, from: 0.22, to: 1.7, a: 0.3, c: [0.95, 0.9, 0.86] },
  FALL_SECONDS = 3.4,
  HEAD = { life: 1.6, from: 3.4, to: 0.8, a: 0.8, c: [7, 4.4, 2.4] },
  TAIL = { ...HEAD, c: [2.4, 1.1, 0.5] },
  IMPACT = { life: 4, from: 3, to: 14, a: 0.4 };
/** Where the steam comes out, in each building's own frame. */
const VENTS = {
  LifeSupport: [0.95, 3.1, -0.75],
  FuelPlant: [1.1, 3.6, -0.9],
  Workshop: [1.8, 3.6, -0.9],
};

export class Ambient {
  constructor(world) {
    this.world = world;
    this.untilVent = 0;
    this.untilDevil = 9;
    this.devil = null;
    this.falling = null;
  }

  step(dt) {
    this.untilVent -= dt;
    if (this.untilVent < 0 && !this.world.flight) {
      this.untilVent = VENT_EVERY;
      this.vent();
    }
    this.untilDevil -= dt;
    if (!this.devil && this.untilDevil < 0 && air.uNight.value < 0.2) this.startDevil();
    if (this.devil) this.stepDevil(this.devil, dt);
  }

  vent() {
    const { items, puffs, storm } = this.world,
      wind = 0.5 + storm * 5;
    for (const { kind, ok, build, group, x, z } of items.values()) {
      const vent = VENTS[kind];
      if (!ok || build || !vent || Math.random() < 0.35) continue;
      const cos = Math.cos(group.rotation.y),
        sin = Math.sin(group.rotation.y);
      puffs.add(
        x + vent[0] * cos + vent[2] * sin,
        vent[1],
        z - vent[0] * sin + vent[2] * cos,
        wind + Math.random() * 0.3,
        0.9,
        0.2,
        STEAM,
      );
    }
  }

  startDevil() {
    const angle = 3.4 + Math.random() * 2.4;
    this.devil = {
      x: Math.cos(angle) * 58,
      z: Math.sin(angle) * 58,
      vx: 2 + Math.random() * 2,
      vz: jitter(2),
      left: 14, // seconds
    };
  }

  stepDevil(devil, dt) {
    devil.left -= dt;
    devil.x += devil.vx * dt;
    devil.z += devil.vz * dt;
    if (devil.left < 0) {
      this.devil = null;
      this.untilDevil = randomBetween(25, 65);
      return;
    }
    const ground = this.world.ground.height(devil.x, devil.z);
    for (let i = 0; i < 3; i++) {
      const up = Math.random() * 9,
        angle = Math.random() * FULL_TURN,
        radius = 0.4 + up * 0.17;
      this.world.puffs.add(
        devil.x + Math.cos(angle) * radius,
        ground + up,
        devil.z + Math.sin(angle) * radius,
        -Math.sin(angle) * 4 + devil.vx,
        1.6,
        Math.cos(angle) * 4 + devil.vz,
        { life: 1.1, from: 0.7 + up * 0.1, to: 1.7 + up * 0.2, a: 0.17 },
      );
    }
  }

  /** Something from Earth burning in over the hills. */
  dropMeteor() {
    const angle = 3.7 + Math.random() * 1.8;
    this.falling = { progress: 0, x: Math.cos(angle) * 120, z: Math.sin(angle) * 120 };
  }

  stepMeteor(dt) {
    const { falling } = this;
    if (!falling) return;
    falling.progress += dt / FALL_SECONDS;
    const left = 1 - Math.min(1, falling.progress),
      ground = this.world.ground.height(falling.x, falling.z),
      x = falling.x - left * 110,
      z = falling.z - left * 50;
    if (left > 0) {
      this.trail(x, ground + left * 120, z);
      return;
    }
    this.falling = null;
    this.hit(x, ground + 1, z);
  }

  trail(x, y, z) {
    for (let i = 0; i < 3; i++) {
      const back = i * 0.33;
      this.world.puffs.add(x - back * 1.4, y + back * 1.6, z, 0, 0.4, 0, i ? TAIL : HEAD);
    }
  }

  hit(x, y, z) {
    for (let i = 0; i < 26; i++) {
      const angle = (i / 26) * FULL_TURN;
      this.world.puffs.add(x, y, z, Math.cos(angle) * 9, 3 + Math.random() * 4, Math.sin(angle) * 9, IMPACT);
    }
  }
}
