// A city, as it stands on the map: towers of stacked discs round a street under glass. It grows with every place
// that is put up there.
import { at, PAINTS, round } from '../hull.js';
import { airlock, bush, dice, FLOOR, footing, glaze } from './shared.js';

const { armour, dark, grey, orange, blue, lamp, heat, printed } = PAINTS;

const GROUND = 21, // metres from the middle to the edge of the slab
  STREET = { half: 2.6, long: 17, high: 3.4 },
  FLOOR_HEIGHT = 1.15;

const ring = (sides, radius, y, { x, z }) => round(sides, radius, y, { x, z });

/** The slab everything stands on, with a line of light round its edge. */
function ground(hull) {
  const sides = 28;
  footing(hull, (y, spread) => round(sides, GROUND + spread, y));
  hull.trace(blue, round(sides, GROUND - 0.4, FLOOR + 0.05), 0.07);
  for (const { x, z } of round(14, GROUND - 1.3, 0)) hull.box(lamp, 0.12, 0.5, 0.12, x, FLOOR + 0.25, z);
}

/** Floors with wide windows, a dark lit joint every few of them, and a crown. */
function tower(hull, spot, { radius, floors, sides = 14, joint = 4, accent = blue }) {
  let y = FLOOR,
    wide = radius;
  const base = [ring(sides, wide * 1.18, y, spot), ring(sides, wide, y + 1, spot)];
  hull.skin(base, (_, i) => (i % 4 === 1 ? 'window' : armour));
  y += 1;
  for (let floor = 0; floor < floors; floor++) {
    const isJoint = floor % joint === joint - 1,
      top = isJoint ? wide * 0.88 : wide,
      rows = [
        ring(sides, wide * (isJoint ? 0.86 : 0.97), y, spot),
        ring(sides, isJoint ? top : wide, y + FLOOR_HEIGHT * 0.66, spot),
        ring(sides, wide * (isJoint ? 1 : 1.04), y + FLOOR_HEIGHT * 0.74, spot),
        ring(sides, wide * 0.97, y + FLOOR_HEIGHT, spot),
      ];
    hull.skin(rows, (row, i) => {
      if (row) return armour;
      if (isJoint) return dark;
      return (i + floor) % 5 === 0 ? grey : 'window';
    });
    if (isJoint) {
      hull.trace(accent, ring(sides, wide * 0.93, y + 0.35, spot), 0.09);
      wide *= 0.86;
    }
    y += FLOOR_HEIGHT;
  }
  crown(hull, spot, { sides, wide, y, accent });
  return y;
}

function crown(hull, spot, { sides, wide, y, accent }) {
  const rows = [
    ring(sides, wide * 0.97, y, spot),
    ring(sides, wide * 1.16, y + 0.35, spot),
    ring(sides, wide * 1.1, y + 0.7, spot),
    ring(sides, wide * 0.6, y + 1.2, spot),
  ];
  hull.skin(rows, (row, i) => (row === 1 ? 'window' : i % 5 === 2 && row === 2 ? orange : armour));
  hull.lid(rows.at(-1), grey);
  hull.trace(accent, ring(sides, wide * 1.18, y + 0.35, spot), 0.07);
}

/** A glass dome with something green in it. */
function garden(hull, spot, radius, roll) {
  const sides = 12;
  hull.skin([ring(sides, radius * 1.12, FLOOR, spot), ring(sides, radius, 0.9, spot)], () => armour);
  hull.lid(ring(sides, radius, 0.9, spot), PAINTS.soil);
  hull.trace(lamp, ring(sides, radius * 1.05, 0.62, spot), 0.05);
  glaze(
    hull,
    [
      [1, 0.9],
      [0.95, 1.6],
      [0.72, 2.4],
      [0.38, 2.9],
      [0.06, 3.05],
    ].map(([wide, y]) => ring(sides, radius * wide, y, spot)),
    { rib: 0.09, isRib: (_, i) => i % 2 === 0 },
  );
  for (let i = 0; i < 9; i++) {
    const angle = i * 2.4,
      out = radius * 0.72 * Math.sqrt(i / 9);
    bush(hull, spot.x + Math.cos(angle) * out, 0.9, spot.z + Math.sin(angle) * out, 0.75, roll);
  }
}

/** The street: a long vault of glass, open at the ends. */
function street(hull) {
  const { half, long, high } = STREET,
    outline = [
      [half, FLOOR],
      [half, high * 0.5],
      [half * 0.72, high * 0.85],
      [0, high],
      [-half * 0.72, high * 0.85],
      [-half, high * 0.5],
      [-half, FLOOR],
    ],
    stations = Array.from({ length: 8 }, (_, i) => -long / 2 + (long * i) / 7);
  glaze(
    hull,
    stations.map((z) => outline.map(([x, y]) => at(x, y, z))),
    { rib: 0.07, isOpen: true },
  );
  for (const z of [stations[0], stations.at(-1)]) {
    const arch = outline.map(([x, y]) => at(x * 1.04, y * 1.03, z));
    arch.forEach((point, i) => i && hull.beam(armour, arch[i - 1], point, 0.34, 0.5));
    arch.forEach(
      (point, i) =>
        i &&
        hull.beam(
          blue,
          arch[i - 1].clone().setY(arch[i - 1].y + 0.2),
          point.clone().setY(point.y + 0.2),
          0.07,
        ),
    );
  }
  hull.box(lamp, half * 1.4, 0.03, long - 0.6, 0, FLOOR + 0.03, 0);
}

/** A wide hall with a lit front: the market is orange, the bar glows like an ember. */
function hall(hull, spot, { radius, high, accent }) {
  const sides = 16,
    rows = [
      ring(sides, radius, FLOOR, spot),
      ring(sides, radius * 0.95, high * 0.6, spot),
      ring(sides, radius * 1.12, high * 0.72, spot),
      ring(sides, radius * 1.08, high * 0.86, spot),
      ring(sides, radius * 0.55, high * 1.15, spot),
    ];
  hull.skin(rows, (row, i) => {
    if (row === 0) return i % 3 === 0 ? armour : 'window';
    return row === 3 && i % 4 === 0 ? orange : armour;
  });
  hull.lid(rows.at(-1), 'window');
  hull.trace(accent, ring(sides, radius * 1.05, high * 0.64, spot), 0.13);
  hull.trace(accent, ring(sides, radius * 0.57, high * 1.18, spot), 0.09);
}

/** Homes round the edge, more of them the bigger it is. */
function homesAround(hull, count, roll) {
  for (let i = 0; i < count; i++) {
    const angle = (i / 11) * Math.PI * 2 + 0.28,
      out = GROUND - 4.4 - roll() * 1.6,
      spot = { x: Math.cos(angle) * out, z: Math.sin(angle) * out };
    tower(hull, spot, {
      radius: 1.35 + roll() * 0.5,
      floors: 2 + Math.floor(roll() * 4),
      sides: 10,
      joint: 3,
      accent: lamp,
    });
  }
}

/** How far it has come: 1 when only the first dome stands, and one more for every place. */
const cityOf = (size) => (hull) => {
  const roll = dice(41);
  ground(hull);
  street(hull);
  tower(hull, { x: 6.8, z: -6.6 }, { radius: 3.1, floors: 6 + size * 2 });
  garden(hull, { x: -7.2, z: 6.8 }, 3.7, roll);
  if (size > 1) hall(hull, { x: -7.4, z: -4.4 }, { radius: 3.9, high: 3.6, accent: orange });
  if (size > 2) hall(hull, { x: 7.2, z: 5.4 }, { radius: 3.1, high: 3, accent: heat });
  if (size > 2) tower(hull, { x: -1.2, z: -12.6 }, { radius: 2.5, floors: 11 });
  if (size > 3) tower(hull, { x: 12.4, z: 0.4 }, { radius: 2.1, floors: 8 });
  homesAround(hull, 3 + size * 2, roll);
  airlock(hull, { z: STREET.long / 2 + 0.7, width: 1.3, height: 1.5, depth: 1 });
};

/** Bare ribs, a crane, and lamps: the first dome is on its way. */
function site(hull) {
  ground(hull);
  const spot = { x: 0, z: 0 },
    levels = [
      [6, FLOOR],
      [5.8, 1.6],
      [5, 3.2],
      [3.4, 4.5],
    ].map(([radius, y]) => ring(14, radius, y, spot));
  levels.forEach((level, i) => {
    hull.trace(i % 2 ? orange : grey, level, 0.12);
    if (i) level.forEach((point, k) => hull.beam(armour, levels[i - 1][k], point, 0.13));
  });
  const mast = at(8.6, FLOOR, -3.4),
    top = at(8.6, 9.4, -3.4);
  hull.beam(orange, mast, top, 0.34);
  hull.beam(orange, at(11.4, 9, -4.2), at(0.4, 9, -0.6), 0.24);
  hull.beam(dark, at(1.6, 9, -1), at(1.6, 5.2, -1), 0.06);
  hull.box(printed, 1.5, 0.4, 1.1, 1.6, 5, -1);
  hull.box(lamp, 0.3, 0.3, 0.3, 8.6, 9.7, -3.4);
  for (const [x, z] of [
    [-9, 6],
    [-10.4, 4.6],
    [9, 8],
  ])
    hull.box(armour, 1.7, 1.1, 1.1, x, 0.6, z);
}

export const cities = {
  City0: site,
  City1: cityOf(1),
  City2: cityOf(2),
  City3: cityOf(3),
  City4: cityOf(4),
};
