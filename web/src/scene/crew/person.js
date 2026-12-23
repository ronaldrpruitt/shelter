// Somebody as the scene knows them. The rules keep their own record of each crew member, in `c`.
import { randomBetween } from '../maths.js';

/** What a watching figure looks at: straight out over the hills. */
export const outward = (x, z) => [x * 3, z * 3];

/**
 * todo is a list of steps, done in order:
 *   { leave: door }               come out of a building
 *   { go: [x, z], carry }         walk there
 *   { do: pose, face, t }         stay for t seconds, facing a point
 *   { enter: building id, carry } walk to a door and go in
 */
export const makePerson = (id) => ({
  id,
  out: false,
  todo: [],
  wait: randomBetween(0, 14), // seconds until they think about coming out
  x: 0,
  z: 0,
  heading: 0,
  action: '',
});

/** Somebody who is only ever outside: a guest or a raider. */
export const makeOutsider = (id, figure, [x, z], more) => ({
  id,
  figure,
  x,
  z,
  heading: 0,
  out: true,
  todo: [],
  action: '',
  ...more,
});
