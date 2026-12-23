// Describes the ground to the rules at the start of a raid, as one line of text.
import { sight } from '../defence/sight.js';

const metres = (value) => value.toFixed(2);

/** How far a gun can see in each direction. */
const viewOf = (world, gun, range) =>
  sight(world, gun.x, gun.z, range, 1.6, gun.id)
    .map((distance) => distance.toFixed(1))
    .join('|');

/** `id,x,z,size` for everything that can be hit, with what it can see for the guns, joined by `;`. */
export function describeGround(world, modules = []) {
  const ranges = new Map(modules.filter((m) => m.kind === 'Turret').map((m) => [m.id, m.range])),
    buildings = [...world.items.values()].filter((item) => !item.build);
  return [
    ...buildings.map((item) => {
      const parts = [item.id, metres(item.x), metres(item.z), item.size];
      if (ranges.has(item.id)) parts.push(viewOf(world, item, ranges.get(item.id)));
      return parts.join();
    }),
    ...world.rampart
      .pieces()
      .map((section) => [section.id, metres(section.x), metres(section.z), section.size].join()),
  ].join(';');
}
