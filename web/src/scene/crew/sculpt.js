// Smooth shapes for a body: a skin stretched over a row of oval rings, rounded off at both ends.
import * as THREE from 'three';

const AROUND = 16, // points round each ring
  BETWEEN = 3, // extra rings between two given ones
  CAP_STEPS = 3;

/** A smooth curve through four numbers, between the middle two. */
const curve = (a, b, c, d, t) =>
  0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3);

/** Fills in the rings between the given ones. */
function smooth(rings) {
  const at = (i) => rings[Math.min(rings.length - 1, Math.max(0, i))],
    filled = [];
  for (let i = 0; i < rings.length - 1; i++)
    for (let step = 0; step < BETWEEN; step++) {
      const near = [at(i - 1), at(i), at(i + 1), at(i + 2)];
      filled.push(at(i).map((_, k) => curve(...near.map((ring) => ring[k]), step / BETWEEN)));
    }
  return [...filled, rings.at(-1)];
}

/** Rings that close an end like the end of an egg. `way` is 1 for the top and -1 for the bottom. */
function cap([height, deep, wide, x, z], way) {
  const rise = Math.min(deep, wide) * 0.6;
  return Array.from({ length: CAP_STEPS }, (_, i) => {
    const angle = ((i + 1) / CAP_STEPS) * Math.PI * 0.499;
    return [height + way * rise * Math.sin(angle), deep * Math.cos(angle), wide * Math.cos(angle), x, z];
  });
}

function pointOn([height, deep, wide, x, z], step, squareness) {
  const angle = (step / AROUND) * Math.PI * 2,
    bulge = (value) => Math.sign(value) * Math.abs(value) ** (2 / squareness);
  return [x + deep * bulge(Math.cos(angle)), height, z - wide * bulge(Math.sin(angle))];
}

/**
 * rings, from the bottom up: [height, half depth, half width, x, z]
 * squareness: 2 is an oval, more is closer to a rounded box
 */
export function loft(rings, squareness = 2) {
  const [bottom, top] = [rings[0], rings.at(-1)],
    all = [...cap(bottom, -1).reverse(), ...smooth(rings), ...cap(top, 1)],
    points = [],
    faces = [];
  for (const ring of all) for (let i = 0; i < AROUND; i++) points.push(...pointOn(ring, i, squareness));
  for (let row = 0; row < all.length - 1; row++)
    for (let i = 0; i < AROUND; i++) {
      const next = (i + 1) % AROUND,
        [a, b] = [row * AROUND + i, row * AROUND + next];
      faces.push(a, b, a + AROUND, b, b + AROUND, a + AROUND);
    }
  const shape = new THREE.BufferGeometry();
  shape.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
  shape.setIndex(faces);
  shape.computeVertexNormals();
  return shape;
}

/** An egg. `radii` and `centre` are [forward, up, across]. */
export function egg(radii, centre) {
  const shape = new THREE.SphereGeometry(1, 16, 12).scale(...radii).translate(...centre);
  shape.deleteAttribute('uv');
  return shape;
}
