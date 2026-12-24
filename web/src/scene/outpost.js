// Going to look at a place of yours that is not the main base: the same hills, seen from the ground out there.
import * as THREE from 'three';
import { Astronaut } from './crew.js';
import { EIGHT_ANGLES, lowestAround } from './ground/footing.js';
import { REACH } from './map/places.js';
import { angleBetween, FULL_TURN } from './maths.js';
import { models } from './models/registry.js';
import { disposeInstances, instanced, spawn, standing } from './models/spawn.js';
import { rng } from './noise.js';
import { reachOf } from './outpost/plans.js';

const SLIM = new Set(['Mast', 'Flag']),
  MOST_PEOPLE = 6,
  LEAST_ROAM = 24,
  ROCKS = 260,
  WALKING_SPEED = 1.1;

export class Visit {
  /** at: its place on the map. pieces: what stands there, as in PLANS. people: how many are working there. */
  constructor(world, at, pieces, people) {
    this.world = world;
    this.x = at.x * REACH;
    this.z = -at.y * REACH;
    this.name = at.name;
    /** How far the view may wander from the middle of it. */
    this.roam = Math.max(LEAST_ROAM, reachOf(pieces) * 0.8);
    this.group = new THREE.Group();
    /** Ground that is taken: [x, z, radius] from the middle of the place. */
    this.taken = [];
    world.ground.level([{ x: this.x, z: this.z, radius: reachOf(pieces) }]);
    for (const piece of pieces) this.addPiece(...piece);
    this.addRocks();
    this.people = Array.from({ length: Math.min(MOST_PEOPLE, people) }, (_, i) => this.addPerson(i));
    world.scene.add(this.group);
    world.visit = this;
    world.base.visible = world.crew.group.visible = false;
    world.shadowsDirty = true;
    this.takeView();
  }

  addPiece(model, dx, dz, turn, size = 1) {
    const x = this.x + dx,
      z = this.z + dz,
      { scale } = models[model],
      piece = spawn(model),
      lowest = lowestAround(this.world.ground.height, x, z, scale * size * 0.55, EIGHT_ANGLES);
    piece.scale.setScalar(size);
    piece.position.set(x, lowest, z);
    piece.rotation.y = turn;
    this.group.add(piece);
    this.taken.push([dx, dz, SLIM.has(model) ? 0.6 : scale * size * 0.72]);
  }

  addRocks() {
    const random = rng(Math.round(this.x * 31 + this.z * 17) >>> 0),
      { height } = this.world.ground,
      big = [],
      small = [];
    for (let i = 0; i < ROCKS; i++) {
      const angle = random() * FULL_TURN,
        distance = 5 + random() * 85,
        dx = Math.cos(angle) * distance,
        dz = Math.sin(angle) * distance,
        isSmall = i % 6 > 0,
        size = isSmall ? 0.15 + random() * 0.4 : 0.6 + random() * random() * 2.6;
      if (this.taken.some(([x, z, radius]) => Math.hypot(x - dx, z - dz) < radius + size + 0.8)) continue;
      const x = this.x + dx,
        z = this.z + dz;
      (isSmall ? small : big).push(standing(x, height(x, z) - size * 0.2, z, random() * FULL_TURN, size));
    }
    if (big.length) this.group.add(instanced('Rock1', big));
    if (small.length) this.group.add(instanced('Pebble', small));
  }

  addPerson(i) {
    const figure = new Astronaut();
    this.group.add(figure);
    return {
      figure,
      x: this.x + 3 + i * 1.3,
      z: this.z + 7 + (i % 2),
      heading: 0,
      wait: i,
      to: this.freeSpot(),
    };
  }

  /** Comes in from further out, and settles where all of the place can be seen. */
  takeView() {
    const { x, z, world } = this,
      upright = world.camera.aspect < 1,
      d = upright ? 56 : 42,
      lower = upright ? d * 0.3 : 3;
    world.controls.target.set(x, world.ground.height(x, z), z);
    world.camera.position.setFromSphericalCoords(d * 1.5, 1.2, -0.9).add(world.controls.target);
    world.goal = {
      t: new THREE.Vector3(x - lower * 0.3, 0, z + lower),
      d,
      polar: 1.08,
      az: -0.35,
      rate: 1.6,
    };
  }

  /** Somewhere to walk to next. */
  freeSpot() {
    for (let i = 0; i < 20; i++) {
      const angle = Math.random() * FULL_TURN,
        distance = 4 + Math.random() * 8,
        dx = Math.cos(angle) * distance,
        dz = Math.sin(angle) * distance;
      if (this.taken.every(([x, z, radius]) => Math.hypot(x - dx, z - dz) > radius + 0.6))
        return [this.x + dx, this.z + dz];
    }
    return [this.x + 3, this.z + 8];
  }

  step(dt) {
    const { height } = this.world.ground;
    for (const person of this.people) {
      const walking = this.advance(person, dt),
        { figure } = person;
      figure.position.set(person.x, height(person.x, person.z), person.z);
      figure.rotation.y = person.heading;
      figure.act(walking ? 'walk' : 'check', dt, walking ? WALKING_SPEED : 0);
    }
    if (this.people.length) this.world.shadowsDirty = true;
  }

  /** True while on the way somewhere. */
  advance(person, dt) {
    const dx = person.to[0] - person.x,
      dz = person.to[1] - person.z,
      distance = Math.hypot(dx, dz);
    if (person.wait > 0) {
      person.wait -= dt;
      return false;
    }
    if (distance < 0.2) {
      person.wait = 3 + Math.random() * 7;
      person.to = this.freeSpot();
      return false;
    }
    this.walk(person, dx / distance, dz / distance, dt);
    return true;
  }

  /** Straight there, but pushed out and round whatever is in the way. */
  walk(person, towardX, towardZ, dt) {
    for (const [x, z, radius] of this.taken) {
      const outX = person.x - this.x - x,
        outZ = person.z - this.z - z,
        away = Math.hypot(outX, outZ) || 1;
      if (away >= radius + 0.5) continue;
      towardX += (outX / away) * 1.4 - outZ / away;
      towardZ += (outZ / away) * 1.4 + outX / away;
    }
    const length = Math.hypot(towardX, towardZ) || 1;
    person.x += (towardX / length) * WALKING_SPEED * dt;
    person.z += (towardZ / length) * WALKING_SPEED * dt;
    person.heading += angleBetween(person.heading, Math.atan2(-towardZ, towardX)) * Math.min(1, dt * 6);
  }

  /** Back to the base. Safe to call twice. */
  end() {
    const { world } = this;
    if (world.visit !== this) return;
    disposeInstances(this.group);
    world.scene.remove(this.group);
    world.visit = null;
    world.base.visible = world.crew.group.visible = true;
    world.shadowsDirty = true;
    world.home(true);
  }
}
