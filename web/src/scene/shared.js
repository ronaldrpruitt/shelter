// What the terrain and the models have in common: the textures and dials their shaders read.
import { Vector4 } from 'three';

/** Metres covered by the painted ground layer, centred on the base. */
export const PAINT = 84;

export const shared = {
  uDetail: { value: null },
  uGlow: { value: 1 },
  uDust: { value: 0 },
  /** White on the ground in the cold months, 0 to 1. */
  uFrost: { value: 0 },
  uPaint: { value: null },
  uClock: { value: 0 },
  uNightLamps: { value: 0 },
  uGravel: { value: null },
  uGravelC: { value: null },
  uSand: { value: null },
  uRock: { value: null },
  uHull: { value: null },
  /** The red light: x, z, the angle it has turned to, how strong. See siren.js. */
  uSiren: { value: new Vector4() },
};
