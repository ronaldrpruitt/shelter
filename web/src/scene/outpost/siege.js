// A friend's base while somebody attacks it, seen from a drone.
import { Visit } from '../outpost.js';
import { HopperDrop } from './drop.js';
import { Firefight } from './firefight.js';
import { colonyPlan } from './plans.js';

const MIDDLE = 7, // metres from the defenders to the middle of the fight
  ROAM = 25, // and how far beyond them the view may wander
  BEHIND = 0.05;

export class Siege extends Visit {
  constructor(world, { at, buildings, ...fight }) {
    super(world, at, colonyPlan(buildings), 0);
    this.from = fight.from;
    const { x, z } = this,
      pieces = this.taken.map(([dx, dz]) => ({ x: x + dx, z: z + dz }));
    this.fight = new Firefight(world, this.group, { x, z, pieces, ...fight });
    this.drop = fight.guards.length ? new HopperDrop(world, this.group, this.fight, fight) : null;
    this.roam = this.fight.line + ROAM;
    this.lookAlongTheLine();
  }

  /** Along the line, so that both sides fit on a phone, with the hopper coming down at the far end. */
  lookAlongTheLine() {
    const { goal } = this.world,
      [outX, outZ] = [Math.cos(this.from), Math.sin(this.from)],
      [toX, toZ] = [outZ - outX * BEHIND, -outX - outZ * BEHIND], // from the fight to the drone
      far = this.fight.line + MIDDLE,
      isUpright = this.world.camera.aspect < 1,
      nearer = isUpright ? 3 : -4;
    goal.t.x = this.x + outX * far + toX * nearer;
    goal.t.z = this.z + outZ * far + toZ * nearer;
    goal.az = Math.atan2(toX, toZ);
    goal.polar = 1.05;
    goal.d = isUpright ? 56 : 40;
  }

  step(dt) {
    this.fight.step(dt);
    this.drop?.step(dt);
    this.world.shadowsDirty = true;
  }
}
