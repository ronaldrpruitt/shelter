// The materials every model is drawn with.
import * as THREE from 'three';
import { shared } from '../shared.js';
import { patchShader } from '../shaders/patch.js';
import { SOLID_FRAGMENT_PATCHES, SOLID_VERTEX_PATCHES } from '../shaders/solid.glsl.js';
import { addAir } from '../sky.js';

/** live: lit and working. dead: the same with its lamps out. glass: domes and windows. */
export const mats = {};

/** One material for everything solid. `build` is a uniform: the height a half-built thing has reached. */
export function solidMaterial({ glow = 1, build = null } = {}) {
  const material = new THREE.MeshStandardMaterial({ color: 0xffffff }),
    own = { uOn: { value: glow }, uBuild: build || { value: -1 } };
  material.onBeforeCompile = (shader) => {
    Object.assign(shader.uniforms, shared, own);
    addAir(shader);
    shader.vertexShader = patchShader(shader.vertexShader, SOLID_VERTEX_PATCHES);
    shader.fragmentShader = patchShader(shader.fragmentShader, SOLID_FRAGMENT_PATCHES);
  };
  material.customProgramCacheKey = () => 'solid';
  return material;
}

export function createMaterials() {
  mats.live = solidMaterial();
  mats.dead = solidMaterial({ glow: 0 });
  mats.glass = new THREE.MeshStandardMaterial({
    color: 0xbfe3dc,
    metalness: 0,
    roughness: 0.06,
    transparent: true,
    opacity: 0.2,
    depthWrite: false,
    side: THREE.DoubleSide,
    envMapIntensity: 1.6,
  });
}
