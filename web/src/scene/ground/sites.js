// Each landing site gets its own ground, and its own horizon.
import { smoothstep } from '../maths.js';
import { fbm, noise } from '../noise.js';

export const LOOKS = {
  utopia: { hills: 0.8, craters: 9, rocks: 1, tint: [1, 1, 1] },
  hellas: { hills: 0.9, craters: 16, rocks: 0.8, tint: [1.04, 0.97, 0.92] },
  valles: { hills: 2.1, craters: 4, rocks: 1.5, tint: [1.0, 0.88, 0.8] },
  tharsis: { hills: 1.3, craters: 5, rocks: 1.8, tint: [0.78, 0.76, 0.8] },
};

/** Low hills, and a few flat-topped mesas standing among them. */
function lowHills(x, z, distance, offsetX, offsetZ) {
  return (
    smoothstep(130, 360, distance) * (Math.max(0, fbm(x * 0.008 + offsetX, z * 0.008, 5) - 0.42) * 118) +
    smoothstep(210, 260, distance) * smoothstep(0.5, 0.56, noise(x * 0.009 + offsetZ, z * 0.009)) * 17
  );
}

/** The far wall of a very large basin. */
function basinRim(x, z, distance, offsetX) {
  return (
    smoothstep(130, 420, distance) *
    (6 + fbm(x * 0.009 + offsetX, z * 0.009, 5) * 72) *
    (0.75 + 0.25 * noise(x * 0.02, z * 0.02))
  );
}

/** Canyon walls that climb away in three steps. */
function canyonWalls(x, z, distance, offsetX, offsetZ) {
  const fromFloor =
      Math.abs(z + 25 + (fbm(x * 0.008 + offsetX, z * 0.004, 4) - 0.5) * 150) +
      (fbm(x * 0.03, z * 0.03 + offsetZ, 4) - 0.5) * 46,
    steps =
      smoothstep(95, 140, fromFloor) * 25 +
      smoothstep(165, 184, fromFloor) * 15 +
      smoothstep(232, 250, fromFloor) * 17;
  return steps * smoothstep(60, 120, distance) * (0.88 + 0.24 * fbm(x * 0.05, z * 0.05, 3));
}

/** One huge volcano with a sunken top, over broken lava fields. */
function volcano(x, z, distance, offsetX) {
  const fromPeak = Math.hypot(x - 90, z + 560),
    cone = Math.max(0, 1 - fromPeak / 430);
  return (
    Math.min(cone ** 1.5 * 150, 100 - Math.max(0, 55 - fromPeak) * 0.3) * smoothstep(110, 200, distance) +
    smoothstep(90, 200, distance) * Math.abs(fbm(x * 0.012 + offsetX, z * 0.012, 4) - 0.5) * 34
  );
}

/** What stands on the horizon: height at a point, by site. */
export const HORIZONS = { utopia: lowHills, hellas: basinRim, valles: canyonWalls, tharsis: volcano };
export const noHorizon = () => 0;
