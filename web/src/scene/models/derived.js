// Models made from other models once those have loaded.
import * as THREE from 'three';
import { models } from './registry.js';

/** A 20-triangle stone for the thousands too small to deserve a model. */
export function addPebble() {
  const geometry = new THREE.IcosahedronGeometry(1, 0),
    position = geometry.attributes.position,
    count = position.count,
    rockTint = models.Rock0.solid.attributes.tint.array;
  for (let i = 0; i < count; i++) {
    const x = position.getX(i),
      y = position.getY(i),
      z = position.getZ(i),
      lump = 0.8 + 0.35 * Math.abs(Math.sin(x * 7 + y * 13 + z * 5));
    position.setXYZ(i, x * lump, y * lump * 0.7, z * lump * 0.85);
  }
  geometry.computeVertexNormals();
  const tint = new Uint8Array(count * 4),
    look = new Uint8Array(count * 4);
  for (let i = 0; i < count; i++) {
    for (let channel = 0; channel < 3; channel++) tint[i * 4 + channel] = rockTint[channel];
    tint[i * 4 + 3] = 235;
    look[i * 4 + 1] = 240;
  }
  geometry.setAttribute('tint', new THREE.BufferAttribute(tint, 4, true));
  geometry.setAttribute('look', new THREE.BufferAttribute(look, 4));
  geometry.setAttribute('cell', new THREE.BufferAttribute(new Uint8Array(count * 4), 4, true));
  models.Pebble = { scale: 0.62, solid: geometry, glass: null };
}
