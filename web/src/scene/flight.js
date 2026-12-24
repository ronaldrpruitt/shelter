// A drone with the player at the stick. The rules (battery, what it sees, being shot at) are in the
// simulation; this file only knows about hills, the camera and the controls.
import * as THREE from 'three';
import { makeArmament } from './flight/armament.js';
import { foundBeacon, targetBeacon } from './flight/beacons.js';
import { ChaseCamera } from './flight/chaseCamera.js';
import { FlightKeys } from './flight/controls.js';
import { AHEAD, Missiles } from './flight/missiles.js';
import { buildWilderness } from './flight/wilderness.js';
import { REACH } from './map/places.js';
import { angleBetween, clamp, FULL_TURN, jitter } from './maths.js';
import { disposeInstances, spawn } from './models/spawn.js';

const CRUISE = 14, // metres a second
  FAST = 26,
  HEIGHT = 8, // metres above the hills
  RIM = REACH * 1.12, // as far out as it can go
  HOME_RADIUS = 12,
  REPORT_EVERY = 0.1, // seconds between asking the rules what happened
  FALL_SECONDS = 2.6,
  SHOT_SECONDS = 0.55;
const TRACER = { life: SHOT_SECONDS * 1.1, from: 0.5, to: 0.3, a: 1, c: [7, 3, 1] },
  CRASH_DUST = { life: 2.4, from: 0.8, to: 5, a: 0.4 };
const BEACON = 0.3; // how bright it is from afar

export class Flight {
  /** below: everything on the ground out there. fly(dt, x, y, push) asks the rules what happened. */
  constructor(world, below, fly, on) {
    this.world = world;
    this.fly = fly;
    this.on = on;
    this.placeOnPad();
    this.v = 0; // metres a second
    this.roll = 0;
    this.steer = { turn: 0, go: 0 };
    /** Seconds since the rules were last asked. */
    this.since = 0;
    /** Looking through the drone's own lens. */
    this.first = false;
    /** Flying itself home. */
    this.home = false;
    this.state = { battery: 1, hull: 1, left: 85, home: true, missiles: 0 };
    /** The thumb stick, -1 to 1 each way. */
    this.stick = { x: 0, y: 0 };
    this.group = new THREE.Group();
    const wilderness = buildWilderness(world, this.group, below, (x, z) => this.light(x, z));
    this.fights = wilderness.fights;
    this.settlements = wilderness.settlements;
    /** What has a name out there: [{ id, name, mood, at }]. */
    this.named = below
      .filter(({ id, name }) => name && wilderness.marks.has(id))
      .map((place) => ({ place, id: place.id, at: wilderness.marks.get(place.id) }));
    this.marks = wilderness.marks;
    this.guns = wilderness.guns;
    this.missiles = new Missiles(this, (...hit) => this.landed(...hit));
    this.drone = spawn('Drone');
    this.armament = makeArmament();
    this.armament.group.visible = false;
    this.drone.add(this.armament.group);
    this.group.add(this.drone);
    world.scene.add(this.group);
    this.keys = new FlightKeys({
      home: () => on.home(),
      tag: () => on.tag(),
      view: () => on.view(),
      fire: () => this.missiles.fire(),
      gun: (isHeld) => (this.missiles.isShooting = isHeld),
    });
    this.takeView();
  }

  /** Starts from a pad that works, facing away from the middle of the base. */
  placeOnPad() {
    const pad = [...this.world.items.values()].find((i) => i.kind === 'DronePad' && !i.build && i.ok);
    this.x = pad ? pad.x : 0;
    this.z = pad ? pad.z : 0;
    this.h = pad ? Math.atan2(pad.z, pad.x) : -Math.PI / 2;
    this.y = this.world.ground.height(this.x, this.z) + 0.6;
  }

  takeView() {
    this.chase = new ChaseCamera(this.world, this);
    this.world.controls.enabled = false;
    this.world.goal = null;
    this.world.flight = this;
    this.world.shiftLens(true);
  }

  // ----------------------------------------------------- finding the way ---
  /** Marks a found place with a thin column of light. */
  light(x, z) {
    this.group.add(foundBeacon(x, this.world.ground.height(x, z), z));
  }
  /** Metres from the base. */
  get range() {
    return Math.hypot(this.x, this.z);
  }
  /** Barely enough charge left to get back. */
  get short() {
    return this.range > 20 && this.state.left * CRUISE < this.range * 1.35;
  }
  /** Which way home is, as an angle on the screen: 0 is straight ahead, clockwise. */
  get bearing() {
    return angleBetween(this.h, Math.atan2(-this.z, -this.x));
  }
  /** The same, for the place it was sent to. */
  toward(place) {
    return angleBetween(this.h, Math.atan2(place.z - this.z, place.x - this.x));
  }
  /** Metres left to the place it was sent to. */
  get toAim() {
    return Math.hypot(this.aim.x - this.x, this.aim.z - this.z);
  }
  /** Somewhere to go: lit up, pointed at, and flown to unless somebody takes the stick. */
  aimAt(id, name) {
    const mark = this.marks.get(id);
    if (!mark) return false;
    const fight = this.fights.find((candidate) => candidate.id === id),
      [x, z] = fight ? fight.attackersAt : mark;
    // it stops where a missile would land among them
    this.aim = { id, name, x, z, hover: fight ? AHEAD : 0 };
    this.beacon = targetBeacon(x, this.world.ground.height(x, z), z);
    this.group.add(this.beacon);
    return true;
  }
  /** 0 flat to 1 broken, from how the ground around here rises and falls. */
  rough() {
    const { height } = this.world.ground,
      here = height(this.x, this.z);
    let sum = 0;
    for (let i = 0; i < 12; i++)
      sum += Math.abs(height(this.x + Math.cos(i * 0.524) * 9, this.z + Math.sin(i * 0.524) * 9) - here);
    return Math.min(1, sum / 12 / 3);
  }

  // -------------------------------------------------------- every frame ---
  step(dt) {
    if (this.over) return;
    this.decide();
    this.move(dt);
    if (this.beacon && this.aim) this.beacon.material.opacity = BEACON * clamp(this.toAim / 45 - 0.5, 0, 1);
    if (this.falling) this.fall(dt);
    else this.climb(dt);
    for (const place of [...this.fights, ...this.settlements]) place.step(dt, this.world.puffs);
    this.missiles.step(dt);
    this.poseDrone();
    this.chase.step(this, this.world.ground.height, dt);
    this.world.camera.updateMatrixWorld();
    this.on.frame(this);
    this.world.controls.target.set(this.x, 0, this.z);
    this.world.shadowsDirty = true;
    if (this.falling) this.waitForCrash(dt);
    else this.report(dt);
  }

  /** Nobody has touched the stick, and there is somewhere to be. */
  get onCourse() {
    return this.aim && !this.touched;
  }

  /** Who is flying: the player, the drone itself, or gravity. */
  decide() {
    const { steer, stick, keys } = this;
    steer.turn = clamp(stick.x + keys.has('right') - keys.has('left'), -1, 1);
    steer.go = clamp(-stick.y + keys.has('up') - keys.has('down'), -0.4, 1);
    if (steer.turn || steer.go) this.touched = true;
    if (this.falling) {
      steer.turn = 0.8;
      steer.go = (this.v / CRUISE) * 0.97;
    } else if (this.home) this.headFor(this.bearing, this.range, 24, 9);
    else if (this.onCourse && !this.short)
      this.headFor(this.toward(this.aim), this.toAim - this.aim.hover, 14, 0);
    else if (!this.warned && this.short) {
      // it knows how far home is, and goes while it still can
      this.warned = this.home = true;
      this.on.low?.();
    }
  }

  /** Turns first, then flies, easing off within `slowing` metres and stopping within `stopping`. */
  headFor(bearing, distance, slowing, stopping) {
    this.steer.turn = clamp(bearing * 2, -1, 1);
    if (distance < stopping) this.steer.go = 0;
    else this.steer.go = Math.abs(bearing) > 1.2 ? 0.25 : Math.min(1, distance / slowing);
  }

  /** Flying itself over a long way, with charge to spare. */
  get hurrying() {
    const farToGo = (this.home && this.range > 30) || (this.onCourse && this.toAim > 40);
    return farToGo && !this.short;
  }

  move(dt) {
    const { turn, go } = this.steer,
      topSpeed = this.keys.has('fast') || this.boost || this.hurrying ? FAST : CRUISE;
    this.v += (go * topSpeed - this.v) * Math.min(1, dt * 1.8);
    this.h += turn * dt * 1.5;
    this.roll += (turn * Math.min(1, 0.3 + this.v / FAST) - this.roll) * Math.min(1, dt * 5);
    this.x += Math.cos(this.h) * this.v * dt;
    this.z += Math.sin(this.h) * this.v * dt;
    const { range } = this;
    if (range > RIM) {
      this.x *= RIM / range;
      this.z *= RIM / range;
    }
  }

  /** Holds its height over the hills, looking ahead for the next one. */
  climb(dt) {
    const { x, z } = this,
      { height } = this.world.ground,
      cos = Math.cos(this.h),
      sin = Math.sin(this.h),
      here = height(x, z),
      highest = Math.max(here, height(x + cos * 9, z + sin * 9), height(x + cos * 20, z + sin * 20)),
      landing = this.home && this.range < HOME_RADIUS,
      wanted = highest + HEIGHT * (landing ? 0.35 : 1);
    this.y = Math.max(here + 1.6, this.y + (wanted - this.y) * (1 - Math.exp(-dt * 1.9)));
  }

  fall(dt) {
    const here = this.world.ground.height(this.x, this.z);
    this.drop = (this.drop || 0) + dt * 9;
    this.y -= dt * this.drop;
    if (this.y >= here + 0.3) return;
    this.y = here + 0.3;
    this.v = 0;
    if (this.hit) return;
    this.hit = true;
    for (let i = 0; i < 18; i++) {
      const angle = (i / 18) * FULL_TURN;
      this.world.puffs.add(
        this.x,
        here + 0.4,
        this.z,
        Math.cos(angle) * 4,
        2,
        Math.sin(angle) * 4,
        CRASH_DUST,
      );
    }
  }

  poseDrone() {
    const { drone } = this,
      lean = (this.v / FAST) * 0.35;
    drone.position.set(this.x, this.y, this.z);
    drone.rotation.set(0, 0, 0);
    drone.rotateY(-this.h);
    drone.rotateZ(-lean);
    drone.rotateX(this.roll * 0.4 + (this.falling ? this.drop * 0.4 : 0));
    drone.visible = !this.first;
  }

  waitForCrash(dt) {
    this.falling += dt;
    if (this.falling <= FALL_SECONDS) return;
    this.over = true;
    this.on.lost(this.state.why);
  }

  /** Tells the rules where it is, and deals with whatever happened. */
  report(dt) {
    this.since += dt;
    if (this.since < REPORT_EVERY) return;
    const before = this.state,
      now = this.fly(this.since, this.x / REACH, -this.z / REACH, Math.abs(this.v) / CRUISE);
    this.state = now;
    this.armament.group.visible = now.armed;
    this.armament.show(now.missiles);
    this.since = 0;
    if (now.hull < before.hull && this.guns.length) this.drawShots();
    for (const place of now.seen) this.notice(place);
    if (now.down) this.falling = 0.01;
    else if (this.home && now.home && this.range < HOME_RADIUS) this.on.landed();
    this.on.tick(this);
  }

  /** A shot hit something, or a missile came down. */
  landed(target, hits, isMissile) {
    const isWon = this.on.struck(target?.id || '', hits, isMissile);
    if (isWon) target.rout?.();
    // they know who did it
    if (target?.place && (hits.defenders || hits.building)) target.place.mood = 'foe';
  }

  /** Metres to a named place. */
  awayFrom([x, z]) {
    return Math.hypot(x - this.x, z - this.z);
  }

  /** Two shots from the nearest unfriendly base, more or less at the drone. */
  drawShots() {
    const away = (gun) => Math.hypot(gun[0] - this.x, gun[2] - this.z),
      [x, y, z] = [...this.guns].sort((a, b) => away(a) - away(b))[0];
    for (let i = 0; i < 2; i++)
      this.world.puffs.add(
        x,
        y,
        z,
        (this.x + jitter(5) - x) / SHOT_SECONDS,
        (this.y + jitter(5) - y) / SHOT_SECONDS,
        (this.z + jitter(5) - z) / SHOT_SECONDS,
        TRACER,
      );
  }

  notice(place) {
    const mark = this.marks.get(place.id);
    if (mark) this.light(...mark);
    this.on.seen(place);
    if (this.aim?.id !== place.id || this.aim.hover) return;
    this.aim = null;
    if (!this.touched) this.home = true;
  }

  /** Gives the camera back. Safe to call twice. */
  end() {
    if (this.world.flight !== this) return;
    this.keys.release();
    this.over = true;
    disposeInstances(this.group);
    this.world.scene.remove(this.group);
    this.world.flight = null;
    this.chase.release();
    this.world.controls.enabled = true;
    this.world.shiftLens(true);
    this.world.home(true);
  }
}
