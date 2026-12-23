// The dashed line across the hills to the chosen place, and the ring that pulses round it.
import * as THREE from 'three';
import { ROUTE_FRAGMENT, ROUTE_VERTEX } from '../shaders/route.glsl.js';

const HALF_WIDTH = 1.9,
  SPACING = 2.5, // metres between points along the line
  FROM_BASE = 14, // metres left clear at each end
  FROM_PLACE = 9;

/** A ribbon that bends a little to one side and lies on the ground. */
function ribbonGeometry(geometry, spot, height) {
  const length = Math.hypot(spot.x, spot.z),
    count = Math.ceil(length / SPACING),
    sideX = -spot.z / length,
    sideZ = spot.x / length,
    bend = length * 0.1 * Math.sign(spot.x || 1),
    positions = [],
    along = [],
    index = [];
  for (let i = 0; i <= count; i++) {
    const t = (i / count) * (1 - FROM_PLACE / length) + (FROM_BASE / length) * (1 - i / count),
      off = Math.sin(t * Math.PI) * bend + Math.sin(t * 17) * 1.6 * Math.sin(t * Math.PI),
      x = spot.x * t + sideX * off,
      z = spot.z * t + sideZ * off;
    for (const side of [-1, 1]) {
      const edgeX = x + sideX * side * HALF_WIDTH,
        edgeZ = z + sideZ * side * HALF_WIDTH;
      positions.push(edgeX, height(edgeX, edgeZ) + 0.9, edgeZ);
      along.push(t * length, side);
    }
    if (!i) continue;
    const here = i * 2;
    index.push(here - 2, here - 1, here, here - 1, here + 1, here);
  }
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.setAttribute('at', new THREE.Float32BufferAttribute(along, 2));
  geometry.setIndex(index);
}

export class Route {
  constructor(group) {
    this.length = 0;
    this.clock = { value: 0 };
    this.drawn = { value: 0 }; // metres of the line that have appeared
    this.line = new THREE.Mesh(
      new THREE.BufferGeometry(),
      new THREE.ShaderMaterial({
        transparent: true,
        depthWrite: false,
        depthTest: false,
        side: THREE.DoubleSide,
        uniforms: { t: this.clock, k: this.drawn },
        vertexShader: ROUTE_VERTEX,
        fragmentShader: ROUTE_FRAGMENT,
      }),
    );
    this.line.frustumCulled = false;
    this.line.renderOrder = 4;
    this.ring = new THREE.Mesh(
      new THREE.RingGeometry(0.8, 1, 48).rotateX(-Math.PI / 2),
      new THREE.MeshBasicMaterial({
        color: new THREE.Color(2.6, 0.62, 0.06),
        transparent: true,
        depthTest: false,
        depthWrite: false,
      }),
    );
    this.ring.renderOrder = 4;
    group.add(this.line, this.ring);
  }

  /** Draws the way to a spot, or nothing. `height` is the ground as the map shows it. */
  show(spot, height) {
    this.line.visible = this.ring.visible = !!spot;
    if (!spot) return;
    ribbonGeometry(this.line.geometry, spot, height);
    this.length = Math.hypot(spot.x, spot.z);
    this.drawn.value = 0;
    this.ring.position.set(spot.x, spot.y + 1.5, spot.z);
  }

  step(dt) {
    this.clock.value = (this.clock.value + dt) % 1000;
    this.drawn.value = Math.min(this.length, this.drawn.value + dt * this.length * 1.8);
    const pulse = (this.clock.value * 0.7) % 1;
    this.ring.scale.setScalar(10 + pulse * 8);
    this.ring.material.opacity = 1 - pulse;
  }
}
