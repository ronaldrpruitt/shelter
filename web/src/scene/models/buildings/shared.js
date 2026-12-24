// What the buildings of a colony have in common: the footing, the airlock, planting, and light round the edges.
import { cutOut } from '../kit.js';
import { at, LEAVES, PAINTS } from '../hull.js';

const { armour, dark, orange, blue, lamp, printed, soil } = PAINTS;

/** Metres above the ground that floors are, and that doors open at. */
export const FLOOR = 0.12;
const BURIED = -0.3;

/** A printed slab under a building. `ring(y, spread)` gives its outline, `spread` metres further out. */
export function footing(hull, ring) {
  const [foot, edge, top] = [ring(BURIED, 0.22), ring(FLOOR - 0.05, 0.16), ring(FLOOR, 0.1)];
  hull.skin([foot, edge, top], () => printed, { gap: 0.004, lift: 0.01 });
  hull.face(printed, [...top].reverse());
}

/** An angular doorway in outline, `by` metres further out than the opening. */
const portal = (half, high, by, below = 0) => [
  [-half - by, -below],
  [half + by, -below],
  [half + by, high - 0.12 + by * 0.3],
  [half - 0.16 + by * 0.6, high + 0.16 + by * 0.8],
  [-half + 0.16 - by * 0.6, high + 0.16 + by * 0.8],
  [-half - by, high - 0.12 + by * 0.3],
];

/**
 * The way in: an angular frame round two door leaves that meet along a slant. The doors are at `z`, facing out,
 * and `depth` metres of passage lead back into the building.
 */
export function airlock(hull, { x = 0, z, width = 0.62, height = 1, depth = 1 }) {
  const half = width / 2,
    y = FLOOR,
    part = (outline, look, deep, front) => hull.add(cutOut(outline, deep), look, x, y, front - deep / 2);
  part(portal(half, height, 0.3, 0.2), armour, depth, z - 0.02);
  part(portal(half, height, 0.36, 0.2), dark, 0.14, z - depth * 0.45);
  part(portal(half, height, 0.12), dark, 0.05, z + 0.01);
  for (const side of [-1, 1]) {
    const meet = [
      [side * 0.02 - 0.1, 0],
      [side * half, 0],
      [side * half, height - 0.12],
      [side * (half - 0.14), height + 0.1],
      [side * 0.02 + 0.1, height + 0.1],
    ];
    part(side > 0 ? meet : meet.reverse(), PAINTS.grey, 0.03, z + 0.03);
    hull.box(orange, half - 0.06, 0.07, 0.02, x + side * (half / 2 + 0.02), y + height * 0.42, z + 0.035);
    // the jambs come forward and carry the lights
    hull.box(armour, 0.16, height + 0.1, 0.26, x + side * (half + 0.24), y + height / 2, z + 0.05);
    hull.box(blue, 0.03, height - 0.1, 0.03, x + side * (half + 0.14), y + height / 2, z + 0.17);
  }
  hull.box(armour, width + 0.36, 0.12, 0.34, x, y + height + 0.24, z + 0.05);
  hull.box(lamp, width * 0.7, 0.04, 0.1, x, y + height + 0.17, z + 0.12);
  ramp(hull, x, z + 0.04, width + 0.3);
}

function ramp(hull, x, z, width) {
  const half = width / 2,
    long = 0.8,
    corner = (side, y, along) => at(x + side * half, y, z + along);
  hull.face(PAINTS.grey, [
    corner(-1, FLOOR, 0),
    corner(-1, 0, long),
    corner(1, 0, long),
    corner(1, FLOOR, 0),
  ]);
  for (const side of [-1, 1]) {
    const edge = [corner(side, FLOOR, 0), corner(side, 0, long), corner(side, 0, 0)];
    hull.face(dark, side > 0 ? edge.reverse() : edge);
    hull.beam(lamp, corner(side, FLOOR + 0.01, 0.05), corner(side, 0.01, long), 0.025);
  }
}

/** The same scatter every time. */
export function dice(seed) {
  let state = seed;
  return () => {
    state = (state * 16807) % 2147483647;
    return state / 2147483647;
  };
}

/** One leaf: it rises, bends over and ends in a point. Seen from both sides. */
function leaf(hull, look, foot, angle, long, high) {
  const [cos, sin] = [Math.cos(angle), Math.sin(angle)],
    on = (out, up, aside) =>
      at(foot.x + cos * out - sin * aside, foot.y + up, foot.z + sin * out + cos * aside),
    wide = long * 0.24;
  const blade = [
    on(0, 0, 0),
    on(long * 0.5, high, -wide),
    on(long, high * 0.7, 0),
    on(long * 0.5, high, wide),
  ];
  hull.face(look, blade);
  hull.face(look, blade.reverse());
}

/** One plant: a rosette of leaves in two layers. */
export function bush(hull, x, y, z, size, roll) {
  const look = LEAVES[Math.floor(roll() * LEAVES.length)],
    turn = roll() * 6;
  for (let i = 0; i < 11; i++) {
    const isInner = i > 6,
      long = size * (isInner ? 0.42 : 0.68) * (0.8 + roll() * 0.4),
      high = size * (isInner ? 0.95 : 0.55) * (0.8 + roll() * 0.4);
    leaf(hull, isInner ? LEAVES[1] : look, at(x, y, z), turn + i * 2.4, long, high);
  }
}

/** A tree with a thin trunk. */
export function tree(hull, x, y, z, high, roll) {
  hull.beam(soil, at(x, y, z), at(x, y + high * 0.7, z), 0.07);
  for (const [up, size] of [
    [0.4, 0.5],
    [0.55, 0.52],
    [0.7, 0.4],
  ])
    for (let i = 0; i < 3; i++)
      bush(
        hull,
        x + (roll() - 0.5) * high * 0.3,
        y + high * up,
        z + (roll() - 0.5) * high * 0.3,
        high * size,
        roll,
      );
}

/** A glass house: ribs along the lines given by `isRib(row, i)`, with glass between them. */
export function glaze(hull, rows, { rib = 0.09, isOpen = false, isRib = () => true } = {}) {
  hull.skin(rows, () => 'glass', { isOpen });
  rows.forEach((row, r) => {
    hull.trace(PAINTS.grey, row, 0.04, isOpen);
    if (r === rows.length - 1) return;
    row.forEach((point, i) => {
      if (isRib(r, i)) hull.beam(armour, point, rows[r + 1][i], rib, rib * 0.8);
    });
  });
}
