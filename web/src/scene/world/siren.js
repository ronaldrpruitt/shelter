// The red light on top of the main dome. It turns, and sweeps the base, for as long as an attack lasts.
import * as THREE from 'three';
import { shared } from '../shared.js';

const TURN = 3.4, // radians a second
  RED = 0xff1408,
  BEAM = { length: 15, width: 2.6 },
  SIDES = [0, Math.PI];

/** A cone of light lying on its side, that fades towards its far end. */
function beamGeometry() {
  const geometry = new THREE.ConeGeometry(BEAM.width, BEAM.length, 28, 1, true)
      .rotateZ(Math.PI / 2)
      .translate(BEAM.length / 2, 0, 0),
    { position } = geometry.attributes,
    colours = new Float32Array(position.count * 3);
  for (let i = 0; i < position.count; i++) colours[i * 3] = 1 - position.getX(i) / BEAM.length;
  geometry.setAttribute('color', new THREE.BufferAttribute(colours, 3));
  return geometry;
}

function makeLamp() {
  const lamp = new THREE.Group(),
    housing = new THREE.Mesh(
      new THREE.CylinderGeometry(0.34, 0.42, 0.18, 20),
      new THREE.MeshStandardMaterial({ color: 0x2a2624, roughness: 0.6 }),
    ),
    bulb = new THREE.Mesh(
      new THREE.CapsuleGeometry(0.26, 0.16, 6, 20),
      new THREE.MeshBasicMaterial({ color: new THREE.Color(RED).multiplyScalar(4) }),
    ),
    glow = new THREE.MeshBasicMaterial({
      vertexColors: true,
      transparent: true,
      opacity: 0.34,
      depthWrite: false,
      side: THREE.DoubleSide,
      blending: THREE.AdditiveBlending,
    }),
    geometry = beamGeometry();
  bulb.position.y = 0.3;
  lamp.add(housing, bulb);
  for (const angle of SIDES) {
    const beam = new THREE.Mesh(geometry, glow);
    beam.rotation.y = angle;
    beam.position.y = 0.32;
    beam.renderOrder = 4;
    lamp.add(beam);
  }
  return lamp;
}

/** The best dome there is, and of those the one nearest the middle. */
function mainDome(items) {
  const domes = [...items.values()].filter((item) => item.kind === 'Habitat' && !item.build);
  return domes.sort((a, b) => b.tier - a.tier || Math.hypot(a.x, a.z) - Math.hypot(b.x, b.z))[0];
}

export class Siren {
  constructor(world) {
    this.world = world;
    this.lamp = null; // only made at the first attack
    this.isOn = false;
  }

  start() {
    const dome = mainDome(this.world.items);
    if (!dome) return;
    this.lamp ??= makeLamp();
    const top = new THREE.Box3().setFromObject(dome.group).max.y;
    this.lamp.position.set(dome.x, top, dome.z);
    this.world.base.add(this.lamp);
    this.isOn = true;
    shared.uSiren.value.set(dome.x, dome.z, 0, 1);
  }

  stop() {
    this.isOn = false;
    shared.uSiren.value.w = 0;
    if (this.lamp) this.world.base.remove(this.lamp);
  }

  step(dt) {
    if (!this.isOn) return;
    const turned = (shared.uSiren.value.z + dt * TURN) % (Math.PI * 2);
    shared.uSiren.value.z = turned;
    this.lamp.rotation.y = -turned;
  }
}
