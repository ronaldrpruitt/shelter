// What vehicles throw up: flame and dust under a hopper, a wake behind a rover.
import { FULL_TURN, jitter } from '../maths.js';

/** Two makes of hopper. The dust starts once it is `low` metres off the ground. */
export const OUR_HOPPER = {
  nozzle: { spread: 0.4, height: 0.9, power: 5 },
  flame: { life: 0.35, from: 1.1, to: 0.3, a: 0.9, c: [6, 3.2, 1.4] },
  low: 14,
  blast: { count: 4, speed: 7 },
  dust: { life: 2.2, from: 0.8, to: 4.6, a: 0.34 },
};
export const RAID_HOPPER = {
  nozzle: { spread: 1, height: 0.6, power: 4 },
  flame: { ...OUR_HOPPER.flame, from: 1 },
  low: 12,
  blast: { count: 3, speed: 6 },
  dust: { ...OUR_HOPPER.dust, life: 2, to: 4.4 },
};
const WAKE = { life: 2.2, from: 0.5, to: 3, a: 0.32 },
  WHEEL_DUST = { life: 1.9, from: 0.4, to: 2.6, a: 0.3 };
const WHEELS = [-0.8, 0.8]; // metres to either side

/** One frame of a hopper's engine. `height` is the ground. */
export function thrust(puffs, { x, y, z }, height, { nozzle, flame, low, blast, dust }) {
  for (let i = 0; i < 3; i++)
    puffs.add(
      x + jitter(nozzle.spread),
      y + nozzle.height,
      z + jitter(nozzle.spread),
      jitter(1.4),
      -9 - Math.random() * nozzle.power,
      jitter(1.4),
      flame,
    );
  const ground = height(x, z);
  if (y - ground >= low) return;
  for (let i = 0; i < blast.count; i++) {
    const angle = Math.random() * FULL_TURN,
      speed = 5 + Math.random() * blast.speed;
    puffs.add(
      x + Math.cos(angle),
      ground + 0.4,
      z + Math.sin(angle),
      Math.cos(angle) * speed,
      0.6 + Math.random(),
      Math.sin(angle) * speed,
      dust,
    );
  }
}

/** One frame of dust behind a raiders' rover that is heading [x, z]. */
export function wake(puffs, { x, y, z }, [headX, headZ]) {
  for (const side of WHEELS)
    puffs.add(
      x - headX * 1.6 - headZ * side,
      y + 0.2,
      z - headZ * 1.6 + headX * side,
      -headX + Math.random() - 0.5,
      0.5 + Math.random() * 0.7,
      -headZ + Math.random() - 0.5,
      WAKE,
    );
}

/** The same behind our own rover, on the road. `way` is 1 going out along `road` and -1 coming back. */
export function wheelDust(puffs, { x, y, z }, road, way) {
  for (const side of WHEELS)
    puffs.add(
      x - road.x * way * 1.3 - road.z * side,
      y + 0.15,
      z - road.z * way * 1.3 + road.x * side,
      -road.x * way * 0.8 + Math.random() - 0.3,
      0.5 + Math.random() * 0.6,
      -road.z * way * 0.8 + Math.random() - 0.5,
      WHEEL_DUST,
    );
}
