// The weapons of a drone the player flies: a gun and missiles. A ring on the ground shows where they come down.
import * as THREE from 'three';
import { jitter } from '../maths.js';
import { Gunfire } from '../raid/gunfire.js';

/** Metres in front of the drone where a shot lands. */
export const AHEAD = 17;
const FLIGHT_SECONDS = 0.55,
  BLAST = 4, // metres
  IN_REACH = 60, // metres from the middle of a base to shoot at it
  RELOAD = 0.9, // seconds
  GUN = { every: 0.13, muzzle: 0.45, wide: 1.6, hits: 0.22 }, // seconds, metres, metres, odds
  TRAIL = { life: 0.7, from: 0.25, to: 0.9, a: 0.6, c: [2.4, 1.6, 1] },
  FLASH = { life: 0.35, from: 2.5, to: 5, a: 1, c: [9, 5, 2] },
  DUST = { life: 2.6, from: 1, to: 5, a: 0.5 },
  RED = 0xff5a2a,
  BLUE = 0x6fd0ff; // over somebody who is no enemy

function makeRing() {
  const ring = new THREE.Mesh(
    new THREE.RingGeometry(BLAST - 0.35, BLAST, 48).rotateX(-Math.PI / 2),
    new THREE.MeshBasicMaterial({ color: RED, transparent: true, opacity: 0.85, depthTest: false }),
  );
  ring.renderOrder = 6;
  return ring;
}

export class Missiles {
  /** strike(target, hits, isMissile) asks the rules what a hit means. The target is null over open ground. */
  constructor(flight, strike) {
    this.flight = flight;
    this.strike = strike;
    this.ring = makeRing();
    this.ring.visible = false;
    flight.group.add(this.ring);
    this.gunfire = new Gunfire(flight.group, flight.world.puffs);
    this.flying = null;
    this.wait = 0;
    /** Somebody holds the trigger of the gun. */
    this.isShooting = false;
    this.untilShot = 0;
  }

  /** The fight below, if there is one near enough to shoot at. */
  get fight() {
    return this.near(this.flight.fights.filter((fight) => !fight.isOver));
  }

  /** The fight below, or the colony, or nothing. */
  get below() {
    return this.fight || this.near(this.flight.settlements);
  }

  near(places) {
    const { x, z } = this.flight;
    return places.find((place) => Math.hypot(place.x - x, place.z - z) < IN_REACH) || null;
  }

  get isArmed() {
    const { state, falling } = this.flight;
    return Boolean(state.armed) && !falling;
  }

  get canFire() {
    return this.isArmed && this.flight.state.missiles > 0 && !this.flying && this.wait <= 0;
  }

  /** Where a shot fired now would land. */
  target() {
    const { x, z, h, world } = this.flight,
      landX = x + Math.cos(h) * AHEAD,
      landZ = z + Math.sin(h) * AHEAD;
    return new THREE.Vector3(landX, world.ground.height(landX, landZ), landZ);
  }

  fire() {
    if (!this.canFire) return;
    const { x, y, z } = this.flight;
    this.flying = { from: new THREE.Vector3(x, y - 0.4, z), to: this.target(), time: 0 };
    this.wait = RELOAD;
  }

  step(dt) {
    this.wait -= dt;
    this.untilShot -= dt;
    this.ring.visible = this.isArmed;
    if (this.ring.visible) this.aim();
    if (this.isArmed && this.isShooting && this.untilShot <= 0) this.shoot();
    this.gunfire.step(dt);
    if (this.flying) this.advance(this.flying, dt);
  }

  aim() {
    this.ring.position.copy(this.target()).y += 0.4;
    const { below } = this,
      isFriendly = below && !this.fight && below.place.mood !== 'foe';
    this.ring.material.color.set(isFriendly ? BLUE : RED);
  }

  /** One round. It takes a few to hit anybody, and it never hits those you came to help. */
  shoot() {
    this.untilShot = GUN.every;
    const { x, y, z, h } = this.flight,
      { below } = this,
      to = this.target(),
      victim = Math.random() < GUN.hits ? below?.victimAt(to, BLAST) : null,
      end = victim || { x: to.x + jitter(GUN.wide), y: to.y, z: to.z + jitter(GUN.wide) },
      from = { x: x + Math.cos(h) * GUN.muzzle, y: y - 0.95, z: z + Math.sin(h) * GUN.muzzle, ours: true };
    this.gunfire.shoot(from, end, true);
    if (victim) this.strike(below, below.shootDown(victim), false);
  }

  advance(missile, dt) {
    missile.time += dt / FLIGHT_SECONDS;
    const { x, y, z } = missile.from.clone().lerp(missile.to, Math.min(1, missile.time));
    this.flight.world.puffs.add(x, y, z, 0, 0.2, 0, TRAIL);
    if (missile.time < 1) return;
    this.flying = null;
    this.land(missile);
  }

  land({ to }) {
    const { puffs } = this.flight.world,
      { below } = this,
      y = below?.surfaceAt?.(to) ?? to.y;
    puffs.add(to.x, y + 1, to.z, 0, 0, 0, FLASH);
    for (let i = 0; i < 22; i++)
      puffs.add(to.x, y + 0.4, to.z, jitter(9), 2 + Math.random() * 5, jitter(9), DUST);
    this.strike(below, below?.hitBy(to, BLAST) ?? { attackers: 0, defenders: 0, building: '' }, true);
  }
}
