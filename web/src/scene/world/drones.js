// Drones sit on their pads until they are sent, then climb away over the hills.
import { spawn } from '../models/spawn.js';

const CLIMB_SECONDS = 6;

export class Drones {
  constructor(world) {
    this.world = world;
    /** By the id of its pad: { model, away }. `away` is 0 on the pad and 1 out of sight. */
    this.drones = new Map();
    /** How many are at home. Nobody has said yet while it is undefined. */
    this.home = undefined;
  }

  step(dt) {
    const pads = [...this.world.items.values()].filter((i) => i.kind === 'DronePad' && !i.build && i.ok),
      out = pads.length - (this.home ?? pads.length);
    this.removeStrays(pads);
    pads.forEach((pad, i) => {
      const drone = this.drones.get(pad.id) || this.add(pad, i < out ? 1 : 0);
      this.move(drone, pad, i < out ? 1 : 0, dt);
      // the player is flying the first one
      drone.model.visible = drone.away < 1 && !(this.world.flight && !i);
    });
  }

  removeStrays(pads) {
    for (const [id, { model }] of this.drones) {
      if (pads.some((pad) => pad.id === id)) continue;
      this.world.base.remove(model);
      this.drones.delete(id);
    }
  }

  add(pad, away) {
    const drone = { model: spawn('Drone'), away };
    drone.model.position.set(pad.x, 0.2, pad.z);
    this.world.base.add(drone.model);
    this.drones.set(pad.id, drone);
    return drone;
  }

  move(drone, pad, wanted, dt) {
    if (drone.away === wanted) return;
    const step = dt / CLIMB_SECONDS;
    drone.away = wanted ? Math.min(1, drone.away + step) : Math.max(0, drone.away - step);
    const far = drone.away * drone.away,
      up = Math.min(1, drone.away * 4);
    drone.model.position.set(pad.x + far * 70, 0.2 + up * 5 + far * 30, pad.z - far * 60);
    drone.model.rotation.set(0, this.world.clock * 0.2, -Math.min(0.25, drone.away));
    this.world.shadowsDirty = true;
  }
}
