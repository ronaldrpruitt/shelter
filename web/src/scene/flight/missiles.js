// Missiles of a drone the player flies: a ring on the ground shows where one would come down.
import * as THREE from 'three';
import { jitter } from '../maths.js';

/** Metres in front of the drone where one lands. */
export const AHEAD = 17;
const FLIGHT_SECONDS = 0.55,
  BLAST = 4, // metres
  IN_REACH = 60, // metres from the middle of a base under attack
  RELOAD = 0.9, // seconds
  TRAIL = { life: 0.7, from: 0.25, to: 0.9, a: 0.6, c: [2.4, 1.6, 1] },
  FLASH = { life: 0.35, from: 2.5, to: 5, a: 1, c: [9, 5, 2] },
  DUST = { life: 2.6, from: 1, to: 5, a: 0.5 };

function makeRing() {
  const ring = new THREE.Mesh(
    new THREE.RingGeometry(BLAST - 0.35, BLAST, 48).rotateX(-Math.PI / 2),
    new THREE.MeshBasicMaterial({ color: 0xff5a2a, transparent: true, opacity: 0.85, depthTest: false }),
  );
  ring.renderOrder = 6;
  return ring;
}

export class Missiles {
  /** strike(id, attackers, defenders, building) asks the rules what a hit means. */
  constructor(flight, strike) {
    this.flight = flight;
    this.strike = strike;
    this.ring = makeRing();
    this.ring.visible = false;
    flight.group.add(this.ring);
    this.flying = null;
    this.wait = 0;
  }

  /** The fight below, if there is one near enough to shoot at. */
  get fight() {
    const { fights, x, z } = this.flight;
    return fights.find((fight) => !fight.isOver && Math.hypot(fight.x - x, fight.z - z) < IN_REACH);
  }

  get canFire() {
    const { state, falling } = this.flight;
    return !falling && state.missiles > 0 && !this.flying && this.wait <= 0 && Boolean(this.fight);
  }

  /** Where one fired now would land. */
  target() {
    const { x, z, h, world } = this.flight,
      landX = x + Math.cos(h) * AHEAD,
      landZ = z + Math.sin(h) * AHEAD;
    return new THREE.Vector3(landX, world.ground.height(landX, landZ), landZ);
  }

  fire() {
    if (!this.canFire) return;
    const { x, y, z } = this.flight;
    this.flying = { from: new THREE.Vector3(x, y - 0.4, z), to: this.target(), time: 0, fight: this.fight };
    this.wait = RELOAD;
  }

  step(dt) {
    this.wait -= dt;
    this.ring.visible = this.flight.state.missiles > 0 && Boolean(this.fight);
    if (this.ring.visible) this.ring.position.copy(this.target()).y += 0.4;
    if (this.flying) this.advance(this.flying, dt);
  }

  advance(missile, dt) {
    missile.time += dt / FLIGHT_SECONDS;
    const { x, y, z } = missile.from.clone().lerp(missile.to, Math.min(1, missile.time));
    this.flight.world.puffs.add(x, y, z, 0, 0.2, 0, TRAIL);
    if (missile.time < 1) return;
    this.flying = null;
    this.land(missile);
  }

  land({ to, fight }) {
    const { puffs } = this.flight.world;
    puffs.add(to.x, to.y + 1, to.z, 0, 0, 0, FLASH);
    for (let i = 0; i < 22; i++)
      puffs.add(to.x, to.y + 0.4, to.z, jitter(9), 2 + Math.random() * 5, jitter(9), DUST);
    const { attackers, defenders, building } = fight.hitBy(to, BLAST);
    this.strike(fight, attackers, defenders, building);
  }
}
