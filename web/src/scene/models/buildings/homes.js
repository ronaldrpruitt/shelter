// Where people live, in three sizes: a landed pod, a disc on a low plinth, and two discs under a glass garden.
import { at, PAINTS, round } from '../hull.js';
import { airlock, bush, dice, FLOOR, footing, glaze, tree } from './shared.js';

const { armour, dark, grey, orange, blue, lamp, printed, soil } = PAINTS;

/** Rings from [radius, y] pairs. */
const lathe = (sides, line) => line.map(([radius, y]) => round(sides, radius, y));

/** Light all the way round, just under an edge. */
const halo = (hull, sides, radius, y, look = blue, thick = 0.04) =>
  hull.trace(look, round(sides, radius, y), thick);

function pod(hull) {
  const sides = 12;
  footing(hull, (y, spread) => round(sides, 2.3 + spread, y));
  const rings = lathe(sides, [
    [2.12, FLOOR],
    [2.42, 0.55],
    [2.42, 0.92],
    [2.24, 0.98],
    [2.24, 1.42],
    [2.5, 1.48],
    [2.36, 1.8],
    [1.7, 2.3],
    [0.85, 2.55],
  ]);
  const rows = [armour, armour, null, 'window', null, armour, armour, armour];
  hull.skin(rings, (row, i) =>
    row === 1 && i % 6 === 0 ? orange : row === 7 && i % 3 === 0 ? grey : rows[row],
  );
  hull.lid(rings.at(-1), 'window');
  halo(hull, sides, 2.28, 0.98);
  halo(hull, sides, 0.88, 2.58, armour, 0.09);
  airlock(hull, { z: 2.96, depth: 1.2 });
}

/** A wide disc with a band of windows leaning outwards round its edge. */
function disc(hull, sides, radius, y) {
  const rings = lathe(sides, [
    [radius * 0.72, y],
    [radius * 0.95, y + 0.32],
    [radius * 0.93, y + 0.4],
    [radius * 0.99, y + 0.86],
    [radius * 1.03, y + 0.92],
    [radius, y + 1.12],
    [radius * 0.76, y + 1.42],
  ]);
  const rows = [armour, null, 'window', null, armour, armour];
  hull.skin(rings, (row, i) => (row === 0 && i % 4 === 1 ? grey : rows[row]));
  halo(hull, sides, radius * 0.955, y + 0.37);
  return rings.at(-1);
}

/** What a disc stands on: slanting walls, and a lit gap between the two. */
function plinth(hull, sides, radius, top) {
  footing(hull, (y, spread) => round(sides, radius + 0.1 + spread, y));
  const rings = lathe(sides, [
    [radius, FLOOR],
    [radius * 0.86, top - 0.35],
    [radius * 0.76, top - 0.28],
    [radius * 0.7, top + 0.12],
  ]);
  hull.skin(rings, (row, i) => [i % 4 === 2 ? 'window' : armour, dark, 'window'][row]);
}

/** Slanting legs from the ground to the edge of a disc. */
function buttresses(hull, count, foot, high, edge) {
  for (let i = 0; i < count; i++) {
    const angle = ((i + 0.5) / count) * Math.PI * 2,
      [cos, sin] = [Math.cos(angle), Math.sin(angle)],
      on = (radius, y, aside) => at(cos * radius - sin * aside, y, sin * radius + cos * aside),
      side = (aside) => [
        on(foot, -0.2, aside),
        on(foot, 0.35, aside),
        on(edge + 0.16, high, aside),
        on(edge - 0.3, high, aside),
        on(foot - 0.75, -0.2, aside),
      ],
      [left, right] = [side(-0.17), side(0.17)];
    hull.face(armour, left);
    hull.face(armour, [...right].reverse());
    left.forEach((corner, k) => {
      const next = (k + 1) % left.length;
      hull.face(k === 1 ? grey : armour, [left[next], corner, right[k], right[next]]);
    });
    hull.beam(lamp, on(foot + 0.02, 0.45, 0), on(edge + 0.18, high - 0.15, 0), 0.03);
  }
}

function house(hull) {
  const sides = 16;
  plinth(hull, sides, 3.25, 1.6);
  const roof = disc(hull, sides, 3.6, 1.6),
    crown = lathe(sides, [
      [2.2, 3.4],
      [1.25, 3.62],
    ]);
  hull.skin([roof, ...crown], (row, i) => (row === 0 && i % 4 === 0 ? 'window' : armour));
  hull.lid(crown.at(-1), null);
  glaze(hull, [round(sides / 2, 1.1, 3.62), round(sides / 2, 0.95, 3.95), round(sides / 2, 0.45, 4.2)], {
    rib: 0.07,
  });
  halo(hull, sides, 1.24, 3.68, lamp);
  buttresses(hull, 4, 3.75, 1.95, 3.2);
  airlock(hull, { z: 3.95, depth: 1.3 });
}

function tower(hull) {
  const sides = 16,
    roll = dice(71);
  plinth(hull, sides, 3.4, 1.55);
  const deck = disc(hull, sides, 3.85, 1.55);
  hull.lid(deck, printed);
  for (const { x, z } of round(sides, 2.6, 0)) if (roll() < 0.8) bush(hull, x, 3, z, 0.34, roll);
  const waist = lathe(sides, [
    [2.3, 2.97],
    [2.1, 3.3],
  ]);
  hull.skin(waist, (row, i) => (i % 2 ? 'window' : armour));
  const garden = disc(hull, sides, 2.75, 3.2);
  hull.lid(garden, soil);
  const glass = [
    [2.0, 4.64],
    [1.95, 5.0],
    [1.55, 5.55],
    [0.75, 5.95],
    [0.12, 6.05],
  ].map(([radius, y]) => round(8, radius, y));
  glaze(hull, glass, { rib: 0.08 });
  tree(hull, 0.1, 4.62, 0, 1.15, roll);
  for (const { x, z } of round(5, 1.2, 0)) tree(hull, x, 4.62, z, 0.7 + roll() * 0.2, roll);
  buttresses(hull, 4, 3.9, 1.9, 3.45);
  airlock(hull, { z: 4.1, depth: 1.3 });
}

/** How each is drawn. */
export const homes = { Habitat1: pod, Habitat2: house, Habitat3: tower };
