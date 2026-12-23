// A ship full of settlers from Earth, coming down slowly on its engines beyond the hills.
import { jitter } from '../maths.js';
import { spawn } from '../models/spawn.js';

const SECONDS = 9,
  AWAY = 78, // metres from the middle of the base
  FROM = 60, // metres up
  SIZE = 2.6,
  FLAME = { life: 0.5, from: 1.6, to: 0.5, a: 0.9, c: [7, 4.6, 2.6] },
  DUST = { life: 3.5, from: 2, to: 9, a: 0.3 };

export class Arrival {
  constructor(world) {
    this.world = world;
    this.ship = null;
  }

  begin() {
    if (this.ship) this.world.scene.remove(this.ship.model);
    const { camera, controls } = this.world,
      ahead = Math.atan2(controls.target.z - camera.position.z, controls.target.x - camera.position.x),
      angle = ahead + jitter(0.16), // where the player is looking, whatever the shape of the screen
      model = spawn('Hopper');
    model.scale.setScalar(SIZE);
    this.ship = { model, progress: 0, x: Math.cos(angle) * AWAY, z: Math.sin(angle) * AWAY };
    this.world.scene.add(model);
  }

  step(dt) {
    const { ship, world } = this;
    if (!ship) return;
    ship.progress += dt / SECONDS;
    const left = 1 - Math.min(1, ship.progress),
      ground = world.ground.height(ship.x, ship.z),
      y = ground + FROM * left * left; // slower and slower
    ship.model.position.set(ship.x - 8 * left, y, ship.z);
    world.shadowsDirty = true;
    if (left > 0) this.burn(ship.model.position, y - ground);
    // it stays a while, then it has moved on to where it will build
    else if (ship.progress > 1.6 && !world.map.on) this.leave();
  }

  burn({ x, y, z }, height) {
    const { puffs } = this.world;
    for (let i = 0; i < 2; i++) puffs.add(x + jitter(1.2), y - 0.4, z + jitter(1.2), 0, -9, 0, FLAME);
    if (height < 14)
      puffs.add(x + jitter(4), y - height + 0.6, z + jitter(4), jitter(12), 1, jitter(12), DUST);
  }

  leave() {
    this.world.scene.remove(this.ship.model);
    this.ship = null;
  }
}
