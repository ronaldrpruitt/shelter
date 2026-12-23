// The one stall that lands with you, beside the front door. The robot bay adds the others.
import { spawn } from '../models/spawn.js';
import { stallsOf } from '../models/robotStations.js';

const MODEL = 'RobotDock';
/** On ground the plan of the base keeps clear; the others are for when a gun stands there. */
const SPOTS = [
  { x: 2.5, z: 9.5 },
  { x: -1.6, z: 10.4 },
  { x: 2.5, z: 11.6 },
];
/** Metres from its middle that have to be clear. */
export const SHELTER_ROOM = 1.7;

export class RobotShelter {
  constructor(world) {
    this.world = world;
    this.model = spawn(MODEL);
    this.spot = SPOTS[0];
  }

  /** Puts it beside the dome, clear of everything in `list`. */
  place(list) {
    const isClear = (spot) =>
      list.every(({ x, z, size }) => Math.hypot(x - spot.x, z - spot.z) > size + SHELTER_ROOM);
    this.spot = SPOTS.find(isClear) || SPOTS[0];
    const { x, z } = this.spot;
    this.model.position.set(x, this.world.ground.height(x, z), z);
  }

  get stalls() {
    return stallsOf(MODEL, this.model.matrixWorld);
  }

  /** What people have to walk round, and the floor they step up onto. */
  get obstacle() {
    return { model: MODEL, matrix: this.model.matrixWorld };
  }
}
