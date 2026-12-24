// The shapes guns are made of. Barrel along x, y is up.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

const ROUNDED = {
  bevelEnabled: true,
  bevelThickness: 0.0035,
  bevelSize: 0.0035,
  bevelSegments: 4,
  curveSegments: 8,
};
/** One mesh for each material instead of a hundred small ones: a phone draws that many times faster. */
export function fuse(parts) {
  const byMaterial = new Map();
  for (const part of parts) {
    part.updateMatrix();
    const shape = (part.geometry.index ? part.geometry.toNonIndexed() : part.geometry.clone()).applyMatrix4(
      part.matrix,
    );
    byMaterial.set(part.material, [...(byMaterial.get(part.material) || []), shape]);
  }
  return [...byMaterial].map(([material, shapes]) => new THREE.Mesh(mergeGeometries(shapes), material));
}

export function plate(corners, thickness, material) {
  const outline = new THREE.Shape(corners.map(([along, up]) => new THREE.Vector2(along, up))),
    depth = thickness - ROUNDED.bevelThickness * 2,
    shape = new THREE.ExtrudeGeometry(outline, { ...ROUNDED, depth });
  return new THREE.Mesh(shape.translate(0, 0, -depth / 2), material);
}

export function tube(radius, length, [along, up, aside = 0], material, end = radius) {
  const mesh = new THREE.Mesh(new THREE.CylinderGeometry(end, radius, length, 28), material);
  mesh.rotation.z = -Math.PI / 2;
  mesh.position.set(along, up, aside);
  return mesh;
}

/** A small block with soft edges. */
export function lug([length, tall, wide], [along, up, aside], material, slant = 0) {
  const [half, high] = [length / 2, tall / 2],
    edge = Math.min(0.0012, tall / 4, length / 4),
    outline = new THREE.Shape([
      new THREE.Vector2(-half + edge, -high + edge),
      new THREE.Vector2(half - edge, -high + edge),
      new THREE.Vector2(half - edge, high - edge),
      new THREE.Vector2(-half + edge, high - edge),
    ]),
    depth = Math.max(0.0004, wide - edge * 2),
    shape = new THREE.ExtrudeGeometry(outline, {
      depth,
      bevelThickness: edge,
      bevelSize: edge,
      bevelSegments: 2,
    }),
    mesh = new THREE.Mesh(shape.translate(0, 0, -depth / 2), material);
  mesh.position.set(along, up, aside);
  mesh.rotation.z = slant;
  return mesh;
}

export function screw(along, up, side, material) {
  const mesh = new THREE.Mesh(new THREE.CylinderGeometry(0.0034, 0.0034, 0.002, 14), material);
  mesh.rotation.x = Math.PI / 2;
  mesh.position.set(along, up, side);
  return mesh;
}
