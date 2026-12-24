// A gunfight through somebody's own eyes. How good they are and what they carry decides how steady it is and how
// hard it hits. The rules only hear how it ended.
import * as THREE from 'three';
import { buildCamp, EYE, findStand } from './shootout/camp.js';
import { Feet } from './shootout/feet.js';
import { Hands } from './shootout/hands.js';
import { ELBOW_ROOM, Outlaw } from './shootout/outlaw.js';
import { Paths } from './shootout/paths.js';
import { statsOf } from './shootout/stats.js';
import { Tracers } from './shootout/tracers.js';
import { air } from './air.js';
import { Astronaut } from './crew.js';
import { Humanoid } from './crew/humanoid.js';
import { REACH } from './map/places.js';
import { angleBetween, clamp, jitter } from './maths.js';

const DUSK = 0.88, // how much of the day is gone
  FIELD_OF_VIEW = 52,
  NEAR = 0.06,
  UP = 0.45,
  DOWN = -0.5,
  DUCK_HEIGHT = 0.42,
  MOST_AT_ONCE = 4,
  LONGEST_SHOT = 60,
  NEARLY = 0.075, // radians: this close to somebody the aim slows down
  END_SECONDS = 2.6; // long enough to see the last one fall
const COMBAT = 3; // which of somebody's skills
const MATE_SPOTS = [
  [1.6, -3.4],
  [2.2, 3.5],
  [0.6, -5.4],
];

export class Shootout {
  /** gang: { x, y, men, skill }. shooter and mates: the rules' records. on: hit(), over(won, down). */
  constructor(world, { gang, shooter, mates }, on) {
    Object.assign(this, { world, on, shooter });
    this.height = (x, z) => world.ground.height(x, z);
    this.group = new THREE.Group();
    /** Low sun and long shadows. */
    this.hour = 0.61;
    world.time = this.hour;
    world.daylight.placeSun(false, false, DUSK);
    this.stand = findStand(this.height, gang.x * REACH, -gang.y * REACH, air.uSunDir.value);
    const { cover, low, scenery } = buildCamp(this.group, this.height, this.stand);
    this.cover = cover;
    this.rocks = [...cover, ...low];
    this.solids = [...this.rocks, ...scenery];
    this.paths = new Paths(this.solids, ELBOW_ROOM);
    /** Where the player is now. `stand` stays where it all began. */
    this.feet = new Feet(this.stand, this.rocks);
    this.tracers = new Tracers(this.group, world.puffs);
    this.gun = statsOf(shooter);
    this.level = shooter.levels[COMBAT];
    this.most = this.health = 5 + (shooter.armour || 0) * 2;
    this.ammo = this.gun.magazine;
    this.skill = gang.skill;
    this.left = gang.men;
    this.down = 0;
    this.outlaws = [];
    this.untilNext = 0;
    this.untilShot = 0;
    this.reloading = 0;
    this.time = 0;
    this.look = { yaw: this.stand.heading, pitch: -0.04 };
    /** Turned since the last frame, in radians. */
    this.input = { yaw: 0, pitch: 0 };
    this.climb = 0; // how far the gun has kicked up
    this.eye = EYE;
    this.isDucked = false;
    this.isFiring = false;
    this.mates = mates.slice(0, MATE_SPOTS.length).map((mate, i) => this.addMate(mate, i));
    this.hands = new Hands(this.group, shooter, world.renderer);
    this.takeView();
  }

  get at() {
    return this.feet;
  }

  takeView() {
    const { world } = this,
      { camera } = world;
    this.usual = { fov: camera.fov, near: camera.near };
    camera.fov = FIELD_OF_VIEW;
    camera.near = NEAR;
    world.controls.enabled = false;
    world.goal = null;
    world.flight = this;
    world.scene.add(this.group);
    world.shiftLens(true);
    this.poseCamera();
  }

  addMate(mate, i) {
    const figure = mate.humanoid ? new Humanoid(mate) : new Astronaut(1.3),
      [ahead, right] = MATE_SPOTS[i],
      { heading } = this.stand,
      x = this.stand.x + Math.cos(heading) * ahead - Math.sin(heading) * right,
      z = this.stand.z + Math.sin(heading) * ahead + Math.cos(heading) * right;
    figure.carry(mate.gun);
    figure.scale.setScalar(1.3);
    figure.position.set(x, this.height(x, z), z);
    this.group.add(figure);
    return { figure, x, z, wait: 1 + i * 0.7 };
  }

  // ------------------------------------------------------------ aiming ---
  /** Turns the head. Close to somebody it turns slower, so a thumb can stay on them. */
  turn(yaw, pitch) {
    const slow = this.nearestAngle() < NEARLY ? 0.5 : 1;
    this.input.yaw += yaw * slow;
    this.input.pitch += pitch * slow;
  }

  nearestAngle() {
    const seen = this.standing().map((outlaw) => this.angleTo(outlaw.targets[1]));
    return Math.min(9, ...seen);
  }

  standing() {
    return this.outlaws.filter((outlaw) => !outlaw.isDown);
  }

  angleTo({ x, y, z }) {
    return this.direction(0).angleTo(new THREE.Vector3(x, y, z).sub(this.world.camera.position));
  }

  /** Where the gun points, up to `spread` radians off. */
  direction(spread) {
    const yaw = this.aim.yaw + jitter(spread),
      pitch = this.aim.pitch + jitter(spread);
    return new THREE.Vector3(
      Math.cos(yaw) * Math.cos(pitch),
      Math.sin(pitch),
      Math.sin(yaw) * Math.cos(pitch),
    );
  }

  /** The better they are, the less the gun wanders. */
  get aim() {
    const wander = 0.011 * (1 - this.level / 6),
      { time } = this;
    return {
      yaw: this.look.yaw + Math.sin(time * 1.3) * wander + Math.sin(time * 3.1) * wander * 0.3,
      pitch: this.look.pitch + this.climb + Math.cos(time * 1.7) * wander,
    };
  }

  // ------------------------------------------------------- every frame ---
  step(dt) {
    if (this.isOver) return;
    this.time += dt;
    this.lookAround(dt);
    this.feet.step(dt, this.look.yaw, this.isDucked);
    this.poseCamera();
    this.hands.step(dt, this.world.camera, {
      turn: this.turned.yaw,
      tilt: this.turned.pitch,
      isDucked: this.isDucked,
      reload: this.reloading > 0 && !this.gun.cools ? 1 - this.reloading / this.gun.reload : 0,
      ammo: Math.floor(this.ammo),
    });
    this.sendOutlaws(dt);
    for (const outlaw of this.outlaws) outlaw.step(dt);
    for (const mate of this.mates) this.stepMate(mate, dt);
    if (!this.ending) this.useGun(dt);
    this.tracers.step(dt);
    this.driftDust();
    this.world.shadowsDirty = true;
    this.finish(dt);
  }

  lookAround(dt) {
    const { look, input } = this;
    this.turned = { yaw: input.yaw, pitch: input.pitch };
    look.yaw += input.yaw;
    look.pitch = clamp(look.pitch + input.pitch, DOWN, UP);
    input.yaw = input.pitch = 0;
    this.climb *= Math.exp(-dt * 7);
    this.eye += ((this.isDucked ? DUCK_HEIGHT : EYE) - this.eye) * Math.min(1, dt * 12);
  }

  poseCamera() {
    const { camera, controls } = this.world,
      { x, z, bob } = this.feet,
      { yaw, pitch } = this.aim;
    camera.up.set(0, 1, 0);
    camera.position.set(x, this.height(x, z) + this.eye + bob, z);
    controls.target.set(x + Math.cos(this.stand.heading) * 9, 0, z + Math.sin(this.stand.heading) * 9);
    camera.lookAt(
      x + Math.cos(yaw) * Math.cos(pitch),
      camera.position.y + Math.sin(pitch),
      z + Math.sin(yaw) * Math.cos(pitch),
    );
    camera.rotateZ(jitter(this.shake || 0));
    this.shake *= 0.7;
    camera.updateMatrixWorld();
  }

  sendOutlaws(dt) {
    this.untilNext -= dt;
    if (!this.left || this.untilNext > 0 || this.standing().length >= MOST_AT_ONCE) return;
    this.untilNext = 0.6;
    this.left--;
    this.outlaws.push(new Outlaw(this, this.skill));
  }

  /** The rest of the team keeps some of them busy, and now and then hits one. */
  stepMate(mate, dt) {
    const foes = this.standing().filter((outlaw) => outlaw.state === 'aim');
    mate.wait -= dt;
    const [foe] = foes;
    if (foe) mate.figure.rotation.y = Math.atan2(-(foe.z - mate.z), foe.x - mate.x);
    mate.figure.act('aim', dt, 0);
    if (!foe || mate.wait > 0) return;
    mate.wait = 1.1 + Math.random() * 1.6;
    const isHit = Math.random() < 0.16,
      from = mate.figure.position.clone().setY(mate.figure.position.y + 0.75),
      { x, y, z } = foe.targets[1],
      to = new THREE.Vector3(x + (isHit ? 0 : jitter(2)), y + (isHit ? 0 : jitter(0.8)), z);
    this.tracers.shoot(from, to, { isOurs: true, isHit });
    if (isHit) this.strike(foe, 1, { direction: to.sub(from).normalize() });
  }

  // ------------------------------------------------------------ shooting ---
  duck(isDucked) {
    this.isDucked = isDucked;
  }

  reload() {
    const { magazine, reload, cools } = this.gun;
    if (this.reloading > 0 || this.ammo >= magazine || (cools && this.ammo >= 1)) return;
    this.reloading = reload;
  }

  useGun(dt) {
    this.untilShot -= dt;
    if (this.reloading > 0) {
      this.reloading -= dt;
      if (this.reloading <= 0) this.ammo = this.gun.magazine;
      return;
    }
    if (!this.isFiring || this.isDucked || this.untilShot > 0) {
      this.coolDown(dt);
      return;
    }
    this.untilShot = this.gun.pause;
    this.fire();
    this.ammo--;
    if (this.ammo < 1) this.reload();
  }

  /** An energy gun fills itself while it rests. */
  coolDown(dt) {
    const { cools, magazine } = this.gun;
    if (cools && !this.isFiring) this.ammo = Math.min(magazine, this.ammo + cools * dt);
  }

  fire() {
    const { pellets = 1 } = this.gun,
      before = this.down;
    let hasHit = false;
    for (let i = 0; i < pellets; i++) hasHit = this.fireOne() || hasHit;
    this.kickBack();
    if (hasHit) this.on.hit(this.down > before);
  }

  /** Answers whether it hit somebody. */
  fireOne() {
    const { spread = 0, steady = 1, damage } = this.gun,
      from = this.world.camera.position,
      direction = this.direction(0.012 * (1 - this.level / 7) * steady + spread),
      hit = this.firstHit(from, direction),
      reach = hit?.distance ?? this.groundAlong(from, direction),
      end = direction.clone().multiplyScalar(reach).add(from);
    this.tracers.shoot(this.hands.muzzle(new THREE.Vector3()), end, {
      isOurs: true,
      isHit: Boolean(hit),
      isMine: true,
    });
    if (hit) this.strike(hit.outlaw, damage * hit.damage, { direction, isHead: hit.damage > 1 });
    return Boolean(hit);
  }

  /** The gun jumps and the view with it. Somebody trained holds it down. */
  kickBack() {
    const { damage, pellets = 1 } = this.gun,
      strength = (0.8 + Math.min(5, damage * pellets) * 0.25) * (1.2 - this.level * 0.09);
    this.hands.fire(strength);
    this.climb += 0.017 * strength;
    this.input.yaw += jitter(0.012) * strength;
    this.shake = 0.004 * strength;
  }

  strike(outlaw, damage, { direction, isHead = false }) {
    if (outlaw.isDown) return; // the rest of the same shot
    outlaw.hurt(damage, direction, isHead);
    if (outlaw.isDown) this.down++;
  }

  /** The first outlaw a shot meets, unless there is a rock in between. */
  firstHit(from, direction) {
    let best = null;
    const toTarget = new THREE.Vector3();
    for (const outlaw of this.standing()) {
      for (const target of outlaw.targets) {
        toTarget.set(target.x, target.y, target.z).sub(from);
        const distance = toTarget.dot(direction),
          aside = Math.sqrt(Math.max(0, toTarget.lengthSq() - distance * distance));
        if (
          aside > target.radius ||
          distance < 0 ||
          distance > (best?.distance ?? this.gun.reach ?? LONGEST_SHOT)
        )
          continue;
        best = { outlaw, distance, damage: target.damage };
      }
    }
    return best && this.isBlocked(from, best.outlaw.targets[1]) ? null : best;
  }

  /** Whether a rock stands between two points. */
  isBlocked(from, to) {
    const dx = to.x - from.x,
      dz = to.z - from.z,
      long = Math.hypot(dx, dz);
    return this.rocks.some(({ x, z, radius, top }) => {
      const along = ((x - from.x) * dx + (z - from.z) * dz) / long,
        aside = Math.abs((x - from.x) * dz - (z - from.z) * dx) / long;
      return along > 0.5 && along < long && aside < radius && from.y + ((to.y - from.y) * along) / long < top;
    });
  }

  /** From the player's eyes, standing up unless told otherwise. */
  canSee({ x, z, targets }, eyeHeight = EYE) {
    const { at } = this,
      eyes = { x: at.x, y: this.height(at.x, at.z) + eyeHeight, z: at.z };
    return !this.isBlocked(eyes, targets?.[1] ?? { x, y: this.height(x, z) + 0.72, z });
  }

  groundAlong(from, direction) {
    for (let far = 2; far < LONGEST_SHOT; far += 0.5) {
      const y = from.y + direction.y * far;
      if (y < this.height(from.x + direction.x * far, from.z + direction.z * far)) return far;
    }
    return LONGEST_SHOT;
  }

  /** An outlaw shoots at the player. Nothing gets through a rock, and somebody running is harder to hit. */
  shotAt(outlaw) {
    const isHit =
        !this.ending &&
        this.canSee(outlaw, this.eye) &&
        Math.random() < (0.26 + this.skill * 0.07) * (this.isDucked || this.feet.isRunning ? 0.55 : 1),
      { camera } = this.world,
      [, chest] = outlaw.targets,
      from = new THREE.Vector3(chest.x, chest.y, chest.z),
      to = camera.position.clone();
    to.x += jitter(isHit ? 0.3 : 1.8);
    to.y += isHit ? -0.2 : 0.25 + Math.random() * 0.5;
    to.z += jitter(isHit ? 0.3 : 1.8);
    this.tracers.shoot(from, to, { isOurs: false, isHit: false });
    if (!isHit) return;
    this.health--;
    this.climb += 0.03;
    this.on.hurt(angleBetween(this.look.yaw, Math.atan2(chest.z - to.z, chest.x - to.x)));
  }

  // ---------------------------------------------------------- how it ends ---
  finish(dt) {
    this.on.tick(this);
    const hasWon = !this.left && !this.standing().length;
    if (!hasWon && this.health > 0) return;
    this.ending = (this.ending || 0) + dt;
    if (this.ending < END_SECONDS) return;
    this.isOver = true;
    this.on.over(this.health > 0, this.down);
  }

  driftDust() {
    if (Math.random() > 0.12) return;
    const { x, z, heading } = this.stand,
      far = 4 + Math.random() * 14,
      aside = jitter(14),
      px = x + Math.cos(heading) * far - Math.sin(heading) * aside,
      pz = z + Math.sin(heading) * far + Math.cos(heading) * aside;
    this.world.puffs.add(px, this.height(px, pz) + 0.3, pz, 1.1, 0.12, 0.4, {
      life: 5,
      from: 0.8,
      to: 3.6,
      a: 0.1,
    });
  }

  /** Gives the camera back. Safe to call twice. */
  end() {
    const { world } = this;
    if (world.flight !== this) return;
    this.isOver = true;
    world.scene.remove(this.group);
    world.flight = null;
    Object.assign(world.camera, this.usual);
    world.controls.enabled = true;
    world.shiftLens(true);
    world.home(true);
  }
}
