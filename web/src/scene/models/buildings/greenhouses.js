// Where food grows: a vault, a dome, and a dome round a farm that is stacked up in rings.
import * as THREE from 'three';
import { at, PAINTS, round, vaulted } from '../hull.js';
import { airlock, bush, dice, FLOOR, footing, glaze, tree } from './shared.js';

const { armour, dark, grey, orange, blue, grow, soil } = PAINTS;

const VAULT = [
  [-2.45, 0.55],
  [-2.3, 1.3],
  [-1.6, 1.95],
  [-0.6, 2.3],
  [0.6, 2.3],
  [1.6, 1.95],
  [2.3, 1.3],
  [2.45, 0.55],
];

/** A trough of plants with a grow lamp over it. */
function bed(hull, x, from, to, roll) {
  hull.box(grey, 0.72, 0.3, to - from, x, FLOOR + 0.15, (from + to) / 2);
  hull.box(soil, 0.6, 0.04, to - from - 0.1, x, FLOOR + 0.31, (from + to) / 2);
  for (let z = from + 0.25; z < to; z += 0.42) bush(hull, x, FLOOR + 0.32, z, 0.36 + roll() * 0.1, roll);
  hull.box(grow, 0.07, 0.03, to - from - 0.2, x, 1.38, (from + to) / 2);
}

function vault(hull) {
  const long = 2.3,
    stations = [-long, -long * 0.6, -long * 0.2, long * 0.2, long * 0.6, long],
    roll = dice(17);
  const outline = (y, spread) => [
    at(2.55 + spread, y, -long - spread),
    at(2.55 + spread, y, long + spread),
    at(-2.55 - spread, y, long + spread),
    at(-2.55 - spread, y, -long - spread),
  ];
  footing(hull, outline);
  for (const side of [-1, 1]) {
    // a kerb of armour along each side
    const kerb = [
      [side * 2.62, FLOOR],
      [side * 2.62, 0.45],
      [side * 2.45, 0.62],
    ];
    hull.skin(vaulted(side < 0 ? kerb : kerb.reverse(), stations), () => armour, { isOpen: true });
    hull.beam(blue, at(side * 2.5, 0.66, -long), at(side * 2.5, 0.66, long), 0.035);
  }
  glaze(hull, vaulted(VAULT, stations), { isOpen: true, rib: 0.04 });
  stations.forEach((z, i) => {
    const isEnd = i === 0 || i === stations.length - 1;
    const line = VAULT.map(([x, y]) => at(x * 1.015, y * 1.015, z));
    hull.trace(armour, line, isEnd ? 0.17 : 0.11, true);
  });
  for (const end of [-1, 1]) {
    const wall = VAULT.map(([x, y]) => at(x, y, end * long));
    hull.pane(end > 0 ? wall.reverse() : wall);
    hull.box(armour, 4.9, 0.5, 0.12, 0, 0.36, end * long);
    hull.beam(grey, at(-2.35, 1.3, end * long), at(2.35, 1.3, end * long), 0.06);
    for (const x of [-1.3, 1.3]) hull.beam(grey, at(x, 0.6, end * long), at(x, 2.02, end * long), 0.06);
  }
  for (const x of [-1.75, -0.8, 0.8, 1.75]) bed(hull, x, -1.95, Math.abs(x) < 1 ? 1 : 1.95, roll);
  hull.box(orange, 1, 0.08, 0.16, 0, 2.42, -long);
  airlock(hull, { z: 2.96, depth: 1.1, height: 0.95 });
}

/** The low armoured drum that a dome stands on. */
function drum(hull, sides, radius, top) {
  footing(hull, (y, spread) => round(sides, radius + 0.1 + spread, y));
  const rings = [
    [radius, FLOOR],
    [radius + 0.12, top * 0.6],
    [radius - 0.05, top],
  ].map(([r, y]) => round(sides, r, y));
  hull.skin(rings, (row, i) =>
    row === 0 && i % 4 === 0 ? orange : row === 0 && i % 4 === 2 ? 'window' : armour,
  );
  hull.trace(blue, round(sides, radius - 0.06, top + 0.05), 0.045);
  hull.face(soil, round(sides, radius - 0.1, FLOOR + 0.05).reverse());
}

const domed = (sides, radius, foot, high, steps) =>
  Array.from({ length: steps + 1 }, (_, i) => {
    const angle = (i / steps) * Math.PI * 0.46;
    return round(sides, radius * Math.cos(angle), foot + high * Math.sin(angle));
  });

function dome(hull) {
  const sides = 16,
    roll = dice(29);
  drum(hull, sides, 3.35, 0.7);
  const rings = domed(sides, 3.25, 0.7, 2.55, 5);
  glaze(hull, rings, { rib: 0.1, isRib: (row, i) => i % 2 === 0 || row < 3 });
  hull.lid(rings.at(-1));
  // paths cross in the middle, trees round it
  for (const radius of [1.35, 2.25])
    for (const { x, z } of round(radius < 2 ? 7 : 13, radius, 0))
      bush(hull, x, 0.2, z, 0.5 + roll() * 0.14, roll);
  for (const { x, z } of round(5, 1.7, 0)) tree(hull, x, 0.2, z, 1.35 + roll() * 0.5, roll);
  tree(hull, 0, 0.2, 0, 2.3, roll);
  for (const y of [1.5]) hull.trace(grow, round(12, 2.35, y), 0.04);
  airlock(hull, { z: 4.07, depth: 1.2 });
}

/** Rings of plants one above the other round a column, each with its own lamp. */
function stack(hull, roll) {
  hull.add(new THREE.CylinderGeometry(0.42, 0.62, 3.5, 8), grey, 0, 1.8, 0);
  for (const [radius, y] of [
    [2.1, 0.75],
    [1.75, 1.65],
    [1.3, 2.5],
    [0.85, 3.3],
  ]) {
    hull.skin([round(12, radius - 0.12, y - 0.14), round(12, radius, y)], () => armour);
    hull.face(dark, round(12, radius - 0.12, y - 0.14));
    hull.face(soil, round(12, radius, y).reverse());
    hull.trace(grow, round(12, radius - 0.16, y - 0.17), 0.04);
    const plants = Math.round(radius * 6.5);
    for (const { x, z } of round(plants, radius - 0.2, 0)) bush(hull, x, y, z, 0.32 + roll() * 0.08, roll);
  }
}

function farm(hull) {
  const sides = 16,
    roll = dice(43);
  drum(hull, sides, 3.55, 0.95);
  const rings = domed(sides, 3.42, 0.95, 3.45, 6),
    isPetal = (row, i) => row < 3 && i % 4 === 1;
  hull.skin(rings, (row, i) => (isPetal(row, i) ? armour : 'glass'));
  rings.slice(0, -1).forEach((ring, row) => {
    hull.trace(grey, ring, 0.04);
    ring.forEach((point, i) => {
      if (i % 2 === 1 || row < 4) hull.beam(armour, point, rings[row + 1][i], 0.1, 0.09);
    });
  });
  hull.lid(rings.at(-1));
  hull.trace(blue, round(sides, 0.62, 4.42), 0.05);
  stack(hull, roll);
  for (const { x, z } of round(15, 2.85, 0)) bush(hull, x, 0.2, z, 0.5, roll);
  airlock(hull, { z: 4.2, depth: 1.2 });
}

/** How each is drawn. */
export const greenhouses = {
  Greenhouse1: vault,
  Greenhouse2: dome,
  Greenhouse3: farm,
};
