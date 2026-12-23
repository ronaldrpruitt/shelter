// Decides where each building goes. A building never moves once placed: its plot is remembered in the save,
// as a letter for the list it is in and a number, or as `p` and its coordinates.
import { STAGES, widen, within } from '../defence/wall.js';
import { crossHeights } from '../ground/footing.js';
import { angleBetween, FULL_TURN } from '../maths.js';
import {
  DOORSTEP,
  EDGE,
  FIELD,
  isDefence,
  LAST_RESORT,
  PAD,
  polar,
  PREFER,
  ROAD,
  sizeOf,
  SLOTS,
} from './layout.js';
import { SHELTER_ROOM } from './robotShelter.js';

const PLOTS = { s: SLOTS, f: FIELD, t: EDGE };
const LAST_STAGE = STAGES - 1;
const SNAP = 2.4, // metres within which a building being dragged jumps to a plot of the plan
  NUDGE = 4; // and how far it is moved to where there is room

const isApart = ({ x, z }, size, others, gap) =>
  others.every((other) => Math.hypot(other.x - x, other.z - z) > other.size + size + gap);

function plotTag(kind) {
  if (kind === 'Generator') return 'f';
  return isDefence(kind) ? 't' : 's';
}

export class SitePlan {
  constructor(world) {
    this.world = world;
    /** How far out the wall has moved. */
    this.stage = undefined;
    /** Id of the building being moved: its own plot does not count as taken. */
    this.lifted = null;
  }

  /** Where a building stands: { x, z, ring }. */
  place(id) {
    return this.spotOf(this.world.slots[id]);
  }

  /** Where a remembered plot is. */
  spotOf(slot) {
    const tag = slot[0],
      number = +slot.slice(1);
    if (PLOTS[tag]) return PLOTS[tag][number];
    if (tag === 'p') {
      const [x, z] = slot.slice(1).split(':');
      return { x: +x, z: +z, ring: 9 };
    }
    return { ...polar(25 + (number % 3), number * 47), ring: 3 };
  }

  /** Gives a building a plot, unless it has one. */
  settle({ id, kind }) {
    this.world.slots[id] ??= this.bestPlot(kind, id);
  }

  /** The plot a new building would get if nobody chose one. A colony larger than the plan keeps going outward. */
  bestPlot(kind, id) {
    const [plot] = kind === 'Quarry' ? [] : this.freePlots(kind);
    return plot ?? this.findRoom(id, kind);
  }

  /** Plots of the plan that nothing stands on, best first. */
  freePlots(kind) {
    const tag = plotTag(kind),
      size = sizeOf(kind),
      { slots } = this.world,
      used = new Set(Object.keys(slots).map((id) => (id === this.lifted ? '' : slots[id]))),
      byHand = this.neighbours().filter((other) => other.isByHand);
    return (
      this.plotsFor(kind, tag)
        // the very middle is kept for a habitat
        .filter((i) => i || tag !== 's' || kind === 'Habitat')
        .map((i) => tag + i)
        .filter((plot) => !used.has(plot) && isApart(this.spotOf(plot), size, byHand, 0.2))
    );
  }

  /** Where something held over a point would go: that very spot, or the nearest that suits, as { slot, x, z }. */
  nearestFit(kind, x, z) {
    const plot = isDefence(kind) ? null : this.plotNear(kind, x, z);
    if (plot) return plot;
    const others = this.neighbours();
    for (let radius = 0; radius <= NUDGE; radius += 0.5)
      for (let i = 0; i < (radius ? 12 : 1); i++) {
        const spot = {
          x: +(x + Math.cos((i / 12) * FULL_TURN) * radius).toFixed(1),
          z: +(z + Math.sin((i / 12) * FULL_TURN) * radius).toFixed(1),
        };
        if (this.fits(kind, spot, others)) return { ...spot, slot: `p${spot.x}:${spot.z}` };
      }
    return null;
  }

  plotNear(kind, x, z) {
    return this.freePlots(kind)
      .map((slot) => ({ slot, ...this.spotOf(slot) }))
      .find((plot) => Math.hypot(plot.x - x, plot.z - z) < SNAP);
  }

  /** Whether the player may put one here. Guns go behind the wall as it is; for the rest it can move out. */
  fits(kind, { x, z }, others) {
    const size = sizeOf(kind),
      { spot } = this.world.streets.shelter;
    if (Math.hypot(spot.x - x, spot.z - z) < size + SHELTER_ROOM + 0.3) return false;
    if (isDefence(kind))
      return within(x, z, size + 1) && this.isClear(x, z, size, others) && this.world.crew.nav.free(x, z);
    for (let stage = this.stage || 0; stage <= STAGES; stage++)
      if (this.suits(x, z, size, stage, others)) return true;
    return false;
  }

  /** Numbers of the plots a kind of building may have, best first. */
  plotsFor(kind, tag) {
    const all = [...PLOTS[tag].keys()];
    if (tag === 'f') return all;
    if (tag === 't') return all.sort((a, b) => this.awayFromThreat(a) - this.awayFromThreat(b));
    return [...(PREFER[kind] || []), ...all.filter((i) => i !== DOORSTEP && i !== LAST_RESORT), LAST_RESORT];
  }

  /** How far round the edge a plot is from where the next raid comes from. */
  awayFromThreat(i) {
    return Math.abs(angleBetween(this.world.threat ?? 0, Math.atan2(-EDGE[i].z, EDGE[i].x)));
  }

  /**
   * Somewhere with room for one more, once the plan is full: as close in as it fits, never in the road.
   * When the ground inside the wall is full the line moves out; past the last one, build outside it.
   */
  findRoom(id, kind) {
    const others = this.neighbours(id);
    for (let stage = this.stage || 0; stage <= STAGES; stage++) {
      const spot = this.searchOutward(kind, stage, others);
      if (spot) return `p${spot[0].toFixed(1)}:${spot[1].toFixed(1)}`;
    }
    return 'x' + others.length;
  }

  /** Everything else that has a plot, and how big it is. */
  neighbours(id) {
    const { slots, items } = this.world;
    return Object.keys(slots)
      .filter((other) => other !== id && other !== this.lifted)
      .map((other) => ({
        ...this.place(other),
        isByHand: slots[other][0] === 'p',
        size: items.get(other)?.size || sizeOf(slots[other][0] === 'f' ? 'Generator' : ''),
      }));
  }

  searchOutward(kind, stage, others) {
    const size = sizeOf(kind),
      isField = kind === 'Generator',
      furthest = stage < STAGES ? 58 : 75;
    let nearest = kind === 'Quarry' ? 23 : 17;
    if (isField) nearest = 26;
    for (let radius = nearest; radius < furthest; radius++)
      for (let i = 0; i < 40; i++) {
        // panels fan out from due north; the rest go round and round
        const angle = isField ? -1.571 + (i % 2 ? 1 : -1) * i * 0.045 : i * 2.4,
          x = Math.cos(angle) * radius,
          z = Math.sin(angle) * radius,
          isInField = z <= -19 && Math.abs(x) <= 13 + size;
        if ((isField || !isInField) && this.suits(x, z, size, stage, others)) return [x, z];
      }
    return null;
  }

  suits(x, z, size, stage, others) {
    const isOnSide =
      stage === STAGES ? !within(x, z, -size - 1.6, LAST_STAGE) : within(x, z, size + 1.6, stage);
    return isOnSide && this.isClear(x, z, size, others) && this.isLevel(x, z, size);
  }

  /** Clear of the other buildings, the pad and the road. */
  isClear(x, z, size, others) {
    return (
      isApart({ x, z }, size, others, 0.7) &&
      Math.hypot(x - PAD.x, z - PAD.z) > 5 + size &&
      ROAD.every(([roadX, roadZ]) => Math.hypot(x - roadX, z - roadZ) > size + 1.7)
    );
  }

  /** Ground you could put a floor on: no boulder in the way, and no great slope. The middle of the base always is. */
  isLevel(x, z, size) {
    if (Math.hypot(x, z) < 26) return true;
    const { height, blocks } = this.world.ground,
      heights = crossHeights(height, x, z, size);
    if (Math.max(...heights) - Math.min(...heights) >= 0.9) return false;
    return !blocks.some((block) => {
      const radius = block.r ?? 3,
        blockX = block.x ?? block.matrix.elements[12],
        blockZ = block.z ?? block.matrix.elements[14];
      return radius > 0.8 && Math.hypot(blockX - x, blockZ - z) < radius + size;
    });
  }

  /** Moves the wall outside everything that has been built. True when it had to go further out than before. */
  spread() {
    const before = this.stage;
    this.stage = 0;
    for (const item of this.world.items.values()) this.stage = this.stageAround(item, this.stage);
    return widen(this.stage) && before != null && this.stage > before;
  }

  /** The first stage, from `stage` on, that has a building inside it. What no wall reaches does not count. */
  stageAround({ x, z, size }, stage) {
    const room = size + 0.8;
    if (!within(x, z, room, LAST_STAGE)) return stage;
    while (stage < LAST_STAGE && !within(x, z, room, stage)) stage++;
    return stage;
  }
}
