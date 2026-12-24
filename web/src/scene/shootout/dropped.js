// A gun somebody let go of: it flies a little, turns over, and ends up flat on its side.
import * as THREE from 'three';
import { jitter } from '../maths.js';

const GRAVITY = 5.6,
  THICK = 0.03,
  BOUNCE = 0.22,
  LIES_DOWN = 9; // how quickly it comes to rest once it is on the ground

export class Dropped {
  constructor(group, gun, push, height) {
    this.gun = gun;
    this.height = height;
    group.attach(gun); // keeps its place in the world
    gun.visible = true;
    gun.rotation.reorder('YXZ');
    this.speed = new THREE.Vector3(push.x * 0.5 + jitter(0.8), 0.7, push.z * 0.5 + jitter(0.8));
    this.spin = new THREE.Vector3(jitter(5), jitter(5), jitter(7));
    this.side = Math.random() < 0.5 ? -1 : 1;
  }

  step(dt) {
    const { gun, speed, spin } = this,
      { position, rotation } = gun;
    if (this.isStill) return;
    speed.y -= GRAVITY * dt;
    position.addScaledVector(speed, dt);
    const floor = this.height(position.x, position.z) + THICK;
    if (position.y > floor) {
      rotation.x += spin.x * dt;
      rotation.y += spin.y * dt;
      rotation.z += spin.z * dt;
      if (!this.hasLanded) return;
    } else {
      position.y = floor;
      speed.set(speed.x * 0.5, Math.abs(speed.y) * BOUNCE, speed.z * 0.5);
      this.hasLanded = true;
      spin.multiplyScalar(0.3);
    }
    const ease = 1 - Math.exp(-dt * LIES_DOWN),
      flat = (Math.PI / 2) * this.side;
    rotation.x += Math.atan2(Math.sin(flat - rotation.x), Math.cos(flat - rotation.x)) * ease;
    rotation.z += Math.atan2(Math.sin(-rotation.z), Math.cos(-rotation.z)) * ease;
    this.isStill = speed.lengthSq() < 0.0004 && Math.abs(rotation.z) < 0.01;
  }
}
