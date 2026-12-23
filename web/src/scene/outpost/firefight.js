// Two lines of people shooting at each other at the edge of somebody's base. Only for show: the rules decide how it ends.
import { Astronaut } from '../crew.js';
import { jitter } from '../maths.js';
import { mats } from '../models/materials.js';
import { Gunfire } from '../raid/gunfire.js';
import { PLOT } from './plans.js';

const NEAREST_LINE = 17, // metres from the middle of the base to where the defenders stand
  CLEAR_OF_WALLS = 6,
  FRONT = 14, // metres to either side that the fight takes up
  GAP = 13, // and how much further out the attackers are
  SPACING = 3.4,
  PACE = 1.7,
  RUN = 3.4,
  HIT_ODDS = 0.35,
  FAR_AWAY = 70, // metres
  LYING = 1.5,
  SMOKE = { life: 5, from: 0.8, to: 4.5, a: 0.4, c: [0.1, 0.085, 0.075] };

export class Firefight {
  /** x, z: the middle of the base. from: the direction the attackers came from, as an angle. */
  constructor(world, group, { id, x, z, from, attackers, defenders, pieces = [] }) {
    Object.assign(this, { world, group, id, x, z, from, pieces });
    /** The attackers have run. */
    this.isOver = false;
    this.line = this.clearLine();
    this.gunfire = new Gunfire(group, world.puffs);
    this.fighters = [
      ...Array.from({ length: defenders }, (_, i) => this.addFighter(true, i, defenders)),
      ...Array.from({ length: attackers }, (_, i) => this.addFighter(false, i, attackers)),
    ];
    this.untilSmoke = 0;
  }

  /** Just outside whatever stands on the side the attackers come from. */
  clearLine() {
    const [outX, outZ] = [Math.cos(this.from), Math.sin(this.from)];
    let line = NEAREST_LINE;
    for (const piece of this.pieces) {
      const dx = piece.x - this.x,
        dz = piece.z - this.z;
      if (Math.abs(dz * outX - dx * outZ) < FRONT)
        line = Math.max(line, dx * outX + dz * outZ + CLEAR_OF_WALLS);
    }
    return line;
  }

  /** The middle of the attackers' line. */
  get attackersAt() {
    const far = this.line + GAP;
    return [this.x + Math.cos(this.from) * far, this.z + Math.sin(this.from) * far];
  }

  addFighter(ours, i, count) {
    const figure = ours ? new Astronaut() : new Astronaut(1.15, true),
      fighter = { ours, figure, slot: i - (count - 1) / 2, wait: Math.random() * 2, y: 0 };
    this.group.add(figure);
    [fighter.x, fighter.z] = fighter.to = this.placeInLine(fighter);
    return fighter;
  }

  /** Somebody of ours runs from x, z to the defenders' line. */
  join(figure, x, z) {
    const fighter = { ours: true, figure, slot: jitter(5), wait: Math.random(), x, y: 0, z, pace: RUN };
    this.group.add(figure);
    fighter.to = this.placeInLine(fighter);
    this.fighters.push(fighter);
  }

  /** Everybody and everything within `radius` of where a missile came down. Knocks them over. */
  hitBy({ x, z }, radius) {
    const isNear = (thing, size = 0) => Math.hypot(thing.x - x, thing.z - z) < radius + size,
      hit = this.fighters.filter((fighter) => !fighter.isDown && isNear(fighter)),
      piece = this.pieces.find((candidate) => !candidate.isWrecked && isNear(candidate, -1));
    for (const fighter of hit) fighter.isDown = true;
    if (piece) this.wreck(piece);
    const defenders = hit.filter((fighter) => fighter.ours).length;
    return { attackers: hit.length - defenders, defenders, building: piece?.building || '' };
  }

  wreck(piece) {
    piece.isWrecked = true;
    piece.model.scale.y *= 0.55;
    piece.model.solid.material = mats.dead;
  }

  /** Whoever is left of the attackers makes off. */
  rout() {
    this.isOver = true;
    for (const fighter of this.fighters)
      if (!fighter.ours)
        fighter.to = [fighter.x + Math.cos(this.from) * FAR_AWAY, fighter.z + Math.sin(this.from) * FAR_AWAY];
  }

  /** Somewhere along their own line, a little nearer or further than last time. */
  placeInLine({ ours, slot }) {
    const { from } = this,
      far = this.line + (ours ? 0 : GAP) + jitter(3),
      aside = slot * SPACING + jitter(1.6);
    return [
      this.x + Math.cos(from) * far - Math.sin(from) * aside,
      this.z + Math.sin(from) * far + Math.cos(from) * aside,
    ];
  }

  step(dt) {
    for (const fighter of this.fighters) this.stepFighter(fighter, dt);
    this.gunfire.step(dt);
    this.smoke(dt);
  }

  stepFighter(fighter, dt) {
    if (fighter.isDown) {
      const { rotation } = fighter.figure;
      rotation.z += (LYING - rotation.z) * Math.min(1, dt * 5);
      return;
    }
    const { figure } = fighter,
      dx = fighter.to[0] - fighter.x,
      dz = fighter.to[1] - fighter.z,
      left = Math.hypot(dx, dz),
      isWalking = left > 0.15,
      pace = fighter.pace ?? PACE;
    if (isWalking) {
      fighter.x += (dx / left) * pace * dt;
      fighter.z += (dz / left) * pace * dt;
      figure.rotation.y = Math.atan2(-dz, dx);
    } else this.fight(fighter, dt);
    fighter.y = this.world.ground.height(fighter.x, fighter.z);
    figure.position.set(fighter.x, fighter.y, fighter.z);
    figure.act(isWalking ? 'walk' : this.standing, dt, isWalking ? pace : 0);
  }

  /** Shoots at whoever is opposite, and now and then moves along the line. */
  fight(fighter, dt) {
    const others = this.fighters.filter((other) => other.ours !== fighter.ours && !other.isDown);
    if (!others.length || this.isOver) return;
    if (fighter.foe?.isDown) fighter.foe = null;
    fighter.foe ??= others[Math.floor(Math.random() * others.length)];
    fighter.figure.rotation.y = Math.atan2(-(fighter.foe.z - fighter.z), fighter.foe.x - fighter.x);
    fighter.wait -= dt;
    if (fighter.wait > 0) return;
    fighter.wait = 0.7 + Math.random() * 1.8;
    this.gunfire.shoot(fighter, fighter.foe, Math.random() < HIT_ODDS);
    if (Math.random() > 0.16) return;
    fighter.foe = null;
    fighter.to = this.placeInLine(fighter);
  }

  get standing() {
    return this.isOver ? 'watch' : 'aim';
  }

  /** From the building nearest the attackers. No flames: there is no air to burn. */
  smoke(dt) {
    this.untilSmoke -= dt;
    if (this.untilSmoke > 0) return;
    this.untilSmoke = 0.25;
    const x = Math.cos(this.from) * PLOT,
      z = Math.sin(this.from) * PLOT;
    this.world.puffs.add(
      this.x + x + jitter(1),
      this.world.ground.height(this.x + x, this.z + z) + 2,
      this.z + z + jitter(1),
      0.8,
      1.6 + Math.random(),
      jitter(0.6),
      SMOKE,
    );
  }
}
