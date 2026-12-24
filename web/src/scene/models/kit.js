// Puts a model together from simple shapes, in the form the solid material draws: see shaders/solid.glsl.js.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

const FULL = 255;

/** `metal`, `rough` and `glow` run from 0 to 1. */
export const paint = (color, { metal = 0, rough = 0.6, glow = 0 } = {}) => ({
  tint: [
    ...new THREE.Color(color)
      .convertLinearToSRGB()
      .toArray()
      .map((part) => Math.round(part * FULL)),
    FULL,
  ],
  look: [metal * FULL, rough * FULL, glow * FULL, 0].map(Math.round),
});

/** The same four bytes for every corner. */
const evenly = (count, bytes, isNormalised) =>
  new THREE.BufferAttribute(
    Uint8Array.from({ length: count * 4 }, (_, i) => bytes[i % 4]),
    4,
    isNormalised,
  );

export class Kit {
  constructor() {
    this.parts = [];
  }

  add(geometry, { tint, look }, x = 0, y = 0, z = 0) {
    const part = geometry.index ? geometry.toNonIndexed() : geometry,
      count = part.attributes.position.count;
    part.deleteAttribute('uv');
    part.translate(x, y, z);
    part.setAttribute('tint', evenly(count, tint, true));
    part.setAttribute('look', evenly(count, look, false));
    part.setAttribute('cell', evenly(count, [0, 0, 0, 0], true));
    this.parts.push(part);
  }

  /** { scale, solid, glass }, as in the registry. */
  finish() {
    const solid = mergeGeometries(this.parts),
      { position } = solid.attributes,
      scale = position.array.reduce((most, value) => Math.max(most, Math.abs(value)), 0);
    solid.scale(1 / scale, 1 / scale, 1 / scale);
    solid.setIndex([...position.array.keys()].slice(0, position.count));
    solid.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1.75);
    return { scale, solid, glass: null };
  }
}

/** A pipe through a list of points. */
export const tube = (points, radius) =>
  new THREE.TubeGeometry(
    new THREE.CatmullRomCurve3(points.map((at) => new THREE.Vector3(...at))),
    24,
    radius,
    8,
  );

/** A round bar from left to right. */
export const bar = (length, radius) => new THREE.CapsuleGeometry(radius, length, 4, 10).rotateZ(Math.PI / 2);

/** An upright panel with rounded corners, its back at z = 0. */
export function slab(width, height, depth, corner = 0.07) {
  const shape = new THREE.Shape(),
    [x, y] = [width / 2, height / 2];
  shape.moveTo(-x + corner, -y);
  shape.lineTo(x - corner, -y).quadraticCurveTo(x, -y, x, -y + corner);
  shape.lineTo(x, y - corner).quadraticCurveTo(x, y, x - corner, y);
  shape.lineTo(-x + corner, y).quadraticCurveTo(-x, y, -x, y - corner);
  shape.lineTo(-x, -y + corner).quadraticCurveTo(-x, -y, -x + corner, -y);
  return new THREE.ExtrudeGeometry(shape, {
    depth,
    bevelSize: 0.012,
    bevelThickness: 0.012,
    bevelSegments: 2,
  });
}

/** An outline of [z, y] points drawn out from left to right, its middle at x = 0. */
export function drawnOut(outline, width) {
  const shape = new THREE.Shape(outline.map(([z, y]) => new THREE.Vector2(z, y)));
  return new THREE.ExtrudeGeometry(shape, { depth: width, bevelEnabled: false })
    .rotateY(-Math.PI / 2)
    .translate(width / 2, 0, 0);
}

/** An outline of [x, y] points seen from the front, `depth` thick, its middle at z = 0. */
export const cutOut = (outline, depth) =>
  new THREE.ExtrudeGeometry(new THREE.Shape(outline.map(([x, y]) => new THREE.Vector2(x, y))), {
    depth,
    bevelEnabled: false,
  }).translate(0, 0, -depth / 2);
