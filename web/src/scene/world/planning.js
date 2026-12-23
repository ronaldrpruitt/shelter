// Choosing a place for a building: the model in the player's hand, and the ground that guns cover.
import { mats } from '../models/materials.js';
import { modelNameOf } from '../models/registry.js';
import { spawn } from '../models/spawn.js';
import { headingAt, sizeOf } from './layout.js';

const isMast = (kind) => kind === 'Watchtower';

export class Planning {
  constructor(world) {
    this.world = world;
  }

  /** Picks up a building, or puts it away when `kind` is null. */
  hold(kind, range, tier) {
    const { world } = this;
    if (world.ghost) world.scene.remove(world.ghost.group);
    world.ghost = null;
    world.gestures.letGo();
    if (!kind) return;
    const group = spawn(modelNameOf({ kind, tier: tier || 1 }));
    world.scene.add(group);
    world.ghost = { kind, range, group, x: 0, z: 0, ok: true };
  }

  /** `slot` is what to remember in the save, or null where it cannot go. */
  move(x, z, slot) {
    const { ghost, ground, marks } = this.world,
      { group, kind } = ghost,
      ok = slot != null;
    Object.assign(ghost, { x, z, slot, ok });
    group.position.set(x, Math.max(0, ground.height(x, z)), z);
    group.rotation.y = headingAt(kind, x, z);
    group.solid.material = ok ? mats.live : mats.dead;
    marks.outline(x, z, sizeOf(kind), ok);
    this.world.shadowsDirty = true;
  }

  /** Shows what a building being looked at covers, or the one being placed. */
  showCoverage(state, id) {
    const { ghost, cover } = this.world,
      area = ghost ? this.ghostArea(ghost) : this.buildingArea(state, id);
    cover.show(area ? [area] : []);
  }

  ghostArea({ x, z, ok, kind, range }) {
    if (!range) return null;
    const key = `ghost:${x.toFixed(2)}:${z.toFixed(2)}:${ok}`;
    return { key, x, z, range, mast: isMast(kind), tone: ok ? null : 'bad' };
  }

  buildingArea(state, id) {
    const building = state?.modules.find((m) => m.id === id && m.range),
      item = building && this.world.items.get(id);
    if (!item) return null;
    const { range, kind } = building;
    return {
      key: `${id}:${range}:${this.world.items.size}`,
      x: item.x,
      z: item.z,
      range,
      mast: isMast(kind),
      self: id,
    };
  }
}
