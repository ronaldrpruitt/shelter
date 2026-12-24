// The shield over the base: hard to see straight through, bright at the edge, with something crawling over it.
import * as THREE from 'three';
import { SHIELD_DOME_FRAGMENT, SHIELD_DOME_VERTEX } from '../shaders/shieldDome.glsl.js';
import { shared } from '../shared.js';

/** In metres. */
export function makeShield(radius, height) {
  const dome = new THREE.Mesh(
    new THREE.SphereGeometry(1, 64, 20, 0, Math.PI * 2, 0, Math.PI / 2),
    new THREE.ShaderMaterial({
      transparent: true,
      depthWrite: false,
      side: THREE.DoubleSide,
      blending: THREE.AdditiveBlending,
      uniforms: { uClock: shared.uClock },
      vertexShader: SHIELD_DOME_VERTEX,
      fragmentShader: SHIELD_DOME_FRAGMENT,
    }),
  );
  dome.scale.set(radius, height, radius);
  dome.renderOrder = 4;
  return dome;
}

export class ShieldDome {
  constructor(base) {
    this.base = base;
    this.dome = null; // only made once somebody has a shield
  }

  show(isOn) {
    if (isOn && !this.dome) {
      this.dome = makeShield(40, 14);
      this.base.add(this.dome);
    }
    if (this.dome) this.dome.visible = isOn;
  }
}
