// What is dug in or armoured: barracks, the radiation shelter and the tunnels, and the walkways and lamps between.
import { at, boxed, PAINTS, round, wallOf } from '../hull.js';
import { airlock, dice, FLOOR, footing, glaze } from './shared.js';

const { armour, dark, grey, orange, blue, lamp, heat, rock } = PAINTS;

function barracks(hull, more) {
  footing(hull, (y, spread) => boxed(5.9 + spread * 2, 3.9 + spread * 2, 0.8, y, { nx: 1, nz: 1 }));
  const panels = { nx: 5, nz: 3 };
  const rings = [
    boxed(6, 4, 0.8, FLOOR, panels),
    boxed(5.3, 3.3, 0.75, 0.95, panels),
    boxed(5.15, 3.15, 0.7, 1.02, panels),
    boxed(5.1, 3.1, 0.7, 1.2, panels),
    boxed(5.4, 3.4, 0.75, 1.28, panels),
    boxed(4.5, 2.5, 0.8, 1.75, panels),
  ];
  hull.skin(
    rings,
    (row, i) =>
      row === 0 && wallOf(i, panels) === 'corner' ? orange : [armour, null, 'window', null, armour][row],
    {
      lift: 0.08,
    },
  );
  hull.lid(rings.at(-1), grey);
  hull.trace(heat, boxed(5.3, 3.3, 0.74, 1.24, { nx: 1, nz: 1 }), 0.03);
  if (more) keep(hull);
  else {
    for (const x of [-1.2, 1.2]) hull.box(dark, 0.9, 0.16, 0.9, x, 1.85, -0.1);
    hull.beam(armour, at(1.7, 1.7, -0.7), at(1.7, 2.8, -0.9), 0.07);
    hull.box(heat, 0.08, 0.08, 0.08, 1.7, 2.84, -0.9);
  }
  airlock(hull, { z: 2.35, depth: 1.3 });
}

/** The command post on top of the bigger barracks. */
function keep(hull) {
  const place = { nx: 2, nz: 2, z: -0.1 };
  const rings = [
    boxed(2.6, 1.9, 0.5, 1.75, place),
    boxed(2.3, 1.6, 0.45, 2.1, place),
    boxed(2.7, 2, 0.55, 2.55, place),
    boxed(2.85, 2.15, 0.55, 2.62, place),
    boxed(2.2, 1.5, 0.5, 2.95, place),
  ];
  hull.skin(rings, (row) => [armour, 'window', null, armour][row]);
  hull.lid(rings.at(-1), grey);
  hull.trace(heat, boxed(2.8, 2.1, 0.55, 2.58, { nx: 1, nz: 1, z: -0.1 }), 0.03);
  for (const side of [-1, 1]) {
    const post = [0.55, 0.42, 0.62, 0.45].map((radius, i) =>
      round(6, radius, [1.6, 2, 2.15, 2.4][i], { x: side * 2.05, z: -0.3 }),
    );
    hull.skin(post, (row) => [armour, null, orange][row]);
    hull.lid(post.at(-1), grey);
  }
  const blade = [at(-0.7, 2.95, -0.4), at(-0.7, 3.7, -0.55)];
  hull.beam(armour, ...blade, 0.09);
  hull.box(armour, 0.7, 0.3, 0.06, -0.7, 3.6, -0.5);
}

/** A bank of dug earth. Its edge wanders, the same way every time. */
function bank(hull, line, seed, { sides = 20, front = Infinity } = {}) {
  const roll = dice(seed),
    rings = line.map(([radius, y]) =>
      round(sides, 1, 0).map(({ x, z }) => {
        const far = radius * (0.94 + roll() * 0.12);
        return at(x * far, y + (roll() - 0.5) * 0.12, Math.min(front, z * far));
      }),
    );
  for (let row = 0; row < rings.length - 1; row++)
    for (let i = 0; i < sides; i++) {
      const next = (i + 1) % sides;
      hull.face(rock, [rings[row][i], rings[row + 1][i], rings[row + 1][next]]);
      hull.face(rock, [rings[row][i], rings[row + 1][next], rings[row][next]]);
    }
  hull.face(rock, [...rings.at(-1)].reverse());
}

/** Armour ribs that hold the earth down, from the ground to the top. */
function ribs(hull, count, line) {
  for (let i = 0; i < count; i++) {
    const points = line.map(([radius, y]) => round(count, radius, y)[i]);
    points.slice(1).forEach((point, k) => hull.beam(armour, points[k], point, 0.16, 0.3));
    hull.beam(
      lamp,
      points[0].clone().lerp(points[1], 0.35),
      points[0].clone().lerp(points[1], 0.6),
      0.2,
      0.05,
    );
  }
}

function bunker(hull, more) {
  const high = more ? 1.55 : 1.9;
  bank(
    hull,
    [
      [3.05, -0.3],
      [2.75, 0.6],
      [2.1, high * 0.8],
      [1.5, high],
    ],
    91,
  );
  ribs(hull, 8, [
    [3.05, -0.1],
    [2.72, 0.75],
    [2.1, high * 0.86],
    [1.35, high + 0.08],
  ]);
  const crown = [
    [1.6, high - 0.15],
    [1.65, high + 0.2],
    [1.45, high + 0.28],
    [1.45, high + 0.5],
    [1.65, high + 0.58],
    [1.1, high + 0.9],
  ].map(([radius, y]) => round(8, radius, y));
  hull.skin(crown, (row) => [armour, null, 'window', null, armour][row]);
  hull.lid(crown.at(-1), grey);
  hull.trace(blue, round(8, 1.56, high + 0.24), 0.045);
  if (more) {
    const upper = [
      [0.95, high + 0.9],
      [0.9, high + 1.25],
      [1.2, high + 1.35],
      [0.8, high + 1.7],
    ].map(([radius, y]) => round(8, radius, y));
    hull.skin(upper, (row) => ['window', null, orange][row]);
    hull.lid(upper.at(-1), grey);
  }
  airlock(hull, { z: 3.2, depth: 1.7 });
}

function tunnels(hull, more) {
  bank(
    hull,
    [
      [2.95, -0.3],
      [2.6, 0.7],
      [1.9, 1.5],
      [1, 1.9],
    ],
    57,
    { front: 1.25 },
  );
  // the mouth: frames one behind the other, going down into the hill
  for (const [z, size] of [
    [1.8, 1],
    [1.2, 1.1],
    [0.6, 1.16],
  ]) {
    const arch = [
      [-1.15, -0.2],
      [-1.15, 1.1],
      [-0.65, 1.75],
      [0.65, 1.75],
      [1.15, 1.1],
      [1.15, -0.2],
    ].map(([x, y]) => at(x * size, y * size, z));
    hull.trace(armour, arch, 0.26, true);
    hull.trace(
      blue,
      arch.map((point) =>
        point
          .clone()
          .multiply(at(0.88, 0.9, 1))
          .add(at(0, 0, 0.12)),
      ),
      0.035,
      true,
    );
  }
  hull.cover(dark, [
    at(-1.1, 0, 1.7),
    at(1.1, 0, 1.7),
    at(1.1, 1.1, 1.7),
    at(0.62, 1.7, 1.7),
    at(-0.62, 1.7, 1.7),
    at(-1.1, 1.1, 1.7),
  ]);
  for (const [x, z] of [
    [-1.3, -0.9],
    [1.3, -0.7],
  ]) {
    const well = (radius, y) => round(8, radius, y, { x, z });
    hull.skin([well(0.75, 1), well(0.6, 1.95)], (row, i) => (i % 4 === 0 ? orange : armour));
    if (more) glaze(hull, [well(0.58, 1.95), well(0.5, 2.25), well(0.2, 2.5)], { rib: 0.05 });
    else hull.lid(well(0.6, 1.95), 'window');
    hull.trace(blue, well(0.62, 1.98), 0.035);
  }
  if (more)
    ribs(hull, 6, [
      [2.95, -0.1],
      [2.6, 0.8],
      [1.9, 1.58],
      [0.9, 2],
    ]);
  airlock(hull, { z: 2.05, depth: 0.4 });
}

/** A metre of walkway, along x: eight plates round a passage, and a collar where it meets the next. */
function walkway(hull, isWindowed) {
  const sides = 8,
    section = (x, radius) =>
      round(sides, radius, 0).map(({ x: across, z: up }) => at(x, 0.74 + up * 0.94, across));
  const flank = isWindowed ? 'window' : armour,
    looks = [armour, armour, armour, flank, grey, grey, grey, flank];
  hull.skin([section(0.05, 0.62), section(0.95, 0.62)], (row, i) => looks[i]);
  hull.skin(
    [section(-0.05, 0.6), section(-0.02, 0.69), section(0.08, 0.69), section(0.1, 0.6)],
    () => armour,
    {
      gap: 0.004,
      lift: 0.008,
      bevel: 0.004,
    },
  );
  for (const side of [-1, 1]) hull.beam(blue, at(0.1, 0.5, side * 0.63), at(1, 0.5, side * 0.63), 0.03);
}

/** A blade that leans over what it lights. The lamp hangs 2.5 metres up. */
function mast(hull) {
  hull.box(grey, 0.34, 0.14, 0.34, 0, 0.03, 0);
  hull.beam(armour, at(0, 0, -0.1), at(0, 1.7, -0.14), 0.1, 0.13);
  hull.beam(armour, at(0, 1.68, -0.14), at(0, 2.58, 0.05), 0.09, 0.12);
  hull.beam(dark, at(0, 2.58, 0), at(0, 2.58, 0.34), 0.07, 0.24);
  hull.box(lamp, 0.18, 0.03, 0.28, 0, 2.53, 0.17);
  hull.box(blue, 0.02, 0.5, 0.02, 0, 0.9, -0.04);
}

/** How each is drawn. */
export const shelters = {
  Barracks1: (hull) => barracks(hull, false),
  Barracks2: (hull) => barracks(hull, true),
  RadiationShelter1: (hull) => bunker(hull, false),
  RadiationShelter2: (hull) => bunker(hull, true),
  Tunnels1: (hull) => tunnels(hull, false),
  Tunnels2: (hull) => tunnels(hull, true),
  TubeA: (hull) => walkway(hull, false),
  TubeB: (hull) => walkway(hull, true),
  Mast: mast,
};
