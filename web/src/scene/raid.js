// A raid on the screen. The rules decide who sees, hits and breaks what; this moves people round the
// walls, takes the player's orders, and draws it.
import * as THREE from 'three';
import { outward } from './crew/person.js';
import { sim } from '../data/sim.js';
import { angleBetween, jitter } from './maths.js';
import { Alert } from './raid/alert.js';
import { describeGround } from './raid/briefing.js';
import { Convoy } from './raid/convoy.js';
import { Gunfire } from './raid/gunfire.js';
import { takePosts } from './raid/posts.js';
import { entryPoint, recruit } from './raid/recruits.js';
import { makeReady, Tactics } from './raid/tactics.js';

const RULES_EVERY = 0.2, // seconds between asking the rules what happened
  TAP_RADIUS = 34, // pixels
  EMBERS = { life: 2.4, from: 1, to: 4, a: 0.5, c: [7, 3, 1] },
  RUBBLE = { ...EMBERS, c: [0.2, 0.15, 0.12] };

const average = (list, axis) => list.reduce((sum, one) => sum + one[axis], 0) / list.length;
const isStanding = (fighter) => !fighter.record.down && !fighter.p?.gone;

export class Raid {
  constructor(world) {
    this.world = world;
    this.crew = world.crew;
    /** Everybody in it, turrets included: {id, ours, turret, record, p}. `p` is the figure's person. */
    this.men = new Map();
    /** Seconds since the rules were last asked. */
    this.since = 0;
    /** All of the raiders are out of their vehicles. */
    this.here = false;
    this.done = false;
    this.report = sim.raidBegin(describeGround(world, this.crew.state?.modules));
    if (!this.report) {
      this.done = true;
      return;
    }
    this.gunfire = new Gunfire(this.crew.group, world.puffs);
    this.tactics = new Tactics(this);
    this.alert = new Alert(this);
    world.siren.start();
    world.fence(true);
    this.muster();
    this.watchThemCome();
  }

  /** Everybody who fights gets ready, and everybody else goes indoors. */
  muster() {
    const { fighters } = this.report;
    for (const person of this.crew.people.values())
      if (person.out && !fighters.some((f) => f.id === person.id) && !person.todo[0]?.near)
        person.todo = [{ enter: this.crew.home(person) }];
    for (const record of fighters) this.add(record);
    const defenders = [...this.men.values()].filter((m) => m.p && m.ours).map((m) => m.p);
    takePosts(
      this.world,
      defenders,
      fighters.find((f) => !f.ours),
    );
  }

  /** Looking out over the wall, the way a guard would. */
  watchThemCome() {
    const coming = this.report.fighters.filter((f) => !f.ours),
      x = average(coming, 'x'),
      z = average(coming, 'z'),
      raiders = [...this.men.values()].filter((m) => !m.ours);
    this.from = [x, z];
    this.convoy = new Convoy(this.world, x, z, raiders);
    this.look(0.72, 64, 50, 1.05, 2.2);
  }

  /** Points the camera part of the way out to where they come from. */
  look(part, tallDistance, wideDistance, polar, rate) {
    const [x, z] = this.from;
    this.world.goal = {
      t: new THREE.Vector3(x * part, 0, z * part),
      d: this.world.camera.aspect < 1 ? tallDistance : wideDistance,
      polar,
      az: Math.atan2(-x, -z) + 0.35,
      rate,
    };
  }

  /** A building or a piece of the wall, by the name the rules use for it. */
  thing(id) {
    return id.includes('#') ? this.world.rampart.at(id) : this.world.items.get(id);
  }

  // ------------------------------------------------------------ who fights ---
  add(record) {
    const { id, ours, turret } = record;
    if (this.men.has(id)) return;
    const fighter = { id, ours, turret, record };
    if (turret) Object.assign(fighter, { item: this.world.items.get(id), x: record.x, z: record.z });
    else if (!this.enlist(fighter)) return;
    this.men.set(id, fighter);
  }

  enlist(fighter) {
    const person = recruit(this.crew, fighter.record);
    if (!person) return false;
    if (fighter.ours) {
      person.todo = [];
      person.order = null;
      person.answering = null;
    }
    makeReady(person);
    fighter.p = person;
    return true;
  }

  /** Brings one more of our people into it. False when they cannot. */
  join(id) {
    const person = this.crew.people.get(id);
    if (!person || this.men.has(id)) return this.men.has(id);
    const [x, z] = entryPoint(this.crew, person);
    if (!sim.raidJoin(id, x, z)) return false;
    this.add({ id, ours: true, x, z, hp: 1 });
    return true;
  }

  /** Sends people to a place, or after a raider. How many went. */
  order(ids, x, z, foe) {
    let count = 0;
    for (const id of ids) {
      if (!this.join(id)) continue;
      const fighter = this.men.get(id);
      if (fighter.record.down) continue;
      const order = foe ? { foe } : this.placeFor(x, z, count);
      if (!order) continue;
      fighter.p.order = order;
      fighter.p.path = null;
      count++;
    }
    return count;
  }

  /** The first one goes to the very spot, the others stand round it. */
  placeFor(x, z, number) {
    const angle = number * 2.4,
      radius = number ? 0.9 + number * 0.25 : 0,
      at = this.crew.nav.open(x + Math.cos(angle) * radius, z + Math.sin(angle) * radius, 6);
    return at && { at };
  }

  // ----------------------------------------------------------- every frame ---
  step(dt) {
    if (!this.here && !this.arrive(dt)) return;
    this.gunfire.step(dt);
    for (const fighter of this.men.values()) this.stepFighter(fighter, dt);
    this.world.shadowsDirty = true;
    if (this.report.over) {
      this.done = true;
      return;
    }
    this.since += dt;
    if (this.since >= RULES_EVERY) this.askRules();
  }

  /** They drive in, stop, and climb out. True once everybody is on the ground. */
  arrive(dt) {
    if (this.convoy.driveIn(dt)) return false;
    let waiting = 0;
    for (const raider of this.men.values()) {
      if (raider.ours) continue;
      if (this.climbOut(raider, dt)) this.crew.walker.settle(raider.p, 0, 'watch', dt);
      else waiting++;
    }
    if (waiting) return false;
    this.here = true;
    this.look(0.62, 60, 46, 0.9, 1.4);
    return true;
  }

  /** True once a raider is on the ground. */
  climbOut(raider, dt) {
    if (raider.out) return true;
    raider.wait -= dt;
    if (raider.wait >= 0) return false;
    const [x, z] = raider.seat;
    raider.out = true;
    Object.assign(raider.p, { x, z, start: [x, z] });
    raider.p.figure.visible = true;
    return true;
  }

  stepFighter(fighter, dt) {
    if (fighter.turret) this.aimTurret(fighter, dt);
    else if (fighter.p.gone) fighter.p.figure.visible = false;
    else if (fighter.record.down) this.fall(fighter.p, dt);
    else this.tactics.move(fighter, dt);
  }

  aimTurret({ item, record, x, z }, dt) {
    const enemy = this.men.get(record.foe);
    if (!enemy || !item) return;
    const { rotation } = item.group,
      wanted = Math.atan2(-(enemy.p.z - z), enemy.p.x - x);
    rotation.y += angleBetween(rotation.y, wanted) * Math.min(1, dt * 6);
  }

  fall(person, dt) {
    const { figure, y } = person;
    person.fallen = true;
    figure.rotation.z += (1.5 - figure.rotation.z) * Math.min(1, dt * 5);
    figure.position.y = y + 0.1 * Math.min(1, figure.rotation.z);
  }

  /** Tells the rules where everybody is, and shows what happened. */
  askRules() {
    const places = [];
    for (const { id, p: person } of this.men.values()) {
      if (!person) continue;
      places.push(person.gone ? `${id},gone` : `${id},${person.x.toFixed(2)},${person.z.toFixed(2)}`);
    }
    this.report = sim.raidStep(this.since, places.join(';'));
    for (const record of this.report.fighters) {
      const fighter = this.men.get(record.id);
      if (!fighter) continue;
      fighter.record = record;
      const target = this.men.get(record.shot);
      if (target) this.gunfire.shoot(fighter, target, record.hit);
    }
    this.broken ??= new Set();
    for (const id of this.report.wrecked) if (!this.broken.has(id)) this.wreck(id);
    this.alert.step(this.since);
    this.since = 0;
  }

  wreck(id) {
    this.broken.add(id);
    const thing = this.thing(id);
    if (id.includes('#')) {
      this.world.fence(true, +id.split('#')[1]);
      for (const { p: person } of this.men.values()) if (person) person.path = null;
    }
    if (!thing) return;
    for (let i = 0; i < 30; i++)
      this.world.puffs.add(
        thing.x + jitter(thing.size),
        1 + Math.random() * 2,
        thing.z + jitter(thing.size),
        jitter(5),
        2 + Math.random() * 4,
        jitter(5),
        i % 3 ? RUBBLE : EMBERS,
      );
  }

  // ------------------------------------------------- for the interface ---
  /** Health bars for whoever is still standing, and how worn each building is. */
  bars() {
    const health = [...this.men.values()].filter(isStanding).map((fighter) => this.healthBar(fighter)),
      wear = Object.entries(this.report.wear || {}).map(([id, left]) => this.wearBar(this.thing(id), left));
    return [...health, ...wear].filter((bar) => bar?.on);
  }

  healthBar({ p: person, x, z, ours, turret, record }) {
    const at = person || { x, z },
      point = this.world.screen(at, turret ? 2.4 : (at.y || 0) + 1.25);
    return { ...point, kind: `hp ${ours ? 'ours' : 'foe'}`, text: '', f: record.hp };
  }

  wearBar(thing, left) {
    if (!thing) return null;
    return { ...this.world.screen(thing, 2), kind: 'down', text: `${Math.round((1 - left) * 100)}%` };
  }

  /** Id of the raider under a tap, if any. */
  pick(tapX, tapY) {
    let nearest = null,
      least = TAP_RADIUS;
    for (const fighter of this.men.values()) {
      if (fighter.ours || !isStanding(fighter)) continue;
      const point = this.world.screen({ x: fighter.p.x, z: fighter.p.z }, 0.6),
        away = Math.hypot(point.x - tapX, point.y - tapY);
      if (!point.on || away >= least) continue;
      least = away;
      nearest = fighter.id;
    }
    return nearest;
  }

  counts() {
    let foes = 0,
      ours = 0;
    for (const fighter of this.men.values()) {
      if (this.here && !isStanding(fighter)) continue;
      if (fighter.ours) ours++;
      else foes++;
    }
    return this.here ? { foes, ours } : { foes, ours, coming: true, fly: this.convoy.hasHopper };
  }

  // --------------------------------------------------------------- the end ---
  /** Sends everybody back to what they were doing. Returns what the rules have to say about it. */
  end() {
    if (this.here) this.convoy.depart();
    else this.convoy.remove();
    this.gunfire.clear();
    for (const fighter of this.men.values()) if (fighter.p) this.standDown(fighter);
    const events = sim.raidEnd();
    this.world.siren.stop();
    this.world.fence(false);
    return events;
  }

  standDown({ ours, record, p: person }) {
    if (!ours || person.guest) {
      this.crew.group.remove(person.figure);
      return;
    }
    Object.assign(person, {
      fight: false,
      fallen: false,
      pace: 0,
      path: null,
      order: null,
      answering: null,
      todo: [],
    });
    person.figure.rotation.z = 0;
    if (record.down) this.crew.vanish(person);
    else if (person.hold)
      person.todo = [
        { do: 'watch', face: outward(person.x, person.z), t: 2 },
        ...(this.crew.plan(person) || []),
      ];
  }
}
