// An ally's soldiers while they stay. They walk the same round as your own.
import { Astronaut } from './astronaut.js';
import { makeOutsider } from './person.js';

const GUEST = 'guest';

export class Watch {
  constructor(crew) {
    this.crew = crew;
    /** By id: 'guest0', 'guest1' and so on. */
    this.members = new Map();
  }

  step(guests, dt) {
    this.dismiss(GUEST, guests);
    this.addGuests(guests);
    for (const member of this.members.values()) {
      // in a fight the raid brings its own figures for the guests
      if (member.guest) member.figure.visible = !this.crew.world.rampart.shut;
      if (!member.fight) this.walkRound(member, dt);
    }
  }

  /** Sends away whoever is over the number there should be. */
  dismiss(kind, count) {
    for (const [id, member] of this.members) {
      if (!id.startsWith(kind) || +id.slice(kind.length) < count) continue;
      this.crew.group.remove(member.figure);
      this.members.delete(id);
    }
  }

  addGuests(count) {
    for (let i = 0; i < count; i++)
      this.add(GUEST + i, [-6 + i * 2, 21, 5], () => new Astronaut(), {
        pace: 0.85,
        corner: 3 + i * 4,
        guest: true,
      });
  }

  add(id, near, makeFigure, traits) {
    if (this.members.has(id)) return;
    const at = this.crew.nav.open(...near);
    if (!at) return;
    const figure = makeFigure();
    this.crew.group.add(figure);
    this.members.set(id, makeOutsider(id, figure, at, traits));
  }

  walkRound(member, dt) {
    const { walker, planner } = this.crew;
    if (!member.todo.length) member.todo = planner.patrol(member) || [];
    const job = member.todo[0];
    let speed = 0;
    if (job?.go) {
      speed = Math.max(0, walker.follow(member, job.go, dt));
      if (!speed) member.todo.shift();
    } else if (job) {
      member.heading += dt * 0.5;
      job.t -= dt;
      if (job.t < 0) member.todo.shift();
    }
    walker.settle(member, speed, '', dt);
  }
}
