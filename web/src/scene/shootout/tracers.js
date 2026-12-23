// Shots seen from close by: bolts of light that fly, a flash at the muzzle, sparks and dust where they land.
import * as THREE from 'three';
import { jitter } from '../maths.js';

const SPEED = 85, // metres a second: fast, but the eye can follow it
  LENGTH = 1.5,
  COLOURS = { ours: [3, 6.5, 9], theirs: [10, 1.5, 0.6] },
  FLASH = { life: 0.06, from: 0.16, to: 0.05, a: 1, c: [7, 8, 9] },
  FAR_FLASH = { life: 0.09, from: 0.45, to: 0.15, a: 1, c: [10, 4, 2] },
  SPARK = { life: 0.45, from: 0.07, to: 0.02, a: 1, c: [9, 5, 1.6] },
  DUST = { life: 1.3, from: 0.15, to: 1.1, a: 0.5 },
  SMOKE = { life: 0.8, from: 0.03, to: 0.22, a: 0.12, c: [0.5, 0.45, 0.42] };
const geometry = new THREE.BoxGeometry(0.035, 0.035, 1);

export class Tracers {
  constructor(group, puffs) {
    this.group = group;
    this.puffs = puffs;
    this.bolts = [];
    this.light = new THREE.PointLight('#bfe4ff', 0, 7);
    group.add(this.light);
  }

  shoot(from, to, { isOurs, isHit, isMine = false }) {
    const bolt = this.freeBolt();
    Object.assign(bolt, { from: from.clone(), way: to.clone().sub(from), gone: 0, isHit, isFlying: true });
    bolt.length = bolt.way.length();
    bolt.way.normalize();
    bolt.mesh.material.color.setRGB(...(isOurs ? COLOURS.ours : COLOURS.theirs));
    bolt.mesh.visible = true;
    this.puffs.add(from.x, from.y, from.z, 0, 0, 0, isMine ? FLASH : FAR_FLASH);
    if (!isMine) return;
    this.puffs.add(from.x, from.y, from.z, jitter(0.3), 0.35, jitter(0.3), SMOKE);
    this.light.position.copy(from);
    this.light.intensity = 9;
  }

  freeBolt() {
    const free = this.bolts.find((bolt) => !bolt.isFlying);
    if (free) return free;
    const mesh = new THREE.Mesh(geometry, new THREE.MeshBasicMaterial({ color: 0xffffff, fog: false })),
      bolt = { mesh };
    mesh.frustumCulled = false;
    this.group.add(mesh);
    this.bolts.push(bolt);
    return bolt;
  }

  step(dt) {
    this.light.intensity *= Math.exp(-dt * 24);
    for (const bolt of this.bolts) if (bolt.isFlying) this.fly(bolt, dt);
  }

  fly(bolt, dt) {
    const { mesh, from, way, length } = bolt;
    bolt.gone += SPEED * dt;
    if (bolt.gone >= length) {
      bolt.isFlying = mesh.visible = false;
      this.land(from.clone().addScaledVector(way, length), bolt.isHit);
      return;
    }
    const long = Math.min(LENGTH, length * 0.4);
    mesh.position.copy(from).addScaledVector(way, bolt.gone);
    mesh.lookAt(mesh.position.clone().add(way));
    mesh.scale.z = long;
  }

  land({ x, y, z }, isHit) {
    const { puffs } = this;
    for (let i = 0; i < (isHit ? 9 : 5); i++)
      puffs.add(x, y, z, jitter(3.4), Math.random() * 2.6, jitter(3.4), SPARK);
    if (!isHit) for (let i = 0; i < 2; i++) puffs.add(x, y, z, jitter(0.8), 0.7, jitter(0.8), DUST);
  }
}
