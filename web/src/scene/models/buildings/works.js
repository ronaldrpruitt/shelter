// Where things are made and mended: workshops and laboratories, the infirmary, and the bay for vehicles.
import * as THREE from 'three';
import { at, boxed, PAINTS, round, vaulted, wallOf } from '../hull.js';
import { cutOut } from '../kit.js';
import { airlock, FLOOR, footing } from './shared.js';

const { armour, dark, grey, orange, blue, lamp, window: glazing } = PAINTS;
/** What a paint is called when it goes on as a window. */
const WINDOW = 'window';

/** Walls and a roof from [width, depth, cut, y] lines. `lookOf(row, wall, i)` as for `skin`. */
function block(hull, lines, lookOf, panels = {}) {
  const rings = lines.map(([width, depth, cut, y]) => boxed(width, depth, cut, y, panels));
  hull.skin(rings, (row, i) => lookOf(row, wallOf(i, panels), i));
  return rings.at(-1);
}

/** An angular chimney that leans back, with light in its mouth. */
function intake(hull, x, z, high, wide = 0.7) {
  const rings = [
    boxed(wide * 1.3, wide * 1.3, 0.14, 1.6, { nx: 1, nz: 1, x, z }),
    boxed(wide, wide, 0.12, high - 0.4, { nx: 1, nz: 1, x, z }),
    boxed(wide * 1.2, wide * 1.2, 0.16, high - 0.3, { nx: 1, nz: 1, x, z }),
    boxed(wide * 1.1, wide * 1.1, 0.16, high, { nx: 1, nz: 1, x, z }),
  ];
  hull.skin(rings, (row) => [armour, dark, orange][row]);
  hull.lid(rings.at(-1), null);
  hull.box(lamp, wide * 0.5, 0.02, wide * 0.5, x, high + 0.01, z);
}

/** Fins that give off heat, along x. */
function fins(hull, x, y, z, count) {
  for (let i = 0; i < count; i++) hull.box(grey, 0.05, 0.3, 0.9, x + i * 0.16, y + 0.12, z);
  hull.box(dark, count * 0.16 + 0.1, 0.06, 1, x + (count - 1) * 0.08, y, z);
}

/** A jointed arm that reaches over the edge of a roof. */
function arm(hull, x, y, z) {
  const [shoulder, elbow, wrist, hand] = [
    at(x, y + 0.25, z),
    at(x - 0.5, y + 1.15, z + 0.3),
    at(x + 0.6, y + 1.5, z + 1.2),
    at(x + 0.75, y + 0.95, z + 1.5),
  ];
  hull.add(new THREE.CylinderGeometry(0.3, 0.38, 0.3, 10), dark, x, y + 0.12, z);
  hull.beam(orange, shoulder, elbow, 0.2, 0.16);
  hull.beam(orange, elbow, wrist, 0.15, 0.13);
  hull.beam(grey, wrist, hand, 0.09);
  for (const joint of [shoulder, elbow, wrist])
    hull.add(new THREE.CylinderGeometry(0.15, 0.15, 0.26, 12).rotateX(Math.PI / 2), dark, ...joint.toArray());
  hull.box(blue, 0.1, 0.05, 0.1, ...hand.toArray());
}

function shop(hull) {
  footing(hull, (y, spread) => boxed(4.9 + spread * 2, 3.9 + spread * 2, 0.6, y, { nx: 1, nz: 1 }));
  const roof = block(
    hull,
    [
      [4.7, 3.7, 0.6, FLOOR],
      [5, 4, 0.65, 0.7],
      [4.85, 3.85, 0.62, 0.78],
      [4.85, 3.85, 0.62, 1.2],
      [5, 4, 0.65, 1.28],
      [4.7, 3.7, 0.7, 1.9],
      [3.5, 2.5, 0.6, 2.4],
    ],
    (row, wall) =>
      row === 2 && wall !== 'corner' ? WINDOW : [armour, dark, armour, dark, armour, armour][row],
    { nx: 5, nz: 3 },
  );
  hull.lid(roof, grey);
  hull.trace(blue, boxed(4.94, 3.94, 0.63, 0.74, { nx: 1, nz: 1 }));
  intake(hull, 2 - 0.35, -0.9, 3.4);
  fins(hull, -1.4, 2.5, -0.3, 8);
  airlock(hull, { z: 2.3, width: 1.5, height: 1.25, depth: 1 });
}

function factory(hull) {
  footing(hull, (y, spread) => boxed(5.2 + spread * 2, 4.2 + spread * 2, 0.7, y, { nx: 1, nz: 1 }));
  const deck = block(
    hull,
    [
      [5, 4, 0.7, FLOOR],
      [5.3, 4.3, 0.75, 0.75],
      [5.1, 4.1, 0.72, 0.83],
      [5.1, 4.1, 0.72, 1.35],
      [5.35, 4.35, 0.75, 1.43],
      [5, 4, 0.75, 1.95],
    ],
    (row, wall, i) =>
      row === 2 && wall !== 'corner'
        ? WINDOW
        : row === 0 && i % 5 === 0
          ? orange
          : [armour, dark, armour, dark, armour][row],
    { nx: 5, nz: 4 },
  );
  hull.lid(deck, grey);
  hull.trace(blue, boxed(5.24, 4.24, 0.73, 0.79, { nx: 1, nz: 1 }));
  // the hall on top, its glass roof leaning to the light
  const hall = [
    [-2.1, 1.95],
    [-2.1, 3.1],
    [-1.75, 3.45],
    [0.5, 2.9],
    [0.9, 1.95],
  ];
  const stations = [-1.75, -0.95, -0.15, 0.65];
  hull.skin(vaulted(hall, stations), (row, i) => (i === 2 ? WINDOW : armour), { isOpen: true });
  for (const [end, z] of [
    [-1, -1.75],
    [1, 0.65],
  ]) {
    const wall = hall.map(([x, y]) => at(x, y, z));
    hull.cover(armour, end > 0 ? wall.reverse() : wall);
  }
  hull.beam(lamp, at(-2.13, 3.12, -1.7), at(-2.13, 3.12, 0.6), 0.04);
  intake(hull, 2, -0.9, 3.5, 0.75);
  arm(hull, 1.5, 1.98, 0.6);
  airlock(hull, { z: 2.45, width: 1.5, height: 1.25, depth: 1 });
}

/** A ring held up in the air: sensors, and the sign of a laboratory. */
function sensorRing(hull, radius, y, foot, legs = 3) {
  const rings = [
    [radius, y - 0.09],
    [radius + 0.14, y],
    [radius, y + 0.09],
    [radius - 0.14, y],
    [radius, y - 0.09],
  ].map(([r, height]) => round(24, r, height));
  hull.skin(rings, (row, i) => (i % 8 === 0 ? orange : armour), { gap: 0.01, lift: 0.015, bevel: 0.01 });
  hull.trace(blue, round(24, radius - 0.17, y), 0.045);
  round(legs, radius, y).forEach((top, i) =>
    hull.beam(armour, round(legs, foot.radius, foot.y)[i], top, 0.12, 0.08),
  );
}

/** A slanting drum of windows and plates. */
function drum(hull, sides, line, lookOf) {
  const rings = line.map(([radius, y]) => round(sides, radius, y));
  hull.skin(rings, lookOf);
  return rings.at(-1);
}

function laboratory(hull) {
  const sides = 8;
  footing(hull, (y, spread) => round(sides, 2.5 + spread, y));
  const top = drum(
    hull,
    sides,
    [
      [2.45, FLOOR],
      [2.6, 0.5],
      [2.2, 1.35],
      [2.1, 1.42],
      [2.1, 1.85],
      [2.3, 1.92],
      [1.9, 2.3],
      [0.95, 2.6],
    ],
    (row, i) => (row === 1 && i % 2 ? grey : [armour, armour, dark, WINDOW, dark, armour, armour][row]),
  );
  hull.lid(top, null);
  // the light in the middle comes from below
  hull.add(new THREE.SphereGeometry(0.5, 20, 12), blue, 0, 2.95, 0);
  hull.trace(armour, round(8, 0.75, 2.62), 0.12);
  sensorRing(hull, 1.25, 3.35, { radius: 1.75, y: 2.35 });
  airlock(hull, { z: 3.05, depth: 1.2 });
}

function institute(hull) {
  const sides = 8;
  footing(hull, (y, spread) => round(sides, 2.65 + spread, y));
  const deck = drum(
    hull,
    sides,
    [
      [2.6, FLOOR],
      [2.75, 0.5],
      [2.45, 1.3],
      [2.3, 1.38],
      [2.3, 1.85],
      [2.75, 1.95],
      [2.65, 2.2],
      [1.6, 2.42],
    ],
    (row, i) => (row === 1 && i % 2 ? grey : [armour, armour, dark, WINDOW, dark, armour, armour][row]),
  );
  hull.trace(blue, round(sides, 2.6, 1.9), 0.04);
  const top = drum(
    hull,
    sides,
    [
      [1.6, 2.42],
      [1.45, 2.55],
      [1.6, 3.15],
      [1.95, 3.3],
      [1.85, 3.55],
      [0.9, 3.8],
    ],
    (row) => [dark, WINDOW, dark, armour, armour][row],
  );
  hull.lid(deck, null);
  hull.lid(top, null);
  hull.add(new THREE.SphereGeometry(0.5, 20, 12), blue, 0, 4.1, 0);
  hull.trace(armour, round(8, 0.72, 3.82), 0.12);
  sensorRing(hull, 1.45, 4.5, { radius: 1.7, y: 3.6 }, 4);
  airlock(hull, { z: 3.17, depth: 1.2 });
}

/** A lit cross on a dark sign, on the front of the infirmary. */
function cross(hull, y, z) {
  hull.add(
    cutOut(
      [
        [-0.5, -0.36],
        [0.5, -0.36],
        [0.62, 0],
        [0.5, 0.36],
        [-0.5, 0.36],
        [-0.62, 0],
      ],
      0.1,
    ),
    dark,
    0,
    y,
    z,
  );
  hull.box(blue, 0.46, 0.15, 0.04, 0, y, z + 0.06);
  hull.box(blue, 0.15, 0.46, 0.04, 0, y, z + 0.06);
}

const WARD = [
  [4.1, 3.3, 0.9, FLOOR],
  [4.4, 3.6, 1, 0.55],
  [4.2, 3.4, 0.95, 0.62],
  [4.2, 3.4, 0.95, 1.2],
  [4.45, 3.65, 1, 1.28],
  [4.1, 3.3, 1, 1.7],
];
const wardLook = (row, wall, i) =>
  [armour, dark, wall === 'corner' || i % 2 ? WINDOW : armour, dark, armour, armour][row];

function clinic(hull) {
  footing(hull, (y, spread) => boxed(4.2 + spread * 2, 3.4 + spread * 2, 0.9, y, { nx: 1, nz: 1 }));
  const top = block(hull, [...WARD, [3, 2.2, 0.8, 2.05]], wardLook, { nx: 4, nz: 3 });
  hull.lid(top, grey);
  hull.trace(lamp, boxed(2.2, 1.5, 0.6, 2.13, { nx: 1, nz: 1 }), 0.04);
  hull.trace(blue, boxed(4.32, 3.52, 0.97, 0.58, { nx: 1, nz: 1 }));
  cross(hull, 1.98, 1.72);
  airlock(hull, { z: 2.4, depth: 1 });
}

function hospital(hull) {
  footing(hull, (y, spread) => boxed(4.2 + spread * 2, 3.4 + spread * 2, 0.9, y, { nx: 1, nz: 1 }));
  hull.lid(block(hull, WARD, wardLook, { nx: 4, nz: 3 }), grey);
  hull.trace(blue, boxed(4.32, 3.52, 0.97, 0.58, { nx: 1, nz: 1 }));
  const upper = [
    [3, 2.3, 0.7, 1.7],
    [3, 2.3, 0.7, 1.85],
    [3.2, 2.5, 0.75, 2.4],
    [3.5, 2.8, 0.85, 2.48],
    [3.2, 2.5, 0.85, 2.85],
  ];
  const top = block(hull, upper, (row) => [dark, WINDOW, dark, armour][row], { nx: 3, nz: 2 });
  hull.lid(top);
  hull.trace(blue, boxed(3.36, 2.66, 0.8, 2.44, { nx: 1, nz: 1 }));
  // a pad for a stretcher drone
  hull.trace(lamp, round(16, 0.75, 2.93), 0.04);
  cross(hull, 2.0, 1.62);
  airlock(hull, { z: 2.4, depth: 1 });
}

const HANGAR = [
  [-2.35, FLOOR],
  [-2.45, 0.8],
  [-1.9, 1.75],
  [-1.1, 2.15],
  [1.1, 2.15],
  [1.9, 1.75],
  [2.45, 0.8],
  [2.35, FLOOR],
];

/** The mouth of a hangar, point for point inside its outline. */
const MOUTH = [
  [-1.2, FLOOR],
  [-1.2, 0.7],
  [-1.2, 1.35],
  [-0.9, 1.65],
  [0.9, 1.65],
  [1.2, 1.35],
  [1.2, 0.7],
  [1.2, FLOOR],
];

/** A hangar whose roof steps down towards the back, with its big door in front. */
function hangar(hull, scale = 1) {
  footing(hull, (y, spread) => boxed(4.8 + spread * 2, 3.9 + spread * 2, 0.4, y, { nx: 1, nz: 1 }));
  const arch = (size, z) => HANGAR.map(([x, y]) => at(x * size, FLOOR + (y - FLOOR) * size * scale, z)),
    rows = [
      arch(0.72, -1.75),
      arch(0.86, -1.4),
      arch(0.86, -0.35),
      arch(0.96, -0.2),
      arch(0.96, 0.95),
      arch(1.04, 1.1),
      arch(1.04, 1.7),
    ],
    looks = [armour, armour, dark, armour, dark, armour],
    isSide = (row, i) => (row === 1 || row === 3) && (i === 1 || i === 5);
  hull.skin(rows, (row, i) => (isSide(row, i) ? WINDOW : looks[row]), { isOpen: true });
  hull.cover(armour, rows[0]);
  hull.trace(blue, arch(1, 1.02), 0.05, true);
  const mouth = MOUTH.map(([x, y]) => at(x, y, 1.62));
  hull.skin([rows.at(-1), mouth], (row, i) => (i === 0 || i === 6 ? orange : armour), { isOpen: true });
  airlock(hull, { z: 2.2, width: 1.4, height: 1.2, depth: 1 });
}

function garage(hull) {
  hangar(hull);
  fins(hull, -0.6, 2.2, -0.05, 7);
}

function motorPool(hull) {
  hangar(hull, 1.18);
  // the cabin of whoever runs it, up at one side
  const cabin = [
    boxed(1.1, 1.1, 0.25, FLOOR, { nx: 1, nz: 1, x: 2.1, z: -1.2 }),
    boxed(0.9, 0.9, 0.2, 2.35, { nx: 1, nz: 1, x: 2.1, z: -1.2 }),
    boxed(1.3, 1.3, 0.3, 2.55, { nx: 1, nz: 1, x: 2.1, z: -1.2 }),
    boxed(1.6, 1.6, 0.4, 3.05, { nx: 1, nz: 1, x: 2.1, z: -1.2 }),
    boxed(1.7, 1.7, 0.4, 3.12, { nx: 1, nz: 1, x: 2.1, z: -1.2 }),
    boxed(1.2, 1.2, 0.35, 3.4, { nx: 1, nz: 1, x: 2.1, z: -1.2 }),
  ];
  hull.skin(cabin, (row) => [armour, dark, WINDOW, dark, armour][row]);
  hull.lid(cabin.at(-1), grey);
  hull.trace(blue, boxed(1.42, 1.42, 0.34, 2.52, { nx: 1, nz: 1, x: 2.1, z: -1.2 }));
  hull.beam(armour, at(2.1, 3.4, -1.4), at(2.1, 4, -1.6), 0.06);
  hull.box(glazing, 0.1, 0.1, 0.1, 2.1, 4.02, -1.6);
  arm(hull, -1.1, 2.5, -0.1);
}

/** How each is drawn. */
export const works = {
  Workshop1: shop,
  Workshop2: factory,
  Laboratory1: laboratory,
  Laboratory2: institute,
  Infirmary1: clinic,
  Infirmary2: hospital,
  VehicleBay1: garage,
  VehicleBay2: motorPool,
};
