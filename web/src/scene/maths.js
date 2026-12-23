// Small sums used all over the scene.

/** A full turn in radians, as rounded when the scenery was laid out. Changing it would move rocks. */
export const FULL_TURN = 6.283;

export const clamp = (value, low, high) => Math.max(low, Math.min(high, value));
export const lerp = (from, to, amount) => from + (to - from) * amount;

/** 0 before `from`, 1 after `to`, an S-curve in between. `from` may be the larger of the two. */
export function smoothstep(from, to, value) {
  const amount = clamp((value - from) / (to - from), 0, 1);
  return amount * amount * (3 - 2 * amount);
}

/** The short way round from one heading to another, -PI to PI. */
export const angleBetween = (from, to) => Math.atan2(Math.sin(to - from), Math.cos(to - from));

/** A random number centred on zero, `width` across. */
export const jitter = (width = 1) => (Math.random() - 0.5) * width;
export const randomBetween = (low, high) => low + Math.random() * (high - low);
export const randomItem = (list) => list[(Math.random() * list.length) | 0];
