// Draws buildings as armour plates over a dark body: every face of a grid of points gets a plate of its own,
// with a gap round it that shows the dark. Windows, lights and glass go in the same way.
import * as THREE from 'three';
import { Kit, paint } from './kit.js';

export const PAINTS = {
  armour: paint('#d9d5cb', { metal: 0.15, rough: 0.5 }),
  grey: paint('#8d8b86', { metal: 0.35, rough: 0.5 }),
  dark: paint('#3a3f45', { metal: 0.45, rough: 0.5 }),
  orange: paint('#c4532a', { metal: 0.1, rough: 0.55 }),
  printed: paint('#9a6a50', { rough: 0.85 }),
  rock: paint('#9a6a50', { rough: 0.98 }),
  gold: paint('#c79a4b', { metal: 0.85, rough: 0.3 }),
  blue: paint('#4fc8ff', { glow: 1 }),
  lamp: paint('#ffd9a0', { glow: 0.95 }),
  heat: paint('#ff8a3c', { glow: 1 }),
  grow: paint('#ff9ad2', { glow: 0.9 }),
  window: paint('#ffa648', { glow: 0.42 }),
  soil: paint('#4a3226', { rough: 0.9 }),
};
/** Leaves are a kind of their own to the solid material. */
const LEAF = 2,
  CELLS = 1;
const ofKind = (kind, made) => ({ ...made, look: [...made.look.slice(0, 3), kind] });
export const LEAVES = ['#5f9a3c', '#7fb04a', '#3f7d3a'].map((color) =>
  ofKind(LEAF, paint(color, { rough: 0.8 })),
);
const solarCells = ofKind(CELLS, paint('#101a3a', { metal: 0.3, rough: 0.12 }));

export const at = (x, y, z) => new THREE.Vector3(x, y, z);
const FOOT_SHADE = 0.55, // how dark the corner between a wall and the ground is
  SHADE_HEIGHT = 0.7;

// ------------------------------------------------------------- outlines ---
/** A ring of points at one height, the same way round for every ring so that they can be joined up. */
export function round(sides, radius, y, { turn = 0.5, x = 0, z = 0, stretch = 1 } = {}) {
  return Array.from({ length: sides }, (_, i) => {
    const angle = ((i + turn) / sides) * Math.PI * 2;
    return at(x + Math.cos(angle) * radius * stretch, y, z + Math.sin(angle) * radius);
  });
}

/** A box with its corners cut off. Long sides are cut into `nx` and `nz` lengths, one plate each. */
export function boxed(width, depth, cut, y, { nx = 3, nz = 2, x = 0, z = 0 } = {}) {
  const [w, d] = [width / 2, depth / 2],
    points = [];
  const side = (from, to, count) => {
    for (let i = 0; i <= count; i++)
      points.push(
        at(x + from[0] + ((to[0] - from[0]) * i) / count, y, z + from[1] + ((to[1] - from[1]) * i) / count),
      );
  };
  side([w, -d + cut], [w, d - cut], nz);
  side([w - cut, d], [-w + cut, d], nx);
  side([-w, d - cut], [-w, -d + cut], nz);
  side([-w + cut, -d], [w - cut, -d], nx);
  return points;
}

/** Which wall a plate of `boxed` is on: right, front, left, back or corner. */
export function wallOf(i, { nx = 3, nz = 2 } = {}) {
  const lengths = [nz, 1, nx, 1, nz, 1, nx, 1],
    names = ['right', 'corner', 'front', 'corner', 'left', 'corner', 'back', 'corner'];
  let left = i,
    k = 0;
  while (left >= lengths[k]) left -= lengths[k++];
  return names[k];
}

/** The same [x, y] outline, from left to right over the top, at each `z`. */
export const vaulted = (outline, stations) => stations.map((z) => outline.map(([x, y]) => at(x, y, z)));

// ---------------------------------------------------------------- shapes ---
const isSame = (a, b) => a.distanceToSquared(b) < 1e-8;
const without = (corners) =>
  corners.filter((corner, i) => !isSame(corner, corners[(i + 1) % corners.length]));
const middleOf = (corners) =>
  corners.reduce((sum, corner) => sum.add(corner), at(0, 0, 0)).divideScalar(corners.length);

function facing(corners) {
  const normal = at(0, 0, 0),
    middle = middleOf(corners);
  corners.forEach((corner, i) =>
    normal.add(
      corner
        .clone()
        .sub(middle)
        .cross(corners[(i + 1) % corners.length].clone().sub(middle)),
    ),
  );
  return normal.normalize();
}

/** Every corner moved in along both its edges. */
const drawnIn = (corners, by) =>
  corners.map((corner, i) => {
    const before = corners[(i + corners.length - 1) % corners.length],
      after = corners[(i + 1) % corners.length],
      towards = (other) => {
        const way = other.clone().sub(corner),
          length = way.length();
        return way.multiplyScalar(Math.min(by, length * 0.45) / length);
      };
    return corner.clone().add(towards(before)).add(towards(after));
  });

export class Hull extends Kit {
  constructor() {
    super();
    this.flats = new Map();
    this.panes = [];
  }

  /** A flat shape with its corners the right way round for whoever looks at it. */
  face(look, corners) {
    if (!this.flats.has(look)) this.flats.set(look, []);
    const list = this.flats.get(look);
    for (let i = 1; i < corners.length - 1; i++)
      for (const { x, y, z } of [corners[0], corners[i], corners[i + 1]]) list.push(x, y, z);
  }

  /** A pane of glass. */
  pane(corners) {
    for (let i = 1; i < corners.length - 1; i++)
      for (const { x, y, z } of [corners[0], corners[i], corners[i + 1]]) this.panes.push(x, y, z);
  }

  /** A plate that stands `lift` proud of a face, with slanting edges. */
  plate(look, face, { gap = 0.03, lift = 0.05, bevel = 0.025 } = {}) {
    const corners = without(face);
    if (corners.length < 3) return;
    const out = facing(corners).multiplyScalar(lift),
      foot = drawnIn(corners, gap),
      top = drawnIn(corners, gap + bevel).map((corner) => corner.add(out));
    this.face(look, top);
    foot.forEach((corner, i) => {
      const next = (i + 1) % foot.length;
      this.face(look, [corner, foot[next], top[next], top[i]]);
    });
  }

  /**
   * Joins up rows of points. `lookOf(row, i)` says what goes on each face: a paint, 'window', 'glass',
   * or nothing for the bare dark body.
   */
  skin(rows, lookOf, { isOpen = false, ...plate } = {}) {
    const count = rows[0].length - (isOpen ? 1 : 0);
    for (let row = 0; row < rows.length - 1; row++)
      for (let i = 0; i < count; i++) {
        const next = (i + 1) % rows[0].length,
          corners = without([rows[row][i], rows[row + 1][i], rows[row + 1][next], rows[row][next]]);
        if (corners.length > 2) this.cover(lookOf(row, i), corners, plate);
      }
    return this;
  }

  cover(look, corners, plate) {
    if (look === 'glass') return this.pane(corners);
    this.face(PAINTS.dark, corners);
    if (look === 'window') this.glazing(corners);
    else if (look) this.plate(look, corners, plate);
  }

  /** A lit window with a bar down its middle. */
  glazing(corners) {
    this.plate(PAINTS.window, corners, { gap: 0.07, lift: 0.015, bevel: 0.01 });
    if (corners.length !== 4) return;
    const out = facing(corners).multiplyScalar(0.02),
      half = (a, b) => corners[a].clone().add(corners[b]).multiplyScalar(0.5).add(out);
    this.beam(PAINTS.dark, half(0, 3), half(1, 2), 0.04);
  }

  /** Closes a ring off at the top. */
  lid(ring, look = PAINTS.armour, plate) {
    this.cover(look, [...ring].reverse(), plate);
  }

  /** A square bar between two points. */
  beam(look, from, to, thick = 0.06, wide = thick) {
    const way = to.clone().sub(from);
    if (way.lengthSq() < 1e-8) return;
    way.normalize();
    const across = (Math.abs(way.y) > 0.99 ? at(0, 0, 1) : at(0, 1, 0)).cross(way).normalize(),
      up = way.clone().cross(across);
    across.multiplyScalar(wide / 2);
    up.multiplyScalar(thick / 2);
    const end = (middle) =>
      [
        [-1, -1],
        [1, -1],
        [1, 1],
        [-1, 1],
      ].map(([a, b]) => middle.clone().addScaledVector(across, a).addScaledVector(up, b));
    const [near, far] = [end(from), end(to)];
    this.face(look, far);
    this.face(look, [...near].reverse());
    near.forEach((corner, i) => {
      const next = (i + 1) % 4;
      this.face(look, [corner, near[next], far[next], far[i]]);
    });
  }

  /** Bars all the way round a ring, or along a line. */
  trace(look, points, thick = 0.035, isOpen = false) {
    points.forEach((point, i) => {
      if (isOpen && i === points.length - 1) return;
      this.beam(look, point, points[(i + 1) % points.length], thick);
    });
  }

  box(look, width, height, depth, x, y, z) {
    this.add(new THREE.BoxGeometry(width, height, depth), look, x, y, z);
  }

  /** A sheet of solar cells. */
  cells(corners) {
    const sheet = new THREE.BufferGeometry(),
      order = [0, 1, 2, 0, 2, 3];
    sheet.setAttribute(
      'position',
      new THREE.Float32BufferAttribute(
        order.flatMap((i) => corners[i].toArray()),
        3,
      ),
    );
    sheet.computeVertexNormals();
    this.add(sheet, solarCells);
    const across = [0, 0, 255, 255],
      along = [0, 255, 255, 0],
      { cell } = sheet.attributes;
    order.forEach((corner, i) => cell.setXYZW(i, across[corner] / 255, along[corner] / 255, 0, 0));
  }

  finish() {
    for (const [look, list] of this.flats) {
      const flat = new THREE.BufferGeometry();
      flat.setAttribute('position', new THREE.Float32BufferAttribute(list, 3));
      flat.computeVertexNormals();
      this.add(flat, look);
    }
    this.parts.forEach(shade);
    const made = super.finish();
    if (this.panes.length) {
      made.glass = new THREE.BufferGeometry();
      made.glass.setAttribute('position', new THREE.Float32BufferAttribute(this.panes, 3));
      made.glass.computeVertexNormals();
      made.glass.scale(1 / made.scale, 1 / made.scale, 1 / made.scale);
    }
    return made;
  }
}

/** Darker near the ground and underneath, where less of the sky is seen. */
function shade({ attributes: { position, normal, tint } }) {
  for (let i = 0; i < position.count; i++) {
    const height = Math.min(1, Math.max(0, position.getY(i) / SHADE_HEIGHT)),
      under = Math.max(0, -normal.getY(i)) * 0.45;
    tint.setW(i, Math.max(0.3, FOOT_SHADE + (1 - FOOT_SHADE) * height - under));
  }
}
