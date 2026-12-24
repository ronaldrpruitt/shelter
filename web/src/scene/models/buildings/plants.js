// What keeps a colony going: air and water, fuel, heat from below, power from the sun, stores, and the dish.
import * as THREE from 'three';
import { at, boxed, PAINTS, round, wallOf } from '../hull.js';
import { tube } from '../kit.js';
import { FLOOR, footing } from './shared.js';

const { armour, dark, grey, orange, blue, lamp, heat, gold } = PAINTS;

/** A squat tank in plates, with a lit slot round its middle and a fan in its top. */
function tank(hull, x, z, radius, high, look = blue) {
  const sides = 10,
    ring = (r, y) => round(sides, r, y, { x, z });
  hull.skin(
    [
      ring(radius * 0.82, FLOOR),
      ring(radius, 0.45),
      ring(radius, high * 0.45),
      ring(radius * 0.86, high * 0.45 + 0.05),
      ring(radius * 0.86, high * 0.45 + 0.2),
      ring(radius, high * 0.45 + 0.25),
      ring(radius, high - 0.35),
      ring(radius * 0.7, high),
    ],
    (row, i) => [armour, i % 5 === 0 ? orange : armour, null, look, null, armour, armour][row],
  );
  hull.lid(ring(radius * 0.7, high), null);
  hull.trace(armour, ring(radius * 0.68, high + 0.02), 0.09);
  for (let i = 0; i < 3; i++)
    hull.add(
      new THREE.BoxGeometry(radius * 1.1, 0.03, 0.12).rotateY((i * Math.PI) / 3),
      grey,
      x,
      high + 0.05,
      z,
    );
}

const pipe = (hull, look, points, radius = 0.07) => hull.add(tube(points, radius), look);

function airPlant(hull, more) {
  footing(hull, (y, spread) => round(8, 2.35 + spread, y));
  const high = more ? 3 : 2.3;
  tank(hull, -0.95, -0.7, 0.95, high);
  tank(hull, 0.95, -0.75, 0.9, high + 0.55);
  tank(hull, 0.75, 0.95, 0.75, high - 0.6);
  // the unit in front that people see to
  const unit = [
    boxed(1.4, 1.2, 0.2, FLOOR, { nx: 1, nz: 1, x: -0.85, z: 1.1 }),
    boxed(1.4, 1.2, 0.2, 0.9, { nx: 1, nz: 1, x: -0.85, z: 1.1 }),
    boxed(1, 0.7, 0.2, 1.25, { nx: 1, nz: 1, x: -0.85, z: 1 }),
  ];
  hull.skin(unit, (row, i) => (row === 0 && i === 2 ? 'window' : armour));
  hull.lid(unit.at(-1), grey);
  pipe(hull, grey, [
    [-0.95, high * 0.8, 0.1],
    [-0.9, high * 0.78, 0.7],
    [-0.85, 1.2, 0.95],
  ]);
  pipe(hull, orange, [
    [-0.4, 0.6, 1.1],
    [0, 0.65, 1.15],
    [0.3, 0.7, 1.05],
  ]);
  if (!more) return;
  // a ring that joins the tanks
  hull.trace(armour, round(12, 1.25, high - 0.1), 0.14);
  hull.trace(blue, round(12, 1.25, high - 0.2), 0.05);
}

/** A round pressure vessel in a cradle. */
function vessel(hull, x, z, radius) {
  const y = radius + 0.45;
  hull.add(new THREE.IcosahedronGeometry(radius * 0.96, 3), armour, x, y, z);
  hull.trace(dark, round(16, radius * 0.98, y, { x, z }), 0.12);
  hull.trace(heat, round(16, radius * 1.0, y + 0.1, { x, z }), 0.04);
  round(4, radius * 1.15, 0, { x, z }).forEach((foot, i) => {
    const top = round(4, radius * 1.02, y + 0.1, { x, z })[i];
    hull.beam(armour, foot, top, 0.18, 0.13);
  });
}

/** Tapering, open, with a flame guard: gas that is not wanted is let off here. */
function flare(hull, x, z, high) {
  const [foot, top] = [round(3, 0.5, FLOOR, { x, z }), round(3, 0.16, high - 0.3, { x, z })];
  foot.forEach((corner, i) => {
    hull.beam(armour, corner, top[i], 0.09);
    for (const part of [0.25, 0.5, 0.75])
      hull.beam(
        grey,
        corner.clone().lerp(top[i], part),
        foot[(i + 1) % 3].clone().lerp(top[(i + 1) % 3], part),
        0.04,
      );
  });
  hull.beam(grey, at(x, FLOOR, z), at(x, high - 0.2, z), 0.1);
  hull.skin([round(6, 0.16, high - 0.3, { x, z }), round(6, 0.3, high, { x, z })], () => orange, {
    gap: 0.01,
    lift: 0.02,
  });
  hull.trace(heat, round(6, 0.24, high - 0.02, { x, z }), 0.03);
}

function fuelPlant(hull, more) {
  footing(hull, (y, spread) => boxed(4.8 + spread * 2, 3.8 + spread * 2, 0.7, y, { nx: 1, nz: 1 }));
  vessel(hull, -1.35, -0.55, more ? 1.05 : 0.95);
  vessel(hull, 0.05, 1, 0.62);
  if (more) vessel(hull, -1.5, 1.2, 0.5);
  const at_ = { nx: 2, nz: 2, x: 1.45, z: 0.5 },
    high = more ? 2.4 : 1.7;
  const plant = [
    boxed(1.5, 1.9, 0.25, FLOOR, at_),
    boxed(1.6, 2, 0.28, 0.75, at_),
    boxed(1.45, 1.85, 0.25, 0.82, at_),
    boxed(1.45, 1.85, 0.25, 1.05, at_),
    boxed(1.6, 2, 0.28, 1.12, at_),
    boxed(1.2, 1.5, 0.25, high, at_),
  ];
  hull.skin(plant, (row, i) =>
    row === 0 && wallOf(i, at_) === 'front' ? orange : [armour, null, heat, null, armour][row],
  );
  hull.lid(plant.at(-1), grey);
  flare(hull, 1.1, -0.95, more ? 4.3 : 3.6);
  pipe(hull, gold, [
    [-0.6, 1.5, -0.5],
    [0.2, 1.75, -0.4],
    [0.9, 1.5, 0.1],
  ]);
  pipe(hull, gold, [
    [0.4, 0.9, 0.8],
    [0.7, 0.85, 0.7],
    [0.9, 0.8, 0.6],
  ]);
}

/** A panel with cut corners on a leaning arm. `lean` is how far its back edge is raised. */
function sail(hull, x, z, width, depth, lean) {
  const cut = 0.32,
    low = 0.55,
    on = (across, along) =>
      at(x + across * width * 0.5, low + (0.5 - along * 0.5) * lean, z + along * depth * 0.5),
    c = cut / width,
    d = cut / depth;
  const edge = [
    on(1, -1 + d * 2),
    on(1, 1 - d * 2),
    on(1 - c * 2, 1),
    on(-1 + c * 2, 1),
    on(-1, 1 - d * 2),
    on(-1, -1 + d * 2),
    on(-1 + c * 2, -1),
    on(1 - c * 2, -1),
  ];
  hull.face(dark, edge);
  hull.trace(armour, edge, 0.09);
  const up = at(0, 0.05, 0),
    raised = (across, along) => on(across, along).add(up);
  for (const side of [-1, 0]) {
    const [left, right] = [side * 0.92 + 0.02, (side + 1) * 0.92 - 0.02];
    hull.cells([raised(left, 0.86), raised(right, 0.86), raised(right, -0.86), raised(left, -0.86)]);
  }
  hull.beam(blue, on(-0.8, 1.02), on(0.8, 1.02), 0.035);
  hull.beam(armour, at(x, -0.3, z - 0.1), at(x, low + lean * 0.5 - 0.05, z), 0.2, 0.26);
  hull.box(grey, 0.9, 0.16, 0.7, x, 0.03, z - 0.1);
}

function solarField(hull, more) {
  for (const x of [-1.9, 1.9]) for (const z of [-1.25, 1.2]) sail(hull, x, z, 3.45, 2.05, 1.05);
  if (!more) return;
  // a store for the night between the panels
  const core = [
    boxed(0.5, 3.6, 0.12, -0.2, { nx: 1 }),
    boxed(0.5, 3.6, 0.12, 0.65, { nx: 1 }),
    boxed(0.3, 3.3, 0.1, 0.8, { nx: 1 }),
  ];
  hull.skin(core, () => armour);
  hull.lid(core.at(-1), blue);
}

/** One sealed crate, plated all round. */
function crate(hull, x, y, z, look) {
  const place = { nx: 3, nz: 1, x, z };
  const rings = [
    boxed(2, 0.95, 0.12, y, place),
    boxed(2.06, 1.0, 0.13, y + 0.1, place),
    boxed(2.06, 1.0, 0.13, y + 0.7, place),
    boxed(2, 0.95, 0.12, y + 0.8, place),
  ];
  hull.skin(rings, (row, i) => (row === 1 && i % 5 ? look : grey), { lift: 0.03 });
  hull.lid(rings.at(-1), look);
}

function yard(hull) {
  footing(hull, (y, spread) => boxed(4.4 + spread * 2, 3.6 + spread * 2, 0.4, y, { nx: 1, nz: 1 }));
  const looks = [armour, orange, armour, grey, armour, orange];
  let k = 0;
  for (const x of [-1.07, 1.07])
    for (const z of [-1.05, 0.05, 1.15]) {
      crate(hull, x, FLOOR, z, looks[k++ % 6]);
      if (k !== 3) crate(hull, x, FLOOR + 0.82, z, looks[(k + 2) % 6]);
    }
  // the crane that moves them
  for (const z of [-1.75, 1.8]) {
    for (const side of [-1, 1]) hull.beam(armour, at(side * 2.35, 0, z), at(side * 1.95, 2.5, z), 0.16, 0.12);
    hull.beam(armour, at(-2.05, 2.5, z), at(2.05, 2.5, z), 0.2, 0.14);
    hull.beam(lamp, at(-1.8, 2.38, z), at(1.8, 2.38, z), 0.04);
  }
  hull.beam(orange, at(0.6, 2.62, -1.8), at(0.6, 2.62, 1.85), 0.2, 0.24);
  hull.box(dark, 0.5, 0.25, 0.5, 0.6, 2.35, 0.4);
}

function warehouse(hull) {
  footing(hull, (y, spread) => boxed(4.7 + spread * 2, 3.9 + spread * 2, 0.5, y, { nx: 1, nz: 1 }));
  const panels = { nx: 3, nz: 3 };
  const rings = [
    boxed(4.4, 3.6, 0.5, FLOOR, panels),
    boxed(4.65, 3.85, 0.55, 1.35, panels),
    boxed(4.5, 3.7, 0.52, 1.42, panels),
    boxed(4.5, 3.7, 0.52, 1.6, panels),
    boxed(4.75, 3.95, 0.56, 1.68, panels),
    boxed(4, 3.2, 0.7, 2.25, panels),
  ];
  hull.skin(rings, (row, i) =>
    row === 0 && wallOf(i, panels) === 'front' ? orange : [armour, null, 'window', null, armour][row],
  );
  hull.lid(rings.at(-1), grey);
  hull.trace(blue, boxed(4.6, 3.8, 0.54, 1.38, { nx: 1, nz: 1 }));
  for (const x of [-1.15, 0, 1.15]) {
    for (const y of [0.45, 0.75, 1.05]) hull.box(dark, 0.9, 0.035, 0.05, x, y, 1.93 + y * 0.06);
    hull.box(lamp, 0.5, 0.05, 0.1, x, 1.5, 1.93);
  }
}

/** A shallow dish in flat facets, on a leaning arm. */
function dish(hull, x, y, z, radius) {
  const sides = 14,
    tilt = new THREE.Matrix4().makeRotationX(0.75).setPosition(x, y, z),
    ring = (r, high) => round(sides, r, high).map((point) => point.applyMatrix4(tilt));
  const rows = [ring(radius * 0.16, 0), ring(radius * 0.62, radius * 0.13), ring(radius, radius * 0.38)];
  hull.skin(rows, (row, i) => (row === 1 && i % 7 === 0 ? orange : armour), { gap: 0.015, lift: 0.03 });
  const inside = rows.map((row) => [...row].reverse());
  hull.skin(inside, () => grey, { gap: 0.012, lift: 0.02 });
  hull.face(dark, [...rows[0]].reverse());
  hull.trace(blue, ring(radius * 1.01, radius * 0.4), 0.045);
  const focus = at(0, radius * 0.75, 0).applyMatrix4(tilt);
  for (const foot of round(3, radius * 0.75, radius * 0.22))
    hull.beam(dark, foot.applyMatrix4(tilt), focus, 0.035);
  hull.add(new THREE.IcosahedronGeometry(radius * 0.09, 1), blue, ...focus.toArray());
}

function antenna(hull, more) {
  footing(hull, (y, spread) => round(6, 1.15 + spread, y));
  const base = [round(6, 1, FLOOR), round(6, 0.85, 0.7), round(6, 0.4, 1)];
  hull.skin(base, (row, i) => (row === 0 && i === 1 ? 'window' : armour));
  const high = more ? 3.9 : 3.3;
  for (const foot of round(3, 0.6, 0.8)) hull.beam(armour, foot, at(0, high, -0.2), 0.2, 0.12);
  hull.beam(blue, at(0, 1, 0), at(0, high - 0.3, -0.18), 0.07);
  hull.box(dark, 0.42, 0.42, 0.5, 0, high, -0.12);
  dish(hull, 0, high + 0.15, 0.1, more ? 1.9 : 1.55);
  if (more)
    for (const side of [-1, 1]) {
      hull.beam(armour, at(0, 1.6, 0), at(side * 1.5, 1.9, -0.3), 0.1);
      dish(hull, side * 1.55, 2, -0.25, 0.6);
    }
}

/** Three legs lean together over the shaft, and what comes up glows. */
function heatWell(hull) {
  footing(hull, (y, spread) => boxed(4.4 + spread * 2, 3.7 + spread * 2, 0.7, y, { nx: 1, nz: 1 }));
  const place = { x: -0.95, z: -0.2 },
    feet = round(4, 1.25, FLOOR, place),
    head = round(4, 0.42, 3.3, place);
  feet.forEach((foot, i) => {
    hull.beam(armour, foot, head[i], 0.22, 0.16);
    for (const part of [0.35, 0.68])
      hull.beam(
        grey,
        foot.clone().lerp(head[i], part),
        feet[(i + 1) % 4].clone().lerp(head[(i + 1) % 4], part),
        0.07,
      );
  });
  const cap = [round(8, 0.5, 3.2, place), round(8, 0.72, 3.4, place), round(8, 0.5, 3.75, place)];
  hull.skin(cap, (row) => (row ? orange : armour));
  hull.lid(cap.at(-1), grey);
  hull.skin([round(8, 0.62, FLOOR, place), round(8, 0.5, 0.7, place)], () => armour);
  hull.beam(heat, at(-0.95, 0.4, -0.2), at(-0.95, 3.2, -0.2), 0.16);
  hull.trace(heat, round(8, 0.52, 0.74, place), 0.05);
  // where the heat is taken off
  const unit = { nx: 1, nz: 3, x: 1.25, z: 0 };
  const rings = [
    boxed(1.3, 2.8, 0.3, FLOOR, unit),
    boxed(1.45, 2.95, 0.32, 0.8, unit),
    boxed(0.9, 2.4, 0.3, 1.35, unit),
  ];
  hull.skin(rings, (row, i) => (row === 0 && i === 1 ? orange : armour));
  hull.lid(rings.at(-1), null);
  for (let z = -1; z <= 1.01; z += 0.2) hull.box(grey, 0.8, 0.35, 0.05, 1.25, 1.5, z);
  for (const z of [-0.7, 0.7])
    pipe(
      hull,
      gold,
      [
        [-0.5, 0.5, z * 0.4 - 0.2],
        [0.1, 0.75, z * 0.8],
        [0.65, 0.6, z],
      ],
      0.09,
    );
}

/** How each is drawn. */
export const plants = {
  LifeSupport1: (hull) => airPlant(hull, false),
  LifeSupport2: (hull) => airPlant(hull, true),
  FuelPlant1: (hull) => fuelPlant(hull, false),
  FuelPlant2: (hull) => fuelPlant(hull, true),
  Generator1: (hull) => solarField(hull, false),
  Generator2: (hull) => solarField(hull, true),
  StorageDepot1: yard,
  StorageDepot2: warehouse,
  CommsArray1: (hull) => antenna(hull, false),
  CommsArray2: (hull) => antenna(hull, true),
  HeatWell1: heatWell,
};
