// Decides what somebody does next outside. A plan is a list of steps (see person.js), or null to stay in.
import * as THREE from 'three';
import { FULL_TURN, randomBetween, randomItem } from '../maths.js';
import { isLow } from './chargers.js';
import { JOBS, OUTDOORS } from './duties.js';
import { outward } from './person.js';

/** The standing order that puts somebody on guard. The rules number them. */
export const GUARD_ORDER = 7;

const HOMES = ['Habitat', 'Workshop', 'Greenhouse'],
  ROUND_CORNERS = 14,
  CORNERS_AT_ONCE = 4,
  REPAIR_SECONDS = 30; // then they look whether it is finished

/** A corner of the round guards walk, inside the wall and clear of the pad. */
function roundCorner(corner) {
  const angle = (corner / ROUND_CORNERS) * FULL_TURN,
    south = Math.sin(angle);
  return [Math.cos(angle) * 21.5, south * (south < 0 ? 20 : 19.5) + (south > 0 ? 1 : 0)];
}

export class Planner {
  constructor(crew) {
    this.crew = crew;
  }

  // ------------------------------------------------------- finding places ---
  /** The building somebody is posted to. */
  postOf(person) {
    return this.crew.list?.find((item) => item.id === person.c.at);
  }

  /** Id of the building somebody goes in and out of. */
  homeOf(person) {
    const { doors, list } = this.crew,
      post = this.postOf(person);
    if (post && doors.has(post.id)) return post.id;
    for (const kind of HOMES) {
      const home = list.find((item) => item.kind === kind && doors.has(item.id));
      if (home) return home.id;
    }
    return null;
  }

  /** Just inside the barricade somebody mans, side by side with whoever else is there. */
  standOf(person) {
    const post = this.postOf(person);
    if (!post || !/Barricade/.test(post.kind)) return null;
    const before = [...this.crew.people.values()].filter(
        (other) => other !== person && other.c?.at === post.id && other.id < person.id,
      ).length,
      away = Math.hypot(post.x, post.z) || 1,
      inside = 1 - (post.size + 0.35) / away,
      aside = before - 0.3;
    return this.crew.nav.open(
      post.x * inside - (post.z / away) * aside,
      post.z * inside + (post.x / away) * aside,
      2.5,
    );
  }

  /** Somewhere to do a job at a building, away from everybody else: { at, face, act, id }. */
  jobAt(item) {
    const { matrixWorld } = item.group,
      taken = [...this.crew.people.values()]
        .filter((person) => person.out && person.target)
        .map((person) => person.target),
      shuffled = [...(JOBS[item.kind] || [])].sort(() => Math.random() - 0.5);
    for (const [x, z, faceX, faceZ, act] of shuffled) {
      const stand = new THREE.Vector3(x, 0, z).applyMatrix4(matrixWorld),
        face = new THREE.Vector3(faceX, 0, faceZ).applyMatrix4(matrixWorld),
        at = this.crew.nav.open(stand.x, stand.z, 0.9);
      if (at && !taken.some((other) => Math.hypot(other[0] - at[0], other[1] - at[1]) < 1))
        return { at, face: [face.x, face.z], act, id: item.id };
    }
    return null;
  }

  /** Anywhere round the outside of a building, to put it right. */
  repairAt(item) {
    for (let i = 0; i < 14; i++) {
      const angle = Math.random() * FULL_TURN,
        away = item.size + 0.7,
        at = this.crew.nav.open(item.x + Math.cos(angle) * away, item.z + Math.sin(angle) * away, 1);
      if (at) return { at, face: [item.x, item.z], act: 'weld', id: item.id };
    }
    return null;
  }

  // ------------------------------------------------------------ plans ---
  work(job, seconds) {
    return [{ go: job.at }, { do: job.act, face: job.face, t: seconds, id: job.id }];
  }

  goHome(person) {
    const home = this.homeOf(person);
    return home ? [{ enter: home }] : [];
  }

  plan(person) {
    const { c: member, errand } = person,
      { list, busy } = this.crew;
    if (!list || /Outpost/.test(member.doing) || busy.has(member.id)) return null;
    if (member.infirm) return this.repair(person);
    if (errand) {
      person.errand = null;
      return errand;
    }
    return isLow(person) ? this.recharge(person) : this.duty(person);
  }

  duty(person) {
    const { order, doing } = person.c;
    if (order === GUARD_ORDER) return this.guard(person);
    if (/Maintenance/.test(doing)) return this.maintain(person);
    return this.build(person) || (this.isIdleRobot(person) && this.charge(person)) || this.dayWork(person);
  }

  /** People recover indoors. A damaged robot stands in the shelter until it is mended. */
  repair(person) {
    return person.c.humanoid ? this.crew.chargers.visit(person, 'repair', REPAIR_SECONDS) : null;
  }

  get isNight() {
    const { time } = this.crew.world;
    return time > 0.74 && time < 0.97;
  }

  /** On watch: where they were told, or a slow round of the edge. */
  guard(person) {
    const stand = this.standOf(person);
    if (stand)
      return [
        { go: stand },
        { do: 'watch', face: outward(...stand), t: randomBetween(30, 50) },
        ...this.pace(stand, 5).slice(0, 2),
      ];
    return person.hold ? this.pace(person.hold, 4.5) : this.patrol(person);
  }

  /** Mends what is broken, by night too. By day, goes round cleaning and checking. */
  maintain(person) {
    const { list, state } = this.crew,
      back = this.goHome(person),
      broken = list.filter((item) => !item.ok && !item.build && item.working == null);
    if (broken.length) {
      const job = this.repairAt(randomItem(broken));
      if (job) return [...this.work(job, randomBetween(14, 26)), ...back];
    }
    if (this.isNight) return null;
    const checkable = list.filter((item) => JOBS[item.kind] && !item.build),
      panels = list.filter((item) => item.kind === 'Generator').concat(checkable.slice(0, 1)),
      dusty = state.dust > 0.06,
      steps = [];
    for (let i = 0; i < 3; i++) {
      const job = this.jobAt(randomItem(dusty && Math.random() < 0.6 ? panels : checkable));
      if (job) steps.push(...this.work(job, randomBetween(7, 15)));
    }
    return [...steps, ...back];
  }

  /** Workshop people carry parts out to whatever is going up. */
  build(person) {
    const site = this.crew.list.find((item) => item.build || item.working != null);
    if (!site || this.postOf(person)?.kind !== 'Workshop') return null;
    const job = this.repairAt(site);
    if (!job) return null;
    return [
      { go: job.at, carry: 1 },
      { do: 'weld', face: job.face, t: randomBetween(16, 30), id: job.id },
      ...this.goHome(person),
    ];
  }

  /** At night, and with no work of its own, a robot waits in the shelter. */
  isIdleRobot(person) {
    return person.c.humanoid && (this.isNight || !this.postOf(person));
  }

  /** With every stall taken it goes in, and charges upstairs. */
  recharge(person) {
    return this.charge(person) || (person.out ? this.goHome(person) : null);
  }

  charge(person) {
    const { chargers } = this.crew,
      visit = chargers.visit(person, 'charge', chargers.secondsToFill(person)),
      isGuard = person.c.order === GUARD_ORDER;
    return visit && [...visit, ...(isGuard ? [] : this.goHome(person))];
  }

  dayWork(person) {
    if (this.isNight) return null;
    const { list, doors } = this.crew,
      post = this.postOf(person);
    if (!post) return Math.random() < 0.5 ? this.lookAround(person) : null;
    if (OUTDOORS.has(post.kind)) return this.tend(person, post);
    const depot = list.find((item) => item.kind === 'StorageDepot' && !item.build),
      habitat = list.find((item) => item.kind === 'Habitat' && doors.has(item.id));
    if (post.kind === 'Greenhouse' && habitat)
      return this.fetch(person, post, depot && Math.random() < 0.5 ? depot : habitat);
    if (post.kind === 'Workshop' && depot) return this.fetch(person, depot, post);
    return null;
  }

  /** Two jobs at the building they are posted to. */
  tend(person, post) {
    const first = this.jobAt(post),
      second = this.jobAt(post);
    if (!first) return null;
    return [
      ...this.work(first, randomBetween(10, 20)),
      ...(second ? this.work(second, randomBetween(8, 14)) : []),
      ...this.goHome(person),
    ];
  }

  /** Carries supplies from one building to another. */
  fetch(person, from, to) {
    const { doors } = this.crew,
      door = doors.get(from.id),
      source = door ? { at: door.out, face: door.at } : this.jobAt(from),
      yard = doors.has(to.id) ? null : this.jobAt(to);
    if (!source) return null;
    const pickUp = [{ go: source.at }, { do: 'check', face: source.face, t: 2.2 }];
    if (!yard) return [...pickUp, { enter: to.id, carry: 1 }];
    return [
      ...pickUp,
      { go: yard.at, carry: 1 },
      { do: 'check', face: yard.face, t: 4 },
      ...this.goHome(person),
    ];
  }

  /** Nothing to do: a walk to the edge to look at the hills. */
  lookAround(person) {
    const at = this.crew.nav.open(randomBetween(7, 15), randomBetween(16, 19));
    if (!at) return null;
    return [
      { go: at },
      { do: 'point', face: [at[0] - 30, at[1] - 60], t: randomBetween(8, 14) },
      ...this.goHome(person),
    ];
  }

  /** A few steps round one spot, so somebody told to guard it is not a statue. */
  pace([x, z], radius) {
    const start = Math.random() * FULL_TURN,
      steps = [];
    for (let i = 0; i < 4; i++) {
      const angle = start + i * 1.57,
        at = this.crew.nav.open(x + Math.cos(angle) * radius, z + Math.sin(angle) * radius, 1.6);
      if (at) steps.push({ go: at });
    }
    return [...steps, { do: 'watch', face: outward(x, z), t: randomBetween(3, 7) }];
  }

  /** The round of the base: always moving on to the next corner, with a short look outward now and then. */
  patrol(person) {
    this.joinRound(person);
    const steps = [];
    for (let i = 0; i < CORNERS_AT_ONCE; i++) {
      person.corner = (person.corner + person.direction + ROUND_CORNERS) % ROUND_CORNERS;
      const at = this.crew.nav.open(...roundCorner(person.corner), 3.5);
      if (at) steps.push({ go: at });
    }
    const last = steps.at(-1)?.go;
    if (!last) return null;
    return [...steps, { do: 'watch', face: outward(...last), t: randomBetween(2, 4.5) }];
  }

  /** Everybody keeps to their own direction, and starts from where they are. */
  joinRound(person) {
    const number = [...person.id].reduce((sum, letter) => sum + letter.charCodeAt(0), 0);
    person.direction ??= number % 2 ? 1 : -1;
    person.corner ??= person.out
      ? Math.round((Math.atan2(person.z, person.x) / FULL_TURN) * ROUND_CORNERS) + ROUND_CORNERS
      : number % ROUND_CORNERS;
  }
}
