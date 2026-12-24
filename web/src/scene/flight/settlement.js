// A colony below the drone that nobody else is attacking: what a shot there hits.
import { jitter } from '../maths.js';
import { mats } from '../models/materials.js';
import { makeShield } from '../world/shieldDome.js';

const LYING = 1.5,
  SMOKE = { life: 5, from: 0.8, to: 3.6, a: 0.42, c: [0.09, 0.08, 0.08] },
  SMOKE_EVERY = 0.3, // seconds
  SHIELD = { radius: 25, height: 13 }; // metres

export const isNear = (thing, { x, z }, radius) => Math.hypot(thing.x - x, thing.z - z) < radius;

const standingAt = (pieces, spot, radius) =>
  pieces.find((candidate) => !candidate.isWrecked && isNear(candidate, spot, radius));

/** Fallen in, just now or some time ago. */
export function collapse(piece) {
  const { model } = piece,
    { solid } = model;
  piece.isWrecked = true;
  model.scale.y *= 0.42;
  model.rotation.z = 0.13;
  model.position.y -= 0.5;
  solid.material = mats.dead;
  // the glass is the first thing to go
  for (const part of solid.parent.children) part.visible = part === solid;
}

/** The building at that spot falls in. Answers with its name, or nothing. */
export function wreckAt(pieces, spot, radius) {
  const piece = standingAt(pieces, spot, radius);
  if (!piece) return '';
  collapse(piece);
  return piece.building;
}

export class Settlement {
  /** people: [{ figure, x, y, z }]. place: { id, name, mood, ready, shielded }. */
  constructor(group, { x, y, z, pieces, people }, place) {
    Object.assign(this, { x, y, z, pieces, people, place, id: place.id });
    if (!place.shielded) return;
    const shield = makeShield(SHIELD.radius, SHIELD.height);
    shield.position.set(x, y - 1, z);
    group.add(shield);
  }

  /** Under a shield, or because they expected it, nothing that is fired gets through. */
  get isSafe() {
    return this.place.ready || this.place.shielded;
  }

  /** How high something coming down there bursts: on the shield, if there is one. */
  surfaceAt({ x, y, z }) {
    const share = Math.hypot(x - this.x, z - this.z) / SHIELD.radius;
    if (!this.place.shielded || share >= 1) return y;
    return Math.max(y, this.y - 1 + SHIELD.height * Math.sqrt(1 - share * share));
  }

  hitBy(spot, radius) {
    if (this.isSafe)
      return { attackers: 0, defenders: 0, building: standingAt(this.pieces, spot, radius)?.building || '' };
    const hit = this.people.filter((person) => !person.isDown && isNear(person, spot, radius));
    for (const person of hit) person.isDown = true;
    return { attackers: 0, defenders: hit.length, building: wreckAt(this.pieces, spot, radius - 1) };
  }

  /** Somebody the gun could hit. */
  victimAt(spot, radius) {
    if (this.isSafe) return null;
    return this.people.find((person) => !person.isDown && isNear(person, spot, radius));
  }

  shootDown(person) {
    person.isDown = true;
    return { attackers: 0, defenders: 1, building: '' };
  }

  step(dt, puffs) {
    this.untilSmoke = (this.untilSmoke ?? 0) - dt;
    if (this.untilSmoke <= 0) {
      this.untilSmoke = SMOKE_EVERY;
      for (const { isWrecked, model, x, z } of this.pieces)
        if (isWrecked) puffs.add(x + jitter(3), model.position.y + 2, z + jitter(3), 0.3, 1.3, 0, SMOKE);
    }
    for (const { figure, isDown } of this.people)
      if (isDown) figure.rotation.z += (LYING - figure.rotation.z) * Math.min(1, dt * 5);
  }
}
