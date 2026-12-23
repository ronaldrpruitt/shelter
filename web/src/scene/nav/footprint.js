// The outline of a model where a person would bump into it, and the height of any deck they can stand on.
import { clamp } from '../maths.js';
import { models } from '../models/registry.js';
import { CELL } from './grid.js';

const CELL_SIZE = CELL * 0.5, // finer than the walking grid, so nothing thin is missed
  TOUCHING = CELL_SIZE * 0.75,
  OVERHEAD = 1, // anything higher than this can be walked under
  STEP_UP = 0.34; // anything lower than this can be stepped onto
const footprints = {};

function distanceToEdge(x, z, a, b) {
  const lengthSquared = (b.x - a.x) ** 2 + (b.z - a.z) ** 2,
    along = lengthSquared
      ? clamp(((x - a.x) * (b.x - a.x) + (z - a.z) * (b.z - a.z)) / lengthSquared, 0, 1)
      : 0;
  return Math.hypot(x - a.x - (b.x - a.x) * along, z - a.z - (b.z - a.z) * along);
}

/** Whether a triangle seen from above covers a point, or comes close enough to touch it. */
function covers([a, b, c], x, z) {
  const area = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
  if (Math.abs(area) > 1e-9) {
    const nearA = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / area,
      nearB = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / area;
    if (nearA >= 0 && nearB >= 0 && nearA + nearB <= 1) return true;
  }
  return (
    distanceToEdge(x, z, a, b) < TOUCHING ||
    distanceToEdge(x, z, b, c) < TOUCHING ||
    distanceToEdge(x, z, c, a) < TOUCHING
  );
}

function stampTriangle(footprint, triangle) {
  const lowest = Math.min(...triangle.map((corner) => corner.y)),
    highest = Math.max(...triangle.map((corner) => corner.y));
  if (lowest > OVERHEAD || highest < 0.02) return;
  const xs = triangle.map((corner) => corner.x),
    zs = triangle.map((corner) => corner.z),
    first = (values) => Math.floor((Math.min(...values) - TOUCHING) / CELL_SIZE),
    last = (values) => (Math.max(...values) + TOUCHING) / CELL_SIZE,
    { solid, deck, half, width } = footprint;
  for (let u = first(xs); u <= last(xs); u++)
    for (let v = first(zs); v <= last(zs); v++) {
      const cell = (v + half) * width + u + half;
      if (cell < 0 || cell >= solid.length) continue;
      if (!covers(triangle, (u + 0.5) * CELL_SIZE, (v + 0.5) * CELL_SIZE)) continue;
      if (highest > STEP_UP) solid[cell] = 1;
      else deck[cell] = Math.max(deck[cell], highest);
    }
}

/** { solid, deck, half, width, cellSize }: a square grid with the model in the middle, `half` cells each way. */
export function footprintOf(name) {
  if (footprints[name]) return footprints[name];
  const { solid: geometry, scale } = models[name],
    position = geometry.attributes.position,
    index = geometry.index.array,
    half = Math.ceil(scale / CELL_SIZE) + 2,
    width = half * 2;
  const footprint = {
    solid: new Uint8Array(width * width),
    deck: new Float32Array(width * width),
    half,
    width,
    cellSize: CELL_SIZE,
  };
  const corner = (i) => ({
    x: position.getX(i) * scale,
    y: position.getY(i) * scale,
    z: position.getZ(i) * scale,
  });
  for (let i = 0; i < index.length; i += 3)
    stampTriangle(footprint, [corner(index[i]), corner(index[i + 1]), corner(index[i + 2])]);
  return (footprints[name] = footprint);
}
