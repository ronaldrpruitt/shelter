// Who comes when something is under attack. The nearest go at once, and call in the others.
import { placeBehind } from './posts.js';

const AT_IT = 3.2, // metres from the edge of a thing at which a raider is breaking it
  EARSHOT = 14, // metres within which people hear it at once
  SPREADS = 9, // and how much further the call reaches every second
  FULL_ALARM = 60;

const isFree = ({ p: person, record }) =>
  !record.foe && !record.down && !person.fallen && (!person.order || person.order.isAuto);

export class Alert {
  constructor(raid) {
    this.raid = raid;
    /** What is under attack: id -> { since, called }. */
    this.calls = new Map();
  }

  /** Looks at who is breaking what, and sends whoever has heard of it. */
  step(dt) {
    const attacked = this.underAttack();
    for (const id of this.calls.keys()) if (!attacked.has(id)) this.calls.delete(id);
    for (const [id, raider] of attacked) {
      const { x, z } = this.raid.thing(id);
      if (!this.calls.has(id)) {
        this.calls.set(id, { since: 0, called: 0 });
        this.raid.world.ping(x, z, true);
      }
      const call = this.calls.get(id);
      call.since += dt;
      this.send(id, call, raider);
    }
  }

  /** Whatever a raider stands at and is breaking, with one of the raiders doing it. */
  underAttack() {
    const attacked = new Map();
    for (const { ours, record, p: person } of this.raid.men.values()) {
      if (ours || record.down || !record.goal || person.gone || this.raid.broken?.has(record.goal)) continue;
      const thing = this.raid.thing(record.goal);
      if (thing && Math.hypot(person.x - thing.x, person.z - thing.z) < (thing.size || 1) + AT_IT)
        attacked.set(record.goal, record.id);
    }
    return attacked;
  }

  send(id, call, raiderId) {
    const thing = this.raid.thing(id),
      heard = Math.min(FULL_ALARM, EARSHOT + SPREADS * call.since);
    for (const fighter of this.raid.men.values()) {
      const { ours, turret, p: person } = fighter;
      if (!ours || turret || person.answering === id || !isFree(fighter)) continue;
      if (Math.hypot(person.x - thing.x, person.z - thing.z) > heard) continue;
      const order = this.orderFor(id, thing, call, raiderId);
      if (!order) continue;
      Object.assign(person, { order, path: null, answering: id });
    }
  }

  /** Behind the wall where it is being broken, or straight at a raider who is already inside. */
  orderFor(id, thing, call, raiderId) {
    if (!id.includes('#')) return { foe: raiderId, isAuto: true };
    call.called++;
    const at = placeBehind(this.raid.crew.nav, { ...thing, size: 1.2 }, call.called);
    return at && { at, isAuto: true };
  }
}
