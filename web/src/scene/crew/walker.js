// Moves people over the ground, and puts their figures where they are.
import { angleBetween, jitter, smoothstep } from '../maths.js';

const STROLL = 0.8, // metres a second
  WALK = 0.85,
  SQUEEZING = 0.5,
  WAITING = 0.001, // not quite 0, which would mean they had arrived
  FLYING = 2.6,
  CRUISING = 1.5, // metres off the ground
  WORTH_FLYING = 5, // metres still to go
  LANDING = 1.6,
  JET = { life: 0.3, from: 0.16, to: 0.05, a: 0.85, c: [5, 3.4, 2.2] },
  PATIENCE = 1.4; // seconds somebody waits before stepping round whoever is in the way
/** What `follow` answers when there is no way there. */
export const NO_WAY = -1;

export class Walker {
  constructor(crew) {
    this.crew = crew;
  }

  /** One step straight towards a point. Returns the speed, or 0 when there. */
  toward(person, x, z, dt, speed = STROLL) {
    const dx = x - person.x,
      dz = z - person.z,
      distance = Math.hypot(dx, dz);
    if (distance < 0.06) return 0;
    const step = Math.min(distance, speed * dt);
    person.x += (dx / distance) * step;
    person.z += (dz / distance) * step;
    person.heading = Math.atan2(-dz, dx);
    return speed;
  }

  /** Walks a planned route, planning it first if the goal is new. Returns the speed, 0 when there, or NO_WAY. */
  follow(person, goal, dt) {
    if ((person.goal !== goal || !person.path) && !this.planRoute(person, goal)) return NO_WAY;
    if (!person.path.length) return 0;
    const [x, z] = person.path[0],
      speed = this.isFlying(person) ? FLYING : this.giveWay(person, person.pace || WALK, dt);
    if (speed === WAITING) return speed;
    if (this.toward(person, x, z, dt, speed) === 0) {
      person.path.shift();
      if (!person.path.length) return 0;
    }
    return speed;
  }

  /** A robot with a jetpack takes off for anything but the shortest walk, and lands just before it gets there. */
  isFlying(person) {
    if (!person.c?.jet || !person.path?.length) return (person.flies = false);
    const [x, z] = person.path.at(-1),
      left = Math.hypot(x - person.x, z - person.z);
    person.flies = left > (person.flies ? LANDING : WORTH_FLYING);
    return person.flies;
  }

  /** Eases up and down, with flames under both nozzles. Returns how far off the ground they are. */
  hover(person, dt) {
    const wanted = person.flies && person.path?.length ? CRUISING : 0;
    person.lift = (person.lift || 0) + (wanted - (person.lift || 0)) * Math.min(1, dt * 3);
    if (person.lift < 0.05) return 0;
    const back = 0.11,
      { heading } = person,
      x = person.x - Math.cos(heading) * back,
      z = person.z + Math.sin(heading) * back;
    this.crew.world.puffs.add(
      x + jitter(0.05),
      person.y + person.lift + 0.45,
      z + jitter(0.05),
      jitter(0.2),
      -2.4,
      jitter(0.2),
      JET,
    );
    return person.lift;
  }

  planRoute(person, goal) {
    const { nav } = this.crew,
      { x, z } = person;
    person.goal = person.target = goal;
    const start = nav.free(x, z) ? [x, z] : nav.open(x, z, 2);
    person.path = start && nav.path(start, goal);
    return !!person.path;
  }

  /** Whoever has somebody just in front waits, then steps aside. The pair settle who by name. */
  giveWay(person, speed, dt) {
    for (const other of this.crew.people.values()) {
      if (other === person || !other.out || !this.inTheWay(person, other)) continue;
      person.stuck = (person.stuck || 0) + dt;
      if (person.stuck < PATIENCE) return WAITING;
      this.sidestep(person, other, dt);
      speed = SQUEEZING;
      if (person.stuck > 4) person.stuck = 0;
    }
    return speed;
  }

  inTheWay(person, other) {
    const dx = other.x - person.x,
      dz = other.z - person.z,
      ahead = dx * Math.cos(person.heading) - dz * Math.sin(person.heading);
    return Math.hypot(dx, dz) < 0.75 && ahead > 0.2 && (other.speed < 0.1 || person.id > other.id);
  }

  sidestep(person, other, dt) {
    const dx = other.x - person.x,
      dz = other.z - person.z,
      distance = Math.hypot(dx, dz),
      x = person.x - (dz / distance) * dt * 0.8,
      z = person.z + (dx / distance) * dt * 0.8;
    if (!this.crew.nav.free(x, z)) return;
    person.x = x;
    person.z = z;
  }

  /** Puts the figure where its person is, moving how they move. `door` is the one they are going through. */
  settle(person, speed, action, dt, door = null) {
    const { figure } = person;
    person.speed = (person.speed || 0) + (speed - (person.speed || 0)) * Math.min(1, dt * 7);
    if (person.speed > 0.1) person.action = action === 'carry' ? 'carry' : 'walk';
    else person.action = action;
    const height = this.standingHeight(person, door);
    person.y = person.y == null ? height : person.y + (height - person.y) * Math.min(1, dt * 9);
    const lift = this.hover(person, dt),
      isUp = lift > 0.3;
    figure.position.set(person.x, person.y + lift, person.z);
    figure.rotation.y += angleBetween(figure.rotation.y, person.heading) * Math.min(1, dt * 7);
    figure.act(isUp ? 'fly' : action, dt, isUp ? 0 : person.speed);
  }

  standingHeight({ x, z }, door) {
    const { nav, world } = this.crew,
      step = door ? door.step * smoothstep(1.1, 0.5, Math.hypot(x - door.at[0], z - door.at[1])) : 0;
    return world.ground.height(x, z) + Math.max(nav.floor(x, z), step);
  }
}
