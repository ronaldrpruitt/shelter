// Air and light shared by every material, and the dome they colour.
import * as THREE from 'three';
import { air } from './air.js';
import { AIR } from './shaders/air.glsl.js';
import { BEAM_FRAGMENT, BEAM_VERTEX } from './shaders/beam.glsl.js';
import { patchShader } from './shaders/patch.js';
import { SKY_FRAGMENT, SKY_VERTEX } from './shaders/sky.glsl.js';

export { air, AIR };
export { Puffs } from './puffs.js';

/** Adds the haze to a built-in material that already has a vW world-position varying. */
export function addAir(shader) {
  Object.assign(shader.uniforms, air);
  shader.fragmentShader = patchShader(shader.fragmentShader, {
    '#include <common>': '#include <common>\n' + AIR,
    '#include <fog_fragment>': 'gl_FragColor.rgb = haze(gl_FragColor.rgb, vW);',
  });
}

export function makeSky(detail) {
  const material = new THREE.ShaderMaterial({
    side: THREE.BackSide,
    depthWrite: false,
    uniforms: { ...air, uDetail: { value: detail }, uT: { value: 0 } },
    vertexShader: SKY_VERTEX,
    fragmentShader: SKY_FRAGMENT,
  });
  const dome = new THREE.Mesh(new THREE.SphereGeometry(1, 48, 32), material);
  dome.frustumCulled = false;
  dome.renderOrder = -1;
  return dome;
}

/** Cone of dusty light under a lamp. Local -y is the way it shines. */
export function beamMaterial(shared) {
  return new THREE.ShaderMaterial({
    transparent: true,
    depthWrite: false,
    side: THREE.DoubleSide,
    blending: THREE.AdditiveBlending,
    uniforms: { uNight: air.uNight, uFog: air.uFog, uGlow: shared.uGlow },
    vertexShader: BEAM_VERTEX,
    fragmentShader: BEAM_FRAGMENT,
  });
}
