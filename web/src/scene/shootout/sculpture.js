// Shapes that flow into each other, the way a hand does: rounded sticks melted together, and a skin drawn over them.
import * as THREE from 'three';

/** Distance to a stick with a round end of its own size at either side. */
function stickDistance(x, y, z, [ax, ay, az], [bx, by, bz], ra, rb) {
  const [px, py, pz, dx, dy, dz] = [x - ax, y - ay, z - az, bx - ax, by - ay, bz - az],
    along = Math.max(0, Math.min(1, (px * dx + py * dy + pz * dz) / (dx * dx + dy * dy + dz * dz))),
    [ox, oy, oz] = [px - dx * along, py - dy * along, pz - dz * along];
  return Math.sqrt(ox * ox + oy * oy + oz * oz) - (ra + (rb - ra) * along);
}

/** sticks: [from, to, radius there, radius here, how softly it joins what came before]. */
export function meltTogether(sticks) {
  return (x, y, z) => {
    let nearest = 1;
    for (const [from, to, ra, rb, soft] of sticks) {
      const distance = stickDistance(x, y, z, from, to, ra, rb),
        mix = Math.max(0, soft - Math.abs(nearest - distance)) / soft;
      nearest = Math.min(nearest, distance) - mix * mix * soft * 0.25;
    }
    return nearest;
  };
}

function boundsOf(sticks, margin) {
  const box = new THREE.Box3();
  for (const [from, to, ra, rb] of sticks)
    for (const [point, radius] of [
      [from, ra],
      [to, rb],
    ])
      box.union(
        new THREE.Box3().setFromCenterAndSize(
          new THREE.Vector3(...point),
          new THREE.Vector3().setScalar(radius * 2),
        ),
      );
  return box.expandByScalar(margin);
}

const CORNERS = [0, 1, 2, 3, 4, 5, 6, 7].map((i) => [i & 1, (i >> 1) & 1, (i >> 2) & 1]);
const EDGES = CORNERS.flatMap((_, a) => [1, 2, 4].filter((bit) => !(a & bit)).map((bit) => [a, a | bit]));

/** Values of `field` on a grid over `box`. */
function sampleGrid(field, box, cell) {
  const size = box.getSize(new THREE.Vector3()),
    [nx, ny, nz] = size.toArray().map((length) => Math.ceil(length / cell) + 1),
    values = new Float32Array(nx * ny * nz),
    at = (i, j, k) => i + nx * (j + ny * k);
  for (let k = 0; k < nz; k++)
    for (let j = 0; j < ny; j++)
      for (let i = 0; i < nx; i++)
        values[at(i, j, k)] = field(box.min.x + i * cell, box.min.y + j * cell, box.min.z + k * cell);
  return { nx, ny, nz, values, at };
}

/** Where the skin passes through one cell of the grid, or null. */
function crossing({ values, at }, i, j, k) {
  const corner = CORNERS.map(([a, b, c]) => values[at(i + a, j + b, k + c)]);
  if (corner.every((value) => value > 0) || corner.every((value) => value <= 0)) return null;
  const sum = [0, 0, 0];
  let count = 0;
  for (const [a, b] of EDGES) {
    if (corner[a] > 0 === corner[b] > 0) continue;
    const share = corner[a] / (corner[a] - corner[b]);
    for (let axis = 0; axis < 3; axis++)
      sum[axis] += CORNERS[a][axis] + (CORNERS[b][axis] - CORNERS[a][axis]) * share;
    count++;
  }
  return sum.map((value) => value / count);
}

/** Every cell of the grid from `first` on, one after another. */
function eachCell({ nx, ny, nz }, first, visit) {
  for (let k = first; k < nz - 1; k++)
    for (let j = first; j < ny - 1; j++) for (let i = first; i < nx - 1; i++) visit(i, j, k);
}

/** For each way the skin can face: the next point along, and the four cells round that edge. */
const FACES = [
  [
    [1, 0, 0],
    [
      [0, 1, 1],
      [0, 0, 1],
      [0, 1, 0],
      [0, 0, 0],
    ],
  ],
  [
    [0, 1, 0],
    [
      [1, 0, 1],
      [1, 0, 0],
      [0, 0, 1],
      [0, 0, 0],
    ],
  ],
  [
    [0, 0, 1],
    [
      [1, 1, 0],
      [0, 1, 0],
      [1, 0, 0],
      [0, 0, 0],
    ],
  ],
];

/** Draws a smooth skin where `field` is zero. */
function skin(field, box, cell) {
  const grid = sampleGrid(field, box, cell),
    { values, at } = grid,
    index = new Int32Array(values.length).fill(-1),
    points = [],
    faces = [];
  eachCell(grid, 0, (i, j, k) => {
    const inside = crossing(grid, i, j, k);
    if (!inside) return;
    index[at(i, j, k)] = points.length / 3;
    const { x, y, z } = box.min;
    points.push(x + (i + inside[0]) * cell, y + (j + inside[1]) * cell, z + (k + inside[2]) * cell);
  });
  eachCell(grid, 1, (i, j, k) => {
    const isInside = values[at(i, j, k)] <= 0;
    for (const [[di, dj, dk], cells] of FACES) {
      if (isInside === values[at(i + di, j + dj, k + dk)] <= 0) continue;
      const [a, b, c, d] = cells.map(([ci, cj, ck]) => index[at(i - ci, j - cj, k - ck)]);
      if (isInside) faces.push(a, b, c, b, d, c);
      else faces.push(a, c, b, b, c, d);
    }
  });
  return { points, faces };
}

/** A mesh shape made of sticks melted together. */
export function sculpt(sticks, cell) {
  const field = meltTogether(sticks),
    { points, faces } = skin(field, boundsOf(sticks, cell * 3), cell),
    normals = [],
    marks = [],
    e = cell * 0.5;
  for (let i = 0; i < points.length; i += 3) {
    const [x, y, z] = [points[i], points[i + 1], points[i + 2]],
      slope = new THREE.Vector3(
        field(x + e, y, z) - field(x - e, y, z),
        field(x, y + e, z) - field(x, y - e, z),
        field(x, y, z + e) - field(x, y, z - e),
      ).normalize();
    normals.push(slope.x, slope.y, slope.z);
    marks.push((x + z * 0.7) * 6, (y + z * 0.7) * 6);
  }
  const shape = new THREE.BufferGeometry();
  shape.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
  shape.setAttribute('normal', new THREE.Float32BufferAttribute(normals, 3));
  shape.setAttribute('uv', new THREE.Float32BufferAttribute(marks, 2));
  shape.setIndex(faces);
  return shape;
}

/**
 * A tube along a line, with a radius of its own at every point: radiusAt(share along, angle).
 * For sleeves, and the bands round them.
 */
export function sleeve(from, to, radiusAt, { along = 56, around = 44, flat = 0.94 } = {}) {
  const start = new THREE.Vector3(...from),
    way = new THREE.Vector3(...to).sub(start),
    forward = way.clone().normalize(),
    side = new THREE.Vector3(0, 0, 1).cross(forward).normalize(),
    up = forward.clone().cross(side),
    points = [],
    marks = [],
    faces = [];
  for (let i = 0; i <= along; i++)
    for (let j = 0; j <= around; j++) {
      const share = i / along,
        angle = (j / around) * Math.PI * 2,
        radius = radiusAt(share, angle),
        point = start.clone().addScaledVector(way, share);
      point
        .addScaledVector(side, Math.cos(angle) * radius)
        .addScaledVector(up, Math.sin(angle) * radius * flat);
      points.push(point.x, point.y, point.z);
      marks.push(j / around, share * way.length() * 3);
      if (i === along || j === around) continue;
      const here = i * (around + 1) + j;
      faces.push(here, here + 1, here + around + 1, here + 1, here + around + 2, here + around + 1);
    }
  const shape = new THREE.BufferGeometry();
  shape.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
  shape.setAttribute('uv', new THREE.Float32BufferAttribute(marks, 2));
  shape.setIndex(faces);
  shape.computeVertexNormals();
  return shape;
}
