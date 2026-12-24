// The houses along the street: armour plates, lit windows, and shops that are open to the front.
import { Hull, PAINTS, at } from '../models/hull.js';
import { mats } from '../models/materials.js';
import { airlock, bush, dice, tree } from '../models/buildings/shared.js';
import * as THREE from 'three';

const { armour, dark, grey, orange, blue, lamp, heat, printed, gold, soil } = PAINTS;

/** Half the width of the street, how high a shop is, and how far its room goes back. In metres. */
export const STREET = { half: 4.4, shop: 3.5, room: 3.4, from: 21, to: -25 };
const PLATE = 1.55;

/** What stands on each side, from the near end to the far end. */
const sideways = (side) => ({
  /** A point on the house front: `out` metres into the street, `along` metres down it. */
  on: (out, y, along) => at(side * (STREET.half - out), y, along),
  /** Plates face the street only when they are laid the right way round. */
  run: (from, to) => (side < 0 ? [to, from] : [from, to]),
});

/** A wall of plates. profile: [out into the street, height] from the bottom up. */
function wall(hull, side, [from, to], profile, lookOf) {
  const { on, run } = sideways(side),
    [first, last] = run(from, to),
    count = Math.max(1, Math.round(Math.abs(to - from) / PLATE)),
    rows = profile.map(([out, y]) =>
      Array.from({ length: count + 1 }, (_, i) => on(out, y, first + ((last - first) * i) / count)),
    );
  hull.skin(rows, lookOf, { isOpen: true, gap: 0.035, lift: 0.06, bevel: 0.035 });
  return { on, rows };
}

/** Everything above the shops: a lip with a line of light, then floors that lean over the street a little. */
function floorsAbove(hull, side, span, { floors, accent, roll }) {
  const profile = [
    [0.15, STREET.shop - 0.25],
    [0.75, STREET.shop + 0.1],
    [0.75, STREET.shop + 0.55],
    [0.1, STREET.shop + 0.8],
  ];
  let y = STREET.shop + 0.8,
    out = 0.1;
  for (let i = 0; i < floors; i++) {
    profile.push([out + 0.1, y + 0.75], [out + 0.24, y + 2.1], [out + 0.02, y + 2.75]);
    y += 2.75;
    out -= 0.5;
    profile.push([out, y + 0.05]);
    y += 0.05;
  }
  profile.push([out + 0.5, y + 0.4], [out + 0.3, y + 1.1]);
  const isLit = Array.from({ length: 80 }, () => roll() < 0.68);
  const { rows } = wall(hull, side, span, profile, (row, i) => {
    if (row === 1) return i % 4 === 2 ? orange : armour;
    if (row < 3) return row === 0 ? dark : armour;
    const part = (row - 3) % 4;
    if (part === 1) return isLit[(row * 7 + i) % isLit.length] ? 'window' : dark;
    return part === 3 ? grey : armour;
  });
  for (const row of [1, 6, 10]) if (rows[row]) hull.trace(row === 1 ? accent : blue, rows[row], 0.06, true);
  ends(hull, side, span, y + 1.1);
}

/** Fins between one house and the next. */
function ends(hull, side, [from, to], high) {
  const { on } = sideways(side);
  for (const along of [from, to]) {
    hull.beam(armour, on(0.35, 0, along), on(0.35, STREET.shop, along), 0.5, 0.7);
    hull.beam(grey, on(0.5, STREET.shop, along), on(-0.6, high, along), 0.28, 0.42);
    hull.beam(lamp, on(0.72, 0.4, along), on(0.72, 2.7, along), 0.05);
  }
}

/** Closed at street level: windows, a door now and then. */
function groundFloor(hull, side, span) {
  wall(
    hull,
    side,
    span,
    [
      [0.2, 0],
      [0.06, 0.8],
      [0.06, 2.5],
      [0.15, STREET.shop - 0.25],
    ],
    (row, i) => (row === 1 && i % 3 !== 1 ? 'window' : armour),
  );
}

/** A room open to the street: dark walls, light along the ceiling, shelves on the back wall. */
function room(hull, side, [from, to], { light, goods, roll }) {
  const { on, run } = sideways(side),
    [first, last] = run(from, to),
    { room: deep, shop: high } = STREET,
    corner = (out, y, along) => on(out, y, along),
    quad = (look, points) => hull.face(look, points);
  quad(
    printed,
    [
      corner(-deep, 0.02, first),
      corner(-deep, 0.02, last),
      corner(0, 0.02, last),
      corner(0, 0.02, first),
    ].reverse(),
  );
  quad(dark, [
    corner(-deep, 0, first),
    corner(-deep, high, first),
    corner(-deep, high, last),
    corner(-deep, 0, last),
  ]);
  const ceiling = [
    corner(0, high, first),
    corner(0, high, last),
    corner(-deep, high, last),
    corner(-deep, high, first),
  ];
  hull.face(dark, ceiling);
  hull.face(dark, [...ceiling].reverse());
  for (const along of [first, last]) {
    const points = [
      corner(0, 0, along),
      corner(0, high, along),
      corner(-deep, high, along),
      corner(-deep, 0, along),
    ];
    hull.face(grey, points);
    hull.face(grey, [...points].reverse());
  }
  for (const out of [-0.5, -deep + 0.3])
    hull.beam(
      light,
      corner(out, high - 0.12, first + Math.sign(last - first) * 0.4),
      corner(out, high - 0.12, last - Math.sign(last - first) * 0.4),
      0.09,
      0.14,
    );
  if (goods) shelves(hull, corner, [Math.min(first, last), Math.max(first, last)], { goods, light, roll });
}

function shelves(hull, corner, [near, far], { goods, light, roll }) {
  const back = -STREET.room + 0.35;
  for (let y = 0.6; y < 2.9; y += 0.75) {
    hull.beam(grey, corner(back, y, near + 0.3), corner(back, y, far - 0.3), 0.06, 0.6);
    hull.beam(
      light,
      corner(back + 0.3, y - 0.04, near + 0.3),
      corner(back + 0.3, y - 0.04, far - 0.3),
      0.025,
    );
    for (let along = near + 0.5; along < far - 0.4; along += 0.26 + roll() * 0.3) {
      if (roll() < 0.15) continue;
      const spot = corner(back, y, along),
        [wide, high] = [0.12 + roll() * 0.14, 0.18 + roll() * 0.32];
      hull.box(
        goods[Math.floor(roll() * goods.length)],
        wide,
        high,
        wide,
        spot.x,
        y + 0.03 + high / 2,
        along,
      );
    }
  }
}

/** Market stalls in front: a counter full of crates under an awning. */
function stall(hull, side, along, roll) {
  const { on } = sideways(side),
    middle = on(0.95, 0, along);
  hull.box(armour, 1.1, 0.85, 2.3, middle.x, 0.43, along);
  hull.box(blue, 0.04, 0.05, 2.2, on(1.52, 0, along).x, 0.72, along);
  for (let i = 0; i < 4; i++) {
    const z = along - 0.82 + i * 0.55;
    hull.box(dark, 0.72, 0.16, 0.46, middle.x, 0.94, z);
    if (i % 2)
      for (let k = 0; k < 4; k++)
        bush(hull, middle.x + (roll() - 0.5) * 0.45, 0.98, z + (roll() - 0.5) * 0.25, 0.26, roll);
    else
      for (let k = 0; k < 9; k++)
        hull.add(
          new THREE.IcosahedronGeometry(0.075, 1),
          i ? gold : orange,
          middle.x + (roll() - 0.5) * 0.55,
          1.06 + roll() * 0.05,
          z + (roll() - 0.5) * 0.3,
        );
  }
  awning(hull, side, [along - 1.35, along + 1.35], 1.7);
}

function awning(hull, side, [near, far], reach) {
  const { on } = sideways(side),
    strips = 6;
  for (let i = 0; i < strips; i++) {
    const from = near + ((far - near) * i) / strips,
      to = near + ((far - near) * (i + 1)) / strips,
      sheet = [on(0, 2.75, from), on(reach * 0.6, 2.62, from), on(reach, 2.35, from)],
      next = [on(0, 2.75, to), on(reach * 0.6, 2.62, to), on(reach, 2.35, to)];
    for (let k = 0; k < 2; k++) {
      const points = [sheet[k], sheet[k + 1], next[k + 1], next[k]];
      hull.face(i % 2 ? armour : orange, points);
      hull.face(i % 2 ? armour : orange, [...points].reverse());
    }
  }
  for (const along of [near, far])
    hull.beam(grey, on(reach - 0.05, 0, along), on(reach - 0.05, 2.35, along), 0.05);
  hull.beam(lamp, on(reach - 0.1, 2.32, near), on(reach - 0.1, 2.32, far), 0.04);
}

/** The bar: a counter with light along its edge, stools, and bottles against a bright wall. */
function barFront(hull, side, [near, far]) {
  const { on } = sideways(side),
    x = on(-1.5, 0, 0).x;
  hull.box(dark, 0.7, 1.08, far - near - 2, x, 0.54, (near + far) / 2);
  hull.box(armour, 0.86, 0.07, far - near - 1.9, x, 1.12, (near + far) / 2);
  hull.box(heat, 0.04, 0.05, far - near - 1.9, on(-1.04, 0, 0).x, 1.02, (near + far) / 2);
  for (let along = near + 1.6; along < far - 1.2; along += 1.05) {
    const spot = on(-0.6, 0, along);
    hull.add(new THREE.CylinderGeometry(0.2, 0.17, 0.1, 14), orange, spot.x, 0.76, along);
    hull.add(new THREE.CylinderGeometry(0.035, 0.035, 0.72, 8), grey, spot.x, 0.36, along);
    hull.add(new THREE.CylinderGeometry(0.2, 0.22, 0.03, 14), grey, spot.x, 0.02, along);
  }
}

/** The yard: racks, a workbench, and heaps of parts. */
function yardFront(hull, side, [near, far], roll) {
  const { on } = sideways(side);
  for (let i = 0; i < 46; i++) {
    const spot = on(-0.3 - roll() * 0.9, 0, far - 0.5 - roll() * 1.7),
      size = 0.1 + roll() * 0.28;
    hull.box(
      [grey, dark, armour, orange, printed][i % 5],
      size,
      size * 0.7,
      size * 1.5,
      spot.x,
      roll() * 0.55,
      spot.z,
    );
  }
  const bench = on(-0.5, 0, near + 1.3);
  hull.box(grey, 0.8, 0.08, 1.7, bench.x, 0.9, bench.z);
  for (const z of [-0.75, 0.75]) hull.box(dark, 0.7, 0.9, 0.08, bench.x, 0.45, bench.z + z);
  hull.box(heat, 0.1, 0.1, 0.1, bench.x, 1, bench.z + 0.2);
}

const FRONTS = {
  Market(hull, side, span, roll) {
    room(hull, side, span, { light: lamp, goods: [orange, gold, armour, blue, printed, heat], roll });
    for (const share of [0.27, 0.74]) stall(hull, side, span[1] + (span[0] - span[1]) * share, roll);
  },
  Bar(hull, side, span, roll) {
    room(hull, side, span, { light: heat, goods: [gold, heat, blue, dark, lamp], roll });
    barFront(hull, side, [span[1], span[0]]);
  },
  Yard(hull, side, span, roll) {
    room(hull, side, span, { light: blue, roll });
    yardFront(hull, side, [span[1], span[0]], roll);
  },
  Home: groundFloor,
};

/** Ribs over the street, with glass between them. */
function roof(hull) {
  const arch = Array.from({ length: 9 }, (_, i) => {
      const angle = (Math.PI * i) / 8;
      return [Math.cos(angle) * 7.4, 8.6 + Math.sin(angle) * 4.4];
    }),
    stations = Array.from({ length: 10 }, (_, i) => STREET.from + ((STREET.to - STREET.from) * i) / 9),
    rows = stations.map((z) => arch.map(([x, y]) => at(x, y, z)));
  hull.skin(rows, () => 'glass', { isOpen: true });
  for (const row of rows) {
    hull.trace(armour, row, 0.3, true);
    hull.trace(
      lamp,
      row.map(({ x, y, z }) => at(x * 0.97, y - 0.2, z)),
      0.05,
      true,
    );
  }
  for (const i of [2, 4, 6])
    hull.trace(
      grey,
      rows.map((row) => row[i]),
      0.12,
      true,
    );
}

/** The square at the far end: a tower, trees, and light in the floor. */
function square(hull, roll) {
  const middle = STREET.to - 9;
  for (let floor = 0; floor < 13; floor++) {
    const radius = 5.2 - floor * 0.17,
      y = floor * 2.9,
      ring = (r, up) =>
        Array.from({ length: 18 }, (_, i) => {
          const angle = ((i + 0.5) / 18) * Math.PI * 2;
          return at(Math.cos(angle) * r, y + up, middle + Math.sin(angle) * r);
        });
    const isJoint = floor % 4 === 3;
    hull.skin(
      [ring(radius * 0.96, 0), ring(radius, 0.7), ring(radius, 2.2), ring(radius * 0.95, 2.9)],
      (row, i) => {
        if (row !== 1) return isJoint ? dark : armour;
        return (i * 5 + floor * 3) % 7 > 1 ? 'window' : grey;
      },
    );
    if (isJoint) hull.trace(blue, ring(radius * 1.02, 0.6), 0.1);
  }
  for (const x of [-3.3, 3.3])
    for (const z of [STREET.to + 2.4, STREET.to + 5.4]) {
      hull.add(new THREE.CylinderGeometry(0.85, 0.72, 0.6, 12), armour, x, 0.3, z);
      hull.add(new THREE.CylinderGeometry(0.76, 0.76, 0.02, 12), soil, x, 0.61, z);
      tree(hull, x, 0.6, z, 2.6, roll);
    }
}

/** The open end behind you: a wall with the way in. */
function gate(hull) {
  const z = STREET.from + 1.6;
  const front = new Hull();
  airlock(front, { z: 0, width: 2.4, height: 2.7, depth: 1.2 });
  for (const [x, wide] of [
    [-3.6, 4.2],
    [3.6, 4.2],
  ]) {
    hull.box(armour, wide, 8.4, 0.7, x, 4.2, z);
    hull.box(blue, wide - 0.6, 0.06, 0.05, x, 3.5, z - 0.38);
  }
  hull.box(armour, 11, 5, 0.7, 0, 6.2, z);
  // and up to the roof, or the sky would show between the two
  hull.box(armour, 15.4, 6, 0.7, 0, 11.6, z);
  return front;
}

function meshOf(hull) {
  const { scale, solid, glass } = hull.finish(),
    group = new THREE.Group(),
    mesh = new THREE.Mesh(solid, mats.live);
  solid.userData.isOwn = true;
  mesh.castShadow = mesh.receiveShadow = true;
  group.add(mesh);
  if (glass) {
    const panes = new THREE.Mesh(glass, mats.glass);
    glass.userData.isOwn = true;
    panes.renderOrder = 2;
    group.add(panes);
  }
  group.scale.setScalar(scale);
  return group;
}

/** plan: [{ kind, side, span: [near, far], floors, accent }]. Answers with the whole street as one thing. */
export function buildStreet(plan) {
  const hull = new Hull(),
    roll = dice(23);
  for (const { kind, side, span, floors, accent = 'blue' } of plan) {
    FRONTS[kind](hull, side, span, roll);
    floorsAbove(hull, side, span, { floors, accent: PAINTS[accent], roll });
  }
  roof(hull);
  square(hull, roll);
  const street = new THREE.Group(),
    door = meshOf(gate(hull));
  door.position.z = STREET.from + 1.2;
  door.rotation.y = Math.PI;
  street.add(meshOf(hull), door);
  return street;
}
export { meshOf };
