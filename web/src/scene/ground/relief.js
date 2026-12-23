// The shape of the land: how high the ground is at any point.
import { FULL_TURN, smoothstep } from '../maths.js';
import { fbm, noise } from '../noise.js';
import { HORIZONS, noHorizon } from './sites.js';

/** 0 where the base stands, on flat ground, to 1 out in the hills. */
export const wildness = (x, z) => smoothstep(21, 40, Math.hypot(x * 1.12, (z + 4) * 0.8));

/** Keeps the side the camera usually looks from low: 1 is untouched. */
const cameraLane = (x, z) =>
  1 -
  0.85 *
    smoothstep(12, 34, z) *
    (1 - smoothstep(30, 62, Math.abs(x + z * 0.45))) *
    (1 - smoothstep(100, 150, z));

function makeCrater(random) {
  const angle = random() * FULL_TURN,
    distance = 34 + random() * 60,
    radius = 3 + random() * random() * 12;
  return { x: Math.cos(angle) * distance, z: Math.sin(angle) * distance, radius, depth: radius * 0.17 };
}

export class Relief {
  constructor(siteId, look, random) {
    this.hills = look.hills;
    this.offsetX = random() * 500;
    this.offsetZ = random() * 500;
    this.craters = Array.from({ length: look.craters }, () => makeCrater(random));
    this.horizon = HORIZONS[siteId] || noHorizon;
    this.clearing = this.findClearing();
  }

  height(x, z) {
    const { clearing } = this,
      natural = this.natural(x, z),
      levelling = 1 - smoothstep(7, 15, Math.hypot(x - clearing.x, z - clearing.z));
    if (!levelling) return natural;
    return natural + (clearing.h + (natural - clearing.h) * 0.12 - natural) * levelling;
  }

  /** The ground before anything is levelled for a landing. */
  natural(x, z) {
    const { offsetX, offsetZ } = this,
      wild = wildness(x, z),
      lane = cameraLane(x, z),
      swell = lane * (fbm(x * 0.022 + offsetX, z * 0.022 + offsetZ, 4) - 0.42) * 13 * this.hills,
      ridge = (1 - Math.abs(fbm(x * 0.05 + offsetZ, z * 0.05 + offsetX, 4) * 2 - 1)) ** 3 * 2.6 * this.hills;
    const hills =
      wild * (swell + lane * ridge * smoothstep(0.3, 0.6, noise(x * 0.03 + offsetX, z * 0.03))) +
      (fbm(x * 0.3 + offsetX, z * 0.3, 3) - 0.5) * (0.12 + 0.5 * wild);
    const far = lane * this.horizon(x, z, Math.hypot(x, z), offsetX, offsetZ);
    return (
      this.withCraters(hills, x, z, wild) -
      0.04 +
      (far > 0.01 ? far * (0.62 + 0.5 * this.gully(x, z) ** 2.5) : far)
    );
  }

  /** Ridges and gullies cut into every slope. */
  gully(x, z) {
    return 1 - Math.abs(fbm(x * 0.021 + this.offsetZ, z * 0.021 + this.offsetX, 5) * 2 - 1);
  }

  /** A bowl with a raised rim for each crater the point is in or near. */
  withCraters(height, x, z, wild) {
    for (const crater of this.craters) {
      const out = Math.hypot(x - crater.x, z - crater.z) / crater.radius;
      if (out >= 2.2) continue;
      const bowl = out < 1 ? out * out - 1 : 0,
        rim = 0.4 * Math.exp(-(((out - 1.02) / 0.24) ** 2));
      height += wild * crater.depth * (bowl + rim);
    }
    return height;
  }

  /** The most level place out in the wild, for expeditions to stop at. */
  findClearing() {
    let clearing = null,
      least = 1e9;
    for (let i = 0; i < 40; i++) {
      const angle = 2.5 + ((i % 20) / 20) * 4.4,
        distance = i < 20 ? 66 : 80,
        x = Math.cos(angle) * distance,
        z = Math.sin(angle) * distance,
        h = this.natural(x, z),
        roughness = this.roughness(x, z, h);
      if (roughness < least) {
        least = roughness;
        clearing = { x, z, h };
      }
    }
    return clearing;
  }

  roughness(x, z, h) {
    let sum = Math.abs(h) * 0.5;
    for (let i = 0; i < 8; i++)
      sum += Math.abs(this.natural(x + Math.cos(i * 0.785) * 8, z + Math.sin(i * 0.785) * 8) - h);
    return sum;
  }
}
