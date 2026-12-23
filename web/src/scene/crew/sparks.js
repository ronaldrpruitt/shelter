// The small signs of somebody at work: sparks from a torch, dust off a panel.
import { jitter } from '../maths.js';

const SPARK = { life: 0.28, from: 0.07, to: 0.02, a: 1, c: [9, 5.5, 2.4] },
  CHARGE = { life: 0.7, from: 0.05, to: 0.02, a: 0.9, c: [0.6, 3, 6] },
  DUST = { life: 1.1, from: 0.1, to: 0.5, a: 0.22 };

export function drawWork(world, person, action) {
  // a torch is on for a while, then off for a while
  if (action === 'weld' && Math.sin(world.clock * 1.9 + person.x) > -0.3) weld(world.puffs, person);
  else if (action === 'wipe' && Math.random() < 0.12) wipe(world.puffs, person);
  else if (action === 'repair' && Math.sin(world.clock * 1.9 + person.x) > -0.3) weld(world.puffs, person);
  else if (action === 'charge' && Math.random() < 0.15) charge(world.puffs, person);
}

function charge(puffs, { x, y, z }) {
  puffs.add(x + jitter(0.5), y + 0.2, z + jitter(0.5), 0, 0.9, 0, CHARGE);
}

function weld(puffs, { x, y, z, heading }) {
  if (Math.random() >= 0.7) return;
  puffs.add(
    x + Math.cos(heading) * 0.42,
    y + 0.34,
    z - Math.sin(heading) * 0.42,
    jitter(1.8),
    0.5 + Math.random() * 1.4,
    jitter(1.8),
    SPARK,
  );
}

function wipe(puffs, { x, y, z, heading }) {
  puffs.add(x + Math.cos(heading) * 0.5, y + 0.8, z - Math.sin(heading) * 0.5, jitter(0.4), 0.1, 0.3, DUST);
}
