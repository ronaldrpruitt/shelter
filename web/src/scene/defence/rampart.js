// The wall round the base as it stands: whole, half built or broken through, with its gate open or shut.
import * as THREE from 'three';
import { disposeInstances, instanced } from '../models/spawn.js';
import { halfWidth, RING, SECTION } from './wall.js';

const RUBBLE_STONES = 13,
  GATE_POSTS = 8,
  FIRST_BREACH = 9, // where a wall that is broken for no known reason has its hole
  GATE_LEAVES = [
    ['GateLeft', -1],
    ['GateRight', 1],
  ];
const vector = (x, y, z) => new THREE.Vector3(x, y, z);

/** The stones left lying where a section was broken down. */
function rubbleOf(section, height) {
  const { a, b, out } = section;
  return Array.from({ length: RUBBLE_STONES }, (_, i) => {
    const along = (i * 0.618) % 1,
      off = Math.sin(i * 9.1) * 1.3,
      x = a[0] + (b[0] - a[0]) * along + out[0] * off,
      z = a[1] + (b[1] - a[1]) * along + out[1] * off,
      radius = 0.16 + 0.22 * ((i * 0.37) % 1);
    return new THREE.Matrix4().compose(
      vector(x, height(x, z) + radius * 0.3, z),
      new THREE.Quaternion().setFromEuler(new THREE.Euler(i, i * 2, i * 3)),
      vector(radius, radius, radius),
    );
  });
}

/** Stretches a section between its two ends, following the slope of the ground. */
function sectionMatrix({ a, b, out }, height) {
  const startY = height(...a),
    endY = height(...b);
  return new THREE.Matrix4()
    .makeBasis(
      vector((b[0] - a[0]) / SECTION, (endY - startY) / SECTION, (b[1] - a[1]) / SECTION),
      vector(0, 1, 0),
      vector(out[0], 0, out[1]),
    )
    .setPosition((a[0] + b[0]) / 2, (startY + endY) / 2 - 0.03, (a[1] + b[1]) / 2);
}

/** Turns a leaf of the open gate about its own post. */
const openLeaf = (side) =>
  new THREE.Matrix4()
    .makeTranslation(side * 1.8, 0, 0)
    .multiply(new THREE.Matrix4().makeRotationY(side * 1.9))
    .multiply(new THREE.Matrix4().makeTranslation(-side * 1.8, 0, 0));

/** How many sections are up. */
function sectionsBuilt(wall) {
  if (!wall) return 0;
  return wall.progress == null ? RING.length : Math.max(1, Math.floor(wall.progress * RING.length));
}

export class Rampart {
  constructor(world) {
    this.world = world;
    this.group = new THREE.Group();
    world.base.add(this.group);
    /** Invisible boxes that a tap can hit. */
    this.proxies = [];
    /** What people have to walk round, for the navigation grid. */
    this.solid = [];
    /** Numbers of the sections that have been broken down. */
    this.holes = new Set();
    /** The gate, closed for a raid. */
    this.shut = undefined;
  }

  /** wall is {id, tier, ok, progress} or null. True when anything changed. */
  sync(wall) {
    const built = sectionsBuilt(wall),
      key = wall ? [halfWidth, wall.id, wall.tier, wall.ok, built, this.shut, [...this.holes]].join() : '';
    if (key === this.key) return false;
    this.key = key;
    this.wall = wall;
    this.clear();
    if (!wall) {
      this.holes.clear();
      return true;
    }
    if (wall.ok && !this.shut) this.holes.clear();
    else if (!wall.ok && !this.holes.size) this.holes.add(FIRST_BREACH);
    this.build(wall, built);
    return true;
  }

  clear() {
    disposeInstances(this.group);
    this.group.clear();
    this.proxies = [];
    this.solid = [];
  }

  build(wall, built) {
    const height = this.world.ground.height,
      plain = [],
      rubble = [];
    let gate = null;
    for (const section of RING.slice(0, built)) {
      if (this.holes.has(section.k)) {
        rubble.push(...rubbleOf(section, height));
        continue;
      }
      const matrix = sectionMatrix(section, height),
        isGate = section.k === 0;
      if (isGate) {
        gate = matrix;
        this.blockGate(section, matrix);
      } else {
        plain.push(matrix);
        this.solid.push({ model: `Wall${wall.tier}`, matrix });
      }
      this.addProxy(wall.id, matrix);
    }
    if (plain.length) this.group.add(instanced(`Wall${wall.tier}`, plain));
    if (gate) this.addGate(gate);
    if (rubble.length) this.group.add(instanced('Rock2', rubble));
  }

  blockGate({ a, b }, matrix) {
    this.solid.push({ model: this.shut ? 'WallGate' : 'GateFrame', matrix });
    if (!this.shut) return;
    for (let i = 0; i <= GATE_POSTS; i++)
      this.solid.push({
        x: a[0] + ((b[0] - a[0]) * i) / GATE_POSTS,
        z: a[1] + ((b[1] - a[1]) * i) / GATE_POSTS,
        r: 0.5,
      });
  }

  /** Both leaves swing inwards on their posts, and close for a raid. */
  addGate(matrix) {
    this.group.add(instanced('GateFrame', [matrix]));
    for (const [model, side] of GATE_LEAVES) {
      const swing = this.shut ? new THREE.Matrix4() : openLeaf(side);
      this.group.add(instanced(model, [matrix.clone().multiply(swing)]));
    }
  }

  addProxy(id, matrix) {
    const proxy = new THREE.Mesh(
      (Rampart.box ??= new THREE.BoxGeometry(SECTION, 2.4, 1.6).translate(0, 1, 0)),
      (Rampart.material ??= new THREE.MeshBasicMaterial()),
    );
    proxy.matrixAutoUpdate = false;
    proxy.matrix.copy(matrix);
    proxy.matrixWorld.copy(matrix);
    proxy.userData.id = id;
    this.proxies.push(proxy);
  }

  /** What stands in a raider's way, for the rules. */
  pieces() {
    if (!this.wall?.ok || this.wall.progress != null) return [];
    return RING.map((section) => ({ id: `${this.wall.id}#${section.k}`, ...section }));
  }

  /** The section with this name, as given out by `pieces`. */
  at(id) {
    return RING[+id.split('#')[1]];
  }
}
