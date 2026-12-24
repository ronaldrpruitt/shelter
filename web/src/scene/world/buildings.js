// The buildings themselves: puts up, changes and takes down models until they match the simulation.
import * as THREE from 'three';
import { crossHeights } from '../ground/footing.js';
import { mats, solidMaterial } from '../models/materials.js';
import { modelNameOf } from '../models/registry.js';
import { spawn } from '../models/spawn.js';
import { headingAt, isDefence, sizeOf } from './layout.js';

const PROXY_HEIGHT = 3.6,
  UNEVEN = 0.2, // metres a plot may slope
  SAME_LEVEL = 1.6; // metres above or below the middle of the base that are dug away or filled up
let proxyGeometry = null;

/** What should be standing: { buildings by id, wall }. `progress` is set on whatever is still going up. */
export function plannedBuildings({ modules, projects }) {
  const buildings = new Map();
  let wall = null;
  for (const { id, kind, tier, ok, name } of modules)
    if (kind === 'Wall') wall = { id, tier, ok };
    else buildings.set(id, { id, kind, tier, ok, name });
  for (const { id, kind, name, job, progress } of projects) {
    if (!kind) continue;
    if (job === 'Upgrade') Object.assign(buildings.get(id) || {}, { working: progress });
    else if (job !== 'NewModule') continue;
    else if (kind === 'Wall') wall = { id, tier: 1, ok: true, progress };
    else buildings.set(id, { id, kind, tier: 1, ok: true, name, progress });
  }
  return { buildings, wall };
}

/** Something plain and invisible for a tap to hit. */
function makeProxy(id, x, y, z, size) {
  proxyGeometry ??= new THREE.CylinderGeometry(1, 1, 1, 12);
  const proxy = new THREE.Mesh(proxyGeometry, new THREE.MeshBasicMaterial());
  proxy.scale.set(size, PROXY_HEIGHT, size);
  proxy.position.set(x, 1.5 + y, z);
  proxy.updateMatrixWorld();
  proxy.userData.id = id;
  return proxy;
}

/** Only the walls go up at first: no glass until it is finished. */
function hideFittings(group) {
  for (const part of group.children[0].children) if (part !== group.solid) part.visible = false;
}

/** Whether the model standing there is no longer the right one. */
const isOutOfDate = (item, wanted) =>
  !wanted ||
  wanted.kind !== item.kind ||
  wanted.tier !== item.tier ||
  (wanted.progress == null) !== (item.build == null);

export class Buildings {
  constructor(world) {
    this.world = world;
  }

  /** wanted: from plannedBuildings. True when anything went up or came down. */
  sync(wanted) {
    const { items, plan } = this.world;
    let isChanged = false;
    for (const [id, item] of items) {
      if (!isOutOfDate(item, wanted.get(id))) continue;
      this.takeDown(id);
      isChanged = true;
    }
    for (const building of wanted.values()) plan.settle(building);
    this.levelPlots(wanted);
    for (const building of wanted.values()) {
      if (!items.has(building.id)) {
        items.set(building.id, this.raise(building));
        isChanged = true;
      }
      this.update(items.get(building.id), building);
    }
    return isChanged;
  }

  /** Digs a level plot out of any slope before something goes up on it. */
  levelPlots(wanted) {
    const { items, plan, ground } = this.world,
      plots = [];
    for (const { id, kind } of wanted.values()) {
      if (items.has(id) || isDefence(kind)) continue;
      const { x, z } = plan.place(id),
        radius = sizeOf(kind) + 1,
        heights = crossHeights(ground.height, x, z, radius),
        [low, high] = [Math.min(...heights), Math.max(...heights)];
      if (Math.max(high, -low) < UNEVEN) continue;
      const middle = (low + high) / 2;
      plots.push({ x, z, radius, isAtHome: true, h: Math.abs(middle) < SAME_LEVEL ? 0 : middle });
    }
    ground.level(plots);
  }

  takeDown(id) {
    const { items, base } = this.world;
    base.remove(items.get(id).group);
    items.delete(id);
  }

  raise(building) {
    const { plan, ground, base } = this.world,
      { id, kind, progress } = building,
      { x, z, ring } = plan.place(id),
      size = sizeOf(kind),
      build = progress != null ? { value: 0.1 } : null,
      group = spawn(modelNameOf(building), build ? solidMaterial({ glow: 0, build }) : mats.live),
      lowest = Math.min(...crossHeights(ground.height, x, z, size * 0.7)),
      y = Math.abs(lowest) < 0.2 ? 0 : lowest;
    group.position.set(x, y, z);
    group.rotation.y = headingAt(kind, x, z);
    if (build) hideFittings(group);
    base.add(group);
    return { ...building, group, build, x, z, ring, size, proxy: makeProxy(id, x, y, z, size) };
  }

  update(item, { working, progress, name, ok }) {
    const wasOk = item.ok;
    Object.assign(item, { working, progress, name, ok });
    if (item.build) item.build.value = 0.15 + progress * 5;
    else if (wasOk !== ok || !ok) item.group.solid.material = ok ? mats.live : mats.dead;
  }

  /** The lamps of whatever is being worked on flicker. */
  step(clock) {
    for (const item of this.world.items.values())
      if (item.working != null)
        item.group.solid.material = Math.sin(clock * 9 + item.x) > -0.2 ? mats.dead : mats.live;
  }
}

/** One small park for every two good buildings: the place itself comes up in the world. */
export function parksEarned(modules) {
  const good = modules.filter((m) => m.tier > 1).length + modules.filter((m) => m.tier > 2).length;
  return Math.min(6, good >> 1);
}
