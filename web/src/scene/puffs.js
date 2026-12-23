// Steam, wheel dust, thruster plumes, dust devils: one pool of soft sprites.
import * as THREE from 'three';
import { air } from './air.js';
import { PUFFS_FRAGMENT, PUFFS_VERTEX } from './shaders/puffs.glsl.js';

const DUST_COLOUR = [0.62, 0.36, 0.2];
const CHANGING = ['position', 'look', 'sz'];

export class Puffs {
  constructor(scene, count = 420) {
    this.count = count;
    this.last = 0;
    this.positions = new Float32Array(count * 3);
    this.looks = new Float32Array(count * 4); // colour, then opacity now
    this.velocities = new Float32Array(count * 3);
    this.life = new Float32Array(count);
    this.lifetimes = new Float32Array(count).fill(1);
    this.sizeRanges = new Float32Array(count * 2);
    this.sizes = new Float32Array(count);
    this.opacities = new Float32Array(count);
    this.geometry = new THREE.BufferGeometry();
    this.geometry.setAttribute('position', new THREE.BufferAttribute(this.positions, 3));
    this.geometry.setAttribute('look', new THREE.BufferAttribute(this.looks, 4));
    this.geometry.setAttribute('sz', new THREE.BufferAttribute(this.sizes, 1));
    this.mat = new THREE.ShaderMaterial({
      transparent: true,
      depthWrite: false,
      uniforms: { ...air, uH: { value: 900 }, uLit: { value: 1 } },
      vertexShader: PUFFS_VERTEX,
      fragmentShader: PUFFS_FRAGMENT,
    });
    const points = new THREE.Points(this.geometry, this.mat);
    points.frustumCulled = false;
    points.renderOrder = 6;
    scene.add(points);
  }

  /** One sprite. It grows from `from` to `to` metres, `a` is its opacity, `c` its colour. The oldest makes way. */
  add(x, y, z, vx, vy, vz, { life = 2, from = 0.3, to = 1.4, a = 0.3, c = DUST_COLOUR } = {}) {
    const i = (this.last = (this.last + 1) % this.count),
      xyz = i * 3;
    this.positions[xyz] = x;
    this.positions[xyz + 1] = y;
    this.positions[xyz + 2] = z;
    this.velocities[xyz] = vx;
    this.velocities[xyz + 1] = vy;
    this.velocities[xyz + 2] = vz;
    this.life[i] = this.lifetimes[i] = life;
    this.sizeRanges[i * 2] = from;
    this.sizeRanges[i * 2 + 1] = to;
    this.opacities[i] = a;
    this.looks.set(c, i * 4);
  }

  step(dt) {
    for (let i = 0; i < this.count; i++) {
      if (this.life[i] > 0) this.advance(i, dt);
      else {
        this.looks[i * 4 + 3] = 0;
        this.sizes[i] = 0;
      }
    }
    for (const name of CHANGING) this.geometry.attributes[name].needsUpdate = true;
  }

  advance(i, dt) {
    this.life[i] -= dt;
    const xyz = i * 3,
      age = 1 - Math.max(0, this.life[i]) / this.lifetimes[i],
      drag = 1 - dt * 0.7;
    for (let axis = 0; axis < 3; axis++) {
      this.positions[xyz + axis] += this.velocities[xyz + axis] * dt;
      this.velocities[xyz + axis] *= drag;
    }
    const from = this.sizeRanges[i * 2],
      to = this.sizeRanges[i * 2 + 1];
    this.sizes[i] = from + (to - from) * Math.sqrt(age);
    this.looks[i * 4 + 3] = this.opacities[i] * Math.min(1, age * 8) * (1 - age);
  }
}
