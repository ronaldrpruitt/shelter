// Models made from other models once those have loaded.
import * as THREE from 'three';
import { models } from './registry.js';

/** The gate comes as one piece: take the two leaves out of the frame, so they can stand open. */
export function splitGate() {
  const gate = models.WallGate,
    position = gate.solid.attributes.position,
    index = gate.solid.index,
    scale = gate.scale,
    parts = { GateFrame: [], GateLeft: [], GateRight: [] };
  const inLeaf = (vertex) =>
    Math.abs(position.getX(vertex) * scale) < 1.86 &&
    position.getY(vertex) * scale > 0.02 &&
    position.getY(vertex) * scale < 3.02;
  for (let i = 0; i < index.count; i += 3) {
    const triangle = [index.getX(i), index.getX(i + 1), index.getX(i + 2)],
      side = triangle.reduce((sum, vertex) => sum + position.getX(vertex), 0);
    if (!triangle.every(inLeaf)) parts.GateFrame.push(...triangle);
    else parts[side < 0 ? 'GateLeft' : 'GateRight'].push(...triangle);
  }
  for (const [name, indices] of Object.entries(parts)) {
    const geometry = new THREE.BufferGeometry();
    for (const [key, attribute] of Object.entries(gate.solid.attributes))
      geometry.setAttribute(key, attribute);
    geometry.setIndex(indices);
    models[name] = { ...gate, solid: geometry };
  }
}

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
