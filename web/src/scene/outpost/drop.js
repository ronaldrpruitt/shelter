// Our hopper coming down beside a fight, and whoever is on board climbing out to join it.
import { Astronaut } from '../crew.js';
import { Humanoid } from '../crew/humanoid.js';
import { spawn } from '../models/spawn.js';
import { OUR_HOPPER, thrust } from '../world/exhaust.js';

const FALL_SECONDS = 6.5,
  FROM = 75, // metres up
  DRIFT = 26, // metres it comes in from the side
  ASIDE = 19,
  BEFORE = 4,
  FIRST_OUT = 0.9, // seconds after it stands
  APART = 0.8,
  RAMP = 2.6;

export class HopperDrop {
  /** `isThere`: it landed before you came to look. */
  constructor(world, group, fight, { guards, isThere }) {
    Object.assign(this, { world, group, fight });
    const { from, x, z } = fight,
      out = fight.line + BEFORE;
    this.waiting = [...guards];
    this.side = [-Math.sin(from), Math.cos(from)];
    this.x = x + Math.cos(from) * out + this.side[0] * ASIDE;
    this.z = z + Math.sin(from) * out + this.side[1] * ASIDE;
    this.model = spawn('Hopper');
    this.model.rotation.y = -from;
    group.add(this.model);
    this.left = isThere ? 0 : FALL_SECONDS;
    this.untilNext = FIRST_OUT;
    if (isThere) while (this.waiting.length) this.letOut(this.waiting.shift());
    this.place();
  }

  place() {
    const share = this.left / FALL_SECONDS,
      { height } = this.world.ground,
      drift = DRIFT * share * share,
      x = this.x + this.side[0] * drift,
      z = this.z + this.side[1] * drift;
    this.model.position.set(x, height(this.x, this.z) + 0.22 + FROM * share ** 2.2, z);
    this.model.rotation.z = share * 0.12;
  }

  step(dt) {
    if (this.left > 0) {
      this.left = Math.max(0, this.left - dt);
      this.place();
      thrust(this.world.puffs, this.model.position, this.world.ground.height, OUR_HOPPER);
      return;
    }
    if (!this.waiting.length) return;
    this.untilNext -= dt;
    if (this.untilNext > 0) return;
    this.untilNext = APART;
    this.letOut(this.waiting.shift());
  }

  letOut(member) {
    const figure = member.humanoid ? new Humanoid(member) : new Astronaut();
    this.fight.join(figure, this.x - this.side[0] * RAMP, this.z - this.side[1] * RAMP);
  }
}
