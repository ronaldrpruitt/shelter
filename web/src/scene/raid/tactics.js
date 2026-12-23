// Moves the people in a fight. Who hits whom is up to the rules; this only gets everybody into place.
import { outward } from '../crew/person.js';
import { NO_WAY } from '../crew/walker.js';
import { atTheEdge } from '../defence/wall.js';
import { jitter } from '../maths.js';

const PACE = 1.7, // metres a second
  NOTICE = 26, // how near a raider has to be for somebody without orders to go and meet them
  ENOUGH = 9, // how near is near enough to a target while shooting at somebody else
  SPARK = { life: 0.35, from: 0.1, to: 0.02, a: 1, c: [9, 4, 1.5] };

const distanceBetween = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
/** -1, 0 or 1, so three raiders at the same place stand side by side. */
const placeInLine = (fighter) => (+fighter.id.slice(1) % 3) - 1;

export class Tactics {
  constructor(raid) {
    this.raid = raid;
    this.nav = raid.crew.nav;
    this.walker = raid.crew.walker;
  }

  /** One frame for one fighter on foot. */
  move(fighter, dt) {
    const { p: person, record } = fighter,
      foe = this.raid.men.get(record.foe);
    let action = foe ? 'aim' : 'watch',
      speed = fighter.ours ? this.defend(fighter, foe, dt) : this.attack(fighter, foe, dt);
    if (!fighter.ours && !speed && !foe && record.goal) {
      this.breakDown(person, this.raid.thing(record.goal));
      action = 'reach';
    }
    this.lookAt(person, foe, speed, action);
    if (speed < 0.01 && person.face) {
      person.heading = Math.atan2(-(person.face[1] - person.z), person.face[0] - person.x);
      speed = 0;
    }
    this.walker.settle(person, speed, speed > 0.1 && !foe ? '' : action, dt);
  }

  lookAt(person, foe, speed, action) {
    if (foe && speed <= 0.1) {
      const { x, z } = foe.p || foe;
      person.face = [x, z];
    } else if (!foe && action === 'watch') person.face ||= outward(person.x, person.z);
  }

  // ------------------------------------------------------------ raiders ---
  attack(fighter, foe, dt) {
    const { p: person, record } = fighter,
      goal = this.goalOf(fighter);
    if (foe && record.goal) return 0;
    if (!record.goal && goal && Math.hypot(person.x - goal[0], person.z - goal[1]) < 1.5)
      person.leaving = true;
    return person.leaving ? this.leave(person, dt) : this.walk(person, goal, dt);
  }

  /** Off over the hills, the way they came. */
  leave(person, dt) {
    const [startX, startZ] = person.start,
      speed = this.walker.toward(person, startX * 1.4, startZ * 1.4, dt, PACE);
    if (Math.hypot(person.x, person.z) > Math.hypot(startX, startZ) + 2) person.gone = true;
    return speed;
  }

  /** Where a raider is walking to: the near side of what they came to break, or the way out. */
  goalOf(fighter) {
    const { p: person, record } = fighter;
    if (!record.goal)
      return (person.exit ??= this.nav.open(...atTheEdge(...person.start), 8) || person.start);
    return record.goal.includes('#')
      ? this.wallGoal(person, record.goal, placeInLine(fighter))
      : this.buildingGoal(person, record.goal, placeInLine(fighter));
  }

  /** Up to a section of the wall, or into the hole where it was. */
  wallGoal(person, goal, place) {
    const isHole = this.raid.broken?.has(goal),
      wanted = goal + isHole;
    if (person.want === wanted) return person.to;
    person.want = wanted;
    const { x, z, out } = this.raid.thing(goal),
      away = isHole ? 0 : 1.9,
      aside = isHole ? 0 : place * 1.1;
    person.to = this.nav.open(
      x + out[0] * away - out[1] * aside,
      z + out[1] * away + out[0] * aside,
      1.5,
    ) || [x + out[0] * away, z + out[1] * away];
    return person.to;
  }

  /** The nearest free place round a building, trying further and further to either side. */
  buildingGoal(person, goal, place) {
    if (person.want === goal) return person.to;
    person.want = goal;
    const item = this.raid.thing(goal);
    if (!item) return null;
    const straight = Math.atan2(person.z - item.z, person.x - item.x) + place * 0.45,
      reach = item.size + 0.6;
    person.to = null;
    for (let i = 0; i < 9 && !person.to; i++) {
      const angle = straight + (i % 2 ? 1 : -1) * Math.ceil(i / 2) * 0.5;
      person.to = this.nav.open(item.x + Math.cos(angle) * reach, item.z + Math.sin(angle) * reach, 1.2);
    }
    return person.to;
  }

  breakDown(person, target) {
    const { x, y, z } = person;
    person.face = [target.x, target.z];
    if (Math.random() >= 0.5) return;
    this.raid.world.puffs.add(
      x + (target.x - x) * 0.2,
      y + 0.5,
      z + (target.z - z) * 0.2,
      jitter(2),
      1 + Math.random(),
      jitter(2),
      SPARK,
    );
  }

  // --------------------------------------------------------- our own people ---
  defend({ p: person }, foe, dt) {
    const { order } = person,
      prey = this.raid.men.get(order?.foe);
    if (prey) return this.hunt(person, prey, foe, dt);
    if (order?.at) {
      const speed = this.walk(person, order.at, dt);
      if (speed === 0) person.order = { held: true, isAuto: order.isAuto };
      return speed;
    }
    if (foe || order?.held || this.raid.report.retreat) return 0;
    const nearest = this.nearestRaider(person);
    return nearest ? this.chase(person, nearest.p, 1, dt) : 0;
  }

  /** After the raider they were sent for, unless there is somebody to shoot at from here. */
  hunt(person, prey, foe, dt) {
    if (prey.record.down || prey.p.gone) {
      person.order = null;
      return 0;
    }
    if (foe && (foe === prey || distanceBetween(person, prey.p) <= ENOUGH)) return 0;
    return this.chase(person, prey.p, 0.8, dt);
  }

  nearestRaider(person) {
    let nearest = null,
      least = NOTICE;
    for (const other of this.raid.men.values()) {
      if (other.ours || other.record.down || other.p.gone) continue;
      const away = distanceBetween(person, other.p);
      if (away >= least) continue;
      least = away;
      nearest = other;
    }
    return nearest;
  }

  /** Follows somebody on the move, looking again where they are every `interval` seconds. */
  chase(person, target, interval, dt) {
    if (!(person.untilLook > 0)) {
      person.untilLook = interval;
      person.mark = this.nav.open(target.x, target.z, 3);
    }
    person.untilLook -= dt;
    return this.walk(person, person.mark, dt);
  }

  // ------------------------------------------------------------- walking ---
  walk(person, to, dt) {
    if (!to) return 0;
    if (this.nav.at(person.x, person.z) < 0) return this.comeIn(person, dt);
    const speed = this.walker.follow(person, to, dt);
    return speed === NO_WAY ? this.walker.toward(person, to[0], to[1], dt, PACE) : speed;
  }

  /** From beyond the charted ground, straight to the edge of it. */
  comeIn(person, dt) {
    const edge = (person.edge ??= this.nav.open(...atTheEdge(person.x, person.z), 8));
    return edge ? this.walker.toward(person, edge[0], edge[1], dt, PACE) : 0;
  }
}

/** Gets somebody ready to be moved by Tactics. */
export function makeReady(person) {
  Object.assign(person, { fight: true, pace: PACE, path: null, goal: null });
}
