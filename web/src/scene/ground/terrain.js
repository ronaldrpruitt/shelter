// The mesh of the land and the material it is drawn with.
import * as THREE from 'three';
import { shared } from '../shared.js';
import { GROUND_FRAGMENT_PATCHES, GROUND_VERTEX_PATCHES } from '../shaders/ground.glsl.js';
import { patchShader } from '../shaders/patch.js';
import { addAir } from '../sky.js';

const SPOKES = 260,
  EDGE = 760; // metres

/** Rings that widen with distance: metre-scale detail at the base, mountains at the edge. */
function ringRadii() {
  const radii = [0];
  for (let radius = 1.2; radius < EDGE; radius += Math.max(0.75, radius * 0.0235)) radii.push(radius);
  return radii;
}

/** The two triangles between this spoke and the next, from the ring inside to this one. */
function stitch(index, ring, spoke) {
  const next = (spoke + 1) % SPOKES,
    inner = (ring - 1) * SPOKES,
    outer = ring * SPOKES;
  index.push(inner + spoke, inner + next, outer + spoke, inner + next, outer + next, outer + spoke);
}

export function terrainGeometry(height) {
  const radii = ringRadii(),
    positions = new Float32Array(radii.length * SPOKES * 3),
    index = [];
  radii.forEach((radius, ring) => {
    for (let spoke = 0; spoke < SPOKES; spoke++) {
      const angle = (spoke / SPOKES) * Math.PI * 2,
        x = Math.cos(angle) * radius,
        z = Math.sin(angle) * radius,
        at = (ring * SPOKES + spoke) * 3;
      positions[at] = x;
      positions[at + 1] = height(x, z);
      positions[at + 2] = z;
      if (ring) stitch(index, ring, spoke);
    }
  });
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.BufferAttribute(positions, 3));
  geometry.setIndex(index);
  geometry.computeVertexNormals();
  return geometry;
}

export function terrainMaterial(uniforms) {
  const material = new THREE.MeshStandardMaterial({ roughness: 1, metalness: 0 });
  material.onBeforeCompile = (shader) => {
    Object.assign(shader.uniforms, shared, uniforms);
    addAir(shader);
    shader.vertexShader = patchShader(shader.vertexShader, GROUND_VERTEX_PATCHES);
    shader.fragmentShader = patchShader(shader.fragmentShader, GROUND_FRAGMENT_PATCHES);
  };
  return material;
}
