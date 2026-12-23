// Specks of dust drifting past the camera, thicker and faster in a storm.
import * as THREE from 'three';
import { DUST_FRAGMENT, DUST_VERTEX } from '../shaders/dust.glsl.js';

const SPECKS = 420;

export class AirborneDust {
  constructor(scene) {
    const positions = new Float32Array(SPECKS * 3).map(() => Math.random());
    this.uniforms = {
      t: { value: 0 },
      c: { value: new THREE.Vector3() },
      s: { value: 0 },
      col: { value: new THREE.Color() },
    };
    const points = new THREE.Points(
      new THREE.BufferGeometry().setAttribute('position', new THREE.BufferAttribute(positions, 3)),
      new THREE.ShaderMaterial({
        transparent: true,
        depthWrite: false,
        uniforms: this.uniforms,
        vertexShader: DUST_VERTEX,
        fragmentShader: DUST_FRAGMENT,
      }),
    );
    points.frustumCulled = false;
    points.renderOrder = 5;
    scene.add(points);
  }

  /** centre: the middle of the view. storm: 0 to 1. */
  step(clock, storm, centre) {
    this.uniforms.t.value = clock;
    this.uniforms.s.value = storm;
    this.uniforms.c.value.set(centre.x, 0, centre.z);
  }

  tint(horizon) {
    this.uniforms.col.value.copy(horizon).multiplyScalar(1.2);
  }
}
