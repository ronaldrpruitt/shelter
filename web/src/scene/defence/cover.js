// The ground a gun or a mast covers, drawn on the ground itself.
import * as THREE from 'three';
import { COVER_FRAGMENT, COVER_VERTEX } from '../shaders/cover.glsl.js';
import { DIRS, directionAngle, sight } from './sight.js';

const RINGS = 26,
  COLOURS = { good: [0.25, 1.5, 0.42], bad: [2.4, 0.22, 0.1], mast: [0.3, 1, 2] };

/** A disc that lies on the ground. `reach` is how far can be seen in each direction. */
function discGeometry(height, x, z, range, reach) {
  const positions = [],
    shades = [],
    index = [];
  for (let i = 0; i < DIRS; i++)
    for (let ring = 0; ring <= RINGS; ring++) {
      const away = (range * ring) / RINGS,
        pointX = x + Math.cos(directionAngle(i)) * away,
        pointZ = z + Math.sin(directionAngle(i)) * away,
        hidden = away > reach[i] + 0.4 && reach[i] < range - 1;
      positions.push(pointX, height(pointX, pointZ) + 0.24, pointZ);
      shades.push(ring / RINGS, hidden ? 1 : 0);
      if (!ring) continue;
      const here = i * (RINGS + 1) + ring,
        next = ((i + 1) % DIRS) * (RINGS + 1) + ring;
      index.push(here - 1, here, next, here - 1, next, next - 1);
    }
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.setAttribute('at', new THREE.Float32BufferAttribute(shades, 2));
  geometry.setIndex(index);
  return geometry;
}

export class Cover {
  constructor(world) {
    this.world = world;
    this.group = new THREE.Group();
    world.scene.add(this.group);
    this.shown = new Map();
  }

  /** list: {key, x, z, range, eye, mast, tone, self}. Whatever is not in it is taken away. */
  show(list) {
    const wanted = new Set(list.map((area) => area.key));
    for (const [key, disc] of this.shown) if (!wanted.has(key)) this.remove(key, disc);
    for (const area of list) {
      if (this.shown.has(area.key)) continue;
      const disc = this.draw(area);
      this.shown.set(area.key, disc);
      this.group.add(disc);
    }
  }

  remove(key, disc) {
    this.group.remove(disc);
    disc.geometry.dispose();
    disc.material.dispose();
    this.shown.delete(key);
  }

  /** One solid circle. Where a ridge or a building is in the way it is only fainter. */
  draw({ x, z, range, eye, mast, tone, self }) {
    const reach = mast ? new Array(DIRS).fill(range) : sight(this.world, x, z, range, eye, self),
      colour = COLOURS[tone || (mast ? 'mast' : 'good')];
    const disc = new THREE.Mesh(
      discGeometry(this.world.ground.height, x, z, range, reach),
      new THREE.ShaderMaterial({
        transparent: true,
        depthWrite: false,
        depthTest: false,
        side: THREE.DoubleSide,
        uniforms: { c: { value: new THREE.Vector3(...colour) } },
        vertexShader: COVER_VERTEX,
        fragmentShader: COVER_FRAGMENT,
      }),
    );
    disc.renderOrder = 1;
    return disc;
  }
}
