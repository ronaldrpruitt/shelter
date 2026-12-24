// The people. Each figure outside is a real crew member on a real errand: they come out of a door,
// walk round the buildings to a job, do it, and go back in.
import * as THREE from 'three';
import { Astronaut } from './crew/astronaut.js';
import { Humanoid } from './crew/humanoid.js';
import { Chats } from './crew/chats.js';
import { Chargers } from './crew/chargers.js';
import { makeDoor, swingDoors } from './crew/doors.js';
import { OUTDOORS } from './crew/duties.js';
import { Marks } from './crew/marks.js';
import { makePerson } from './crew/person.js';
import { GUARD_ORDER, Planner } from './crew/planner.js';
import { Routine } from './crew/routine.js';
import { Walker } from './crew/walker.js';
import { Watch } from './crew/watch.js';
import { randomBetween } from './maths.js';
import { modelNameOf } from './models/registry.js';
import { BODY, Nav } from './nav.js';

export { Astronaut } from './crew/astronaut.js';
export { DOING } from './crew/duties.js';
export { Nav } from './nav.js';

const LONGEST_STEP = 0.1, // seconds
  ROVER = [-3.2, 23.2],
  OUT_AT_FIRST = 4,
  TAP_RADIUS = 30; // pixels
/** Out of doors at once: more people in a town than in a camp, never so many that a phone chokes. */
const mostOutside = (people) => Math.min(13, 6 + Math.floor(people / 6));

export class Crew {
  constructor(world) {
    this.world = world;
    this.nav = new Nav();
    this.people = new Map();
    /** By building id. See makeDoor. */
    this.doors = new Map();
    /** Ids of whoever is away from the base. */
    this.busy = new Set();
    this.group = new THREE.Group();
    world.scene.add(this.group);
    this.chargers = new Chargers(this);
    this.planner = new Planner(this);
    this.walker = new Walker(this);
    this.routine = new Routine(this);
    this.watch = new Watch(this);
    this.chats = new Chats(this);
    this.markers = new Marks(this.group);
    this.projected = new THREE.Vector3();
  }

  // ------------------------------------------------------ keeping in step ---
  /** Redraws the walkable ground after anything is built. */
  survey(list, obstacles) {
    const { nav } = this;
    this.list = list;
    nav.clear();
    for (const item of list) {
      item.group.updateMatrixWorld();
      item.model = modelNameOf(item);
      nav.stamp(item.model, item.group.matrixWorld);
    }
    for (const obstacle of obstacles) {
      if (obstacle.r) nav.disc(obstacle.x, obstacle.z, obstacle.r + BODY);
      else nav.stamp(obstacle.model, obstacle.matrix);
    }
    this.hangDoors();
    this.chargers.place(this.world.streets.shelter, list);
    for (const person of this.people.values()) if (person.out) this.replan(person);
  }

  hangDoors() {
    for (const door of this.doors.values()) this.group.remove(door.leaf);
    this.doors.clear();
    for (const item of this.list) {
      const door = makeDoor(item, this.nav);
      if (!door) continue;
      this.group.add(door.leaf);
      this.doors.set(item.id, door);
    }
  }

  /** Something may have been built on somebody's way, or on top of them. */
  replan(person) {
    person.path = null;
    if (!this.nav.free(person.x, person.z)) {
      const open = this.nav.open(person.x, person.z, 5);
      if (open) [person.x, person.z] = open;
      else this.vanish(person);
    }
    person.todo = person.todo.filter((step) => step.enter == null || this.doors.has(step.enter));
  }

  /** Makes the people match the simulation. `busy` holds the ids of whoever is away from the base. */
  sync(state, busy = new Set()) {
    this.state = state;
    this.busy = busy;
    const living = new Set(state.crew.map((member) => member.id));
    for (const [id, person] of this.people) {
      if (living.has(id)) continue;
      this.vanish(person);
      this.people.delete(id);
    }
    for (const member of state.crew) this.syncMember(member);
  }

  syncMember(member) {
    if (!this.people.has(member.id)) this.people.set(member.id, makePerson(member.id));
    const person = this.people.get(member.id);
    person.c = member;
    if (member.humanoid) person.figure?.dress(member);
    person.figure?.carry(member.gun);
    if (person.out && this.busy.has(member.id)) this.vanish(person);
    if (member.order === GUARD_ORDER) return;
    if (person.hold && person.out && person.todo[0]?.do === 'watch') person.todo = [];
    person.hold = null;
  }

  /** People already at work when the picture opens, so the base is never empty. */
  populate() {
    const everybody = [...this.people.values()];
    for (const person of everybody) {
      this.vanish(person);
      person.wait = randomBetween(0, 25);
    }
    everybody.sort((a, b) => this.eagerness(b) - this.eagerness(a));
    let out = 0;
    for (const person of everybody) {
      if (out >= OUT_AT_FIRST) break;
      if (this.startAtWork(person)) out++;
    }
  }

  startAtWork(person) {
    const plan = this.plan(person),
      first = plan?.findIndex((step) => step.go) ?? -1;
    if (first < 0) return false;
    this.appear(person, ...plan[first].go);
    person.todo = plan.slice(first + 1);
    return true;
  }

  eagerness(person) {
    if (/Maintenance/.test(person.c.doing)) return 3;
    if (OUTDOORS.has(this.planner.postOf(person)?.kind)) return 2;
    if (person.c.infirm) return person.c.humanoid ? 4 : -1;
    return 1;
  }

  // -------------------------------------------------------- coming and going ---
  home(person) {
    return this.planner.homeOf(person);
  }
  plan(person) {
    return this.planner.plan(person);
  }

  appear(person, x, z) {
    person.figure ??= person.c.humanoid ? new Humanoid(person.c) : new Astronaut();
    person.figure.carry(person.c.gun);
    person.figure.rotation.z = 0;
    person.figure.visible = true;
    if (!person.out) this.group.add(person.figure);
    Object.assign(person, { out: true, x, z, y: null, speed: 0, path: null });
  }

  vanish(person) {
    if (person.out) this.group.remove(person.figure);
    Object.assign(person, { out: false, todo: [], path: null, target: null, action: '' });
    person.wait = randomBetween(8, 38);
  }

  /** A team climbing out of the rover and walking home. */
  returned(ids) {
    let out = 0;
    for (const id of ids || []) {
      const person = this.people.get(id),
        at = this.nav.open(-1.2 + out * 0.9, 21.6 - out * 0.5, 4),
        home = person?.c && this.home(person);
      if (!at || !home || person.out) continue;
      this.appear(person, ...at);
      person.heading = 1.2;
      person.todo = [
        { do: 'check', face: ROVER, t: 1.5 + out },
        { enter: home, carry: 1 },
      ];
      out++;
    }
  }

  // --------------------------------------------------------------- orders ---
  /** Walks somebody to a place on the ground, coming out of a door first if they are inside. */
  send(id, x, z) {
    const person = this.people.get(id),
      at = this.nav.open(x, z, 6);
    if (!person || !at) return false;
    person.hold = at;
    person.c.order = GUARD_ORDER;
    this.now(person, null);
    return true;
  }

  /** Walks somebody into a building, or up to it when it has no door. */
  sendTo(id, itemId) {
    const person = this.people.get(id),
      item = this.list?.find((i) => i.id === itemId);
    if (!person || !item) return;
    person.hold = null;
    if (this.doors.has(itemId) && !item.build) return this.now(person, [{ enter: itemId }]);
    const job = this.planner.jobAt(item);
    this.now(person, job && this.planner.work(job, 18));
  }

  /** Drops whatever somebody is doing for an errand, or for whatever they would do next. */
  now(person, errand) {
    if (person.fight) return;
    this.chats.leave(person);
    Object.assign(person, { errand, wait: 0, path: null, target: null, hello: 0 });
    const current = person.todo[0];
    if (!person.out || current?.near) person.urgent = true;
    else if (current?.leave) person.todo = [current, ...(this.plan(person) || [])];
    else person.todo = this.plan(person) || [];
  }

  /** Someone looks up when you tap them. */
  greet(id) {
    const person = this.people.get(id);
    if (!person?.out) return;
    const { x, z } = this.world.camera.position;
    person.hello = 2.6;
    person.face = [x, z];
  }

  // ---------------------------------------------------------- every frame ---
  step(frameTime) {
    const dt = Math.min(frameTime, LONGEST_STEP);
    this.watch.step(this.world.guests || 0, dt);
    for (const door of this.doors.values()) door.want = 0;
    this.chats.step(dt);
    this.stepPeople(dt);
    this.chargers.step(dt);
    swingDoors(this.doors, dt);
  }

  /** Only one person decides to come out in any frame, because finding a way is slow. */
  stepPeople(dt) {
    let outside = 0,
      planned = false;
    for (const person of this.people.values()) if (person.out) outside++;
    const most = mostOutside(this.people.size);
    for (const person of this.people.values()) {
      if (person.fight) continue;
      if (person.out) {
        this.routine.step(person, dt);
        continue;
      }
      if (!this.isReady(person, dt, planned, outside >= most)) continue;
      person.urgent = false;
      planned = true;
      if (this.routine.comeOut(person)) outside++;
    }
  }

  /** Whether somebody indoors may think about coming out. */
  isReady(person, dt, planned, crowded) {
    if (!person.c) return false;
    person.wait -= dt;
    if (person.wait > 0) return false;
    if (person.urgent) return true;
    const onGuard = person.hold || person.c.order === GUARD_ORDER;
    return !planned && (!crowded || onGuard);
  }

  /** Rings under whoever is taking orders. */
  marks(ids) {
    this.markers.show(ids, this.people);
  }

  /** The person under a tap, if any. */
  pick(tapX, tapY) {
    let nearest = null,
      least = TAP_RADIUS;
    for (const person of this.people.values()) {
      if (!person.out) continue;
      const point = this.projected.set(person.x, person.y + 0.5, person.z).project(this.world.camera),
        x = ((point.x + 1) / 2) * innerWidth,
        y = ((1 - point.y) / 2) * innerHeight,
        away = Math.hypot(x - tapX, y - tapY);
      if (point.z >= 1 || away >= least) continue;
      least = away;
      nearest = person;
    }
    return nearest;
  }
}
