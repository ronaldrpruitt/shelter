// What every piece of advice needs to know, worked out once.
import { amountOf, bestAgent, resource } from '../colony.js';
import { ORDER } from '../../content/people.js';
import { isResting } from './fatigue.js';

const READY_TO_DISCOVER = 'Detected';

export function adviceContext(state) {
  return {
    state,
    materials: amountOf(state, 'Materials'),
    fuel: amountOf(state, 'Fuel'),
    power: amountOf(state, 'Power'),
    brokenCount: state.modules.filter((m) => !m.ok).length,
    isCalm: !state.weather.storm && !state.weather.flare,
    isBeforeContact: state.phase === 'Blackout',
    nextGoal: state.objectives.find((goal) => !goal.met),
    freeGuards: state.crew.filter((c) => c.order === ORDER.guard && c.free && !c.infirm),
    /** The best person for quiet work, if anybody is free. */
    agent: bestAgent(state),
    /** The player asked not to hear about this again. */
    isMuted: (topic) =>
      state.hints === 'few' || (state.muted || []).includes(topic) || isResting(state, topic),
  };
}

export const isBeingBuilt = (state, kind) => state.projects.some((p) => p.kind === kind);
export const isBeingWorkedOn = (state, id) => state.projects.some((p) => p.id === id);
export const blueprint = (state, kind) => state.catalog.find((b) => b.kind === kind && b.tier === 1);
export const outpostPlan = (state, name) => state.outpostCatalog.find((o) => o.name === name);

/** The nearest unvisited place of the first kind that has one, within the fuel we have if possible. */
export function nearestPlace(state, ...kinds) {
  const fuel = amountOf(state, 'Fuel');
  for (const kind of kinds) {
    const places = state.map
      .filter((p) => p.kind === kind && p.reachable && p.state === READY_TO_DISCOVER)
      .sort((a, b) => a.fuel - b.fuel);
    if (places.length) return places.find((p) => p.fuel <= fuel) || places[0];
  }
  return null;
}

export const nearestMaterials = (state) =>
  nearestPlace(state, 'SupplyDrop', 'Cache', 'Wreck', 'Unknown', 'Ore', 'LavaTube', 'Anomaly');

/** Nobody is out, and somebody could go. */
export const canTravel = (state) => !state.trips.length && state.crew.some((c) => c.eva);

/** Near places are walked to; the others need the vehicle at home and fuel in the tank. */
export const canSetOut = (state, place) =>
  place.walk || place.ring <= 2 || (!state.vehicle.readyIn && place.fuel <= amountOf(state, 'Fuel'));

/** Enough stone in store for something that may need none. */
export const hasStone = (state, stone = 0) => amountOf(state, 'Stone') >= stone;

/** Building sites are waiting and not one person has the job. */
export const nobodyBuilds = (state) =>
  state.projects.length > 0 &&
  state.fabrication <= 0 &&
  !state.crew.some((c) => c.order === ORDER.workshop && !c.infirm);

export const isRunningThin = (state, name, sols) => {
  const stock = resource(state, name);
  return stock.sols != null && stock.sols < sols;
};
