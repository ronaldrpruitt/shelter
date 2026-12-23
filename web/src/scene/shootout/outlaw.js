// One outlaw in a shootout: behind a rock, out to the side to shoot, and back again.
import { Astronaut } from '../crew.js';
import { jitter, randomBetween, randomItem } from '../maths.js';

const SIZE = 1.3,
  HEALTH = 4,
  GUN_SIZE = 1.15, // big enough to read from across the camp
  STEP_OUT = 0.5, // metres past the side of the rock
  BEHIND = 0.95,
  RUN = 3.6,
  HEAD = 1.12, // metres up
  CHEST = 0.72,
  HEAD_RADIUS = 0.2,
  BODY_RADIUS = 0.36,
  HEAD_DAMAGE = 2.5,
  LYING = 1.5;

export class Outlaw {
  /** skill: 0 to 4. heading: which way the player is looking. */
  constructor(fight, skill) {
    this.fight = fight;
    this.skill = skill;
    this.health = HEALTH;
    this.figure = new Astronaut(SIZE, true);
    this.figure.gun.scale.setScalar(GUN_SIZE);
    fight.group.add(this.figure);
    this.state = 'hide';
    this.takeCover();
    [this.x, this.z] = this.to;
    this.wait = randomBetween(0.6, 2.6);
  }

  takeCover() {
    const free = this.fight.cover.filter((rock) => !rock.taken);
    if (this.rock && (!free.length || Math.random() > 0.35)) return this.goBehind();
    const rock = randomItem(free);
    if (this.rock) this.rock.taken = null;
    rock.taken = this;
    this.rock = rock;
    return this.goBehind();
  }

  goBehind() {
    this.to = this.besideRock(0, BEHIND);
  }

  besideRock(right, ahead) {
    const { heading } = this.fight.stand,
      cos = Math.cos(heading),
      sin = Math.sin(heading);
    return [this.rock.x + cos * ahead - sin * right, this.rock.z + sin * ahead + cos * right];
  }

  get isDown() {
    return this.health <= 0;
  }

  /** Where a shot has to go, and how close to that is close enough. */
  get targets() {
    const y = this.figure.position.y;
    return [
      { x: this.x, y: y + HEAD, z: this.z, radius: HEAD_RADIUS, damage: HEAD_DAMAGE },
      { x: this.x, y: y + CHEST, z: this.z, radius: BODY_RADIUS, damage: 1 },
    ];
  }

  hurt(damage) {
    this.health -= damage;
    if (this.isDown) {
      this.rock.taken = null;
      this.fallSide = Math.random() < 0.5 ? -1 : 1;
    } else if (this.state === 'aim') this.wait += 0.35; // a hit throws off the aim
  }

  step(dt) {
    if (this.isDown) {
      const { rotation, position } = this.figure;
      rotation.x += (this.fallSide * LYING - rotation.x) * Math.min(1, dt * 6);
      position.y = this.fight.height(this.x, this.z) + 0.12;
      return;
    }
    const isMoving = this.move(dt);
    if (!isMoving) this.decide(dt);
    this.figure.position.set(this.x, this.fight.height(this.x, this.z), this.z);
    this.figure.act(isMoving ? 'walk' : 'aim', dt, isMoving ? RUN : 0);
  }

  move(dt) {
    const dx = this.to[0] - this.x,
      dz = this.to[1] - this.z,
      left = Math.hypot(dx, dz);
    if (left < 0.08) return false;
    const step = Math.min(left, RUN * dt);
    this.x += (dx / left) * step;
    this.z += (dz / left) * step;
    this.figure.rotation.y = Math.atan2(-dz, dx);
    return true;
  }

  decide(dt) {
    const { x, z } = this.fight.at;
    this.figure.rotation.y = Math.atan2(-(z - this.z), x - this.x);
    this.wait -= dt;
    if (this.wait > 0) return;
    if (this.state === 'hide') this.comeOut();
    else if (this.state === 'aim') this.shoot();
  }

  comeOut() {
    const open = this.openSpots();
    if (!open.length) {
      // nothing to shoot at from here
      this.takeCover();
      this.wait = 0.2;
      return;
    }
    this.to = randomItem(open);
    this.state = 'aim';
    this.wait = 1.05 - this.skill * 0.11;
    this.shots = 1 + Math.floor(Math.random() * (1 + this.skill * 0.6));
  }

  /** Beside the rock, on whichever sides have a clear view of the player. */
  openSpots() {
    return [-1, 1]
      .map((side) => this.besideRock(side * (this.rock.radius + STEP_OUT), 0.3 + jitter(0.4)))
      .filter(([x, z]) => this.fight.canSee({ x, z }));
  }

  shoot() {
    this.fight.shotAt(this);
    this.shots--;
    if (this.shots > 0) {
      this.wait = 0.32;
      return;
    }
    this.state = 'hide';
    this.wait = randomBetween(1, 2.8);
    this.takeCover();
  }
}
