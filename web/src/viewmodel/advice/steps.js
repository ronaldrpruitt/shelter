// The steps that lead to a building, an upgrade or a trip: do it, or say what it is waiting for.
import { amountOf, buildingsOf, resource } from '../colony.js';
import { sols } from '../format.js';
import { blueprint, hasStone, nearestMaterials, nobodyBuilds } from './context.js';

/** Kept back for repairs once Earth can hear us. */
const REPAIR_RESERVE = 20;

export const waitFor = (text, solsLeft) => ({
  icon: 'wrench',
  text,
  sub: solsLeft != null ? sols(solsLeft) : 'Tap to speed up time',
  do: 'speed|4',
  wait: true,
});

function budget(state) {
  const stock = amountOf(state, 'Materials');
  const hasRepairReserve = !state.objectives.some((goal) => goal.id === 'comms');
  return hasRepairReserve ? Math.max(0, stock - REPAIR_RESERVE) : stock;
}

/** A trip, unless the vehicle or the tank says not yet. */
export function driveTo(state, place, text, icon = 'map') {
  if (!place) return null;
  const { vehicle } = state;
  // more teams can go, but the hints send one at a time and leave the rest to the player
  const [trip] = state.trips;
  if (trip) {
    const isOutbound = trip.phase === 'Outbound';
    return waitFor(isOutbound ? 'The team is on its way' : 'The team is coming home', trip.sols);
  }
  if (vehicle.readyIn && !place.walk) return waitFor(`${vehicle.name} is being serviced`, vehicle.readyIn);
  if (amountOf(state, 'Fuel') < place.fuel) return waitFor('Making fuel for the next trip');
  return { icon, text, do: `open|map|${place.id}` };
}

export function gatherMaterials(state, missing, purpose) {
  const store = resource(state, 'Materials');
  // no amount of driving fixes a store too small to hold the price
  if (missing + store.amount > store.cap && purpose !== 'Storage')
    return buildStep(state, 'StorageDepot', 'Build storage for more materials');
  const text = `Find ${Math.ceil(missing)} materials`;
  return (
    driveTo(state, nearestMaterials(state), text, 'Materials') ||
    waitFor(`Waiting on materials for ${purpose}`)
  );
}

/** Pay for something, or go and find what is missing. */
export function afford(state, cost, purpose, step) {
  const available = budget(state);
  return available >= cost ? step : gatherMaterials(state, cost - available, purpose);
}

/** Heavy things need stone too, and that only comes from a quarry. */
function quarryFirst(state, stone) {
  if (hasStone(state, stone)) return null;
  return buildingsOf(state, 'Quarry').length
    ? waitFor('Digging stone')
    : buildStep(state, 'Quarry', 'Dig a quarry for stone');
}

export function buildStep(state, kind, text) {
  const project = state.projects.find((p) => p.kind === kind && p.job !== 'Upgrade');
  if (project && nobodyBuilds(state))
    return { icon: 'crew', text: 'Put someone in the workshop', do: 'staff|3' };
  if (project) return waitFor(`Building: ${project.name}`, project.sols);
  const { cost, name, stone } = blueprint(state, kind);
  const purpose = kind === 'StorageDepot' ? 'Storage' : name;
  const step = { icon: 'build', text, do: `open|build|${kind}1` };
  return quarryFirst(state, stone) || afford(state, cost, purpose, step);
}

export function upgradeStep(state, kind, text) {
  const building = state.modules.find((m) => m.kind === kind && m.next);
  if (!building) return null;
  const project = state.projects.find((p) => p.id === building.id);
  if (project) return waitFor(`Upgrading: ${building.name}`, project.sols);
  const step = { icon: 'build', text, do: `open|module|${building.id}` };
  return quarryFirst(state, building.nextStone) || afford(state, building.nextCost, 'the upgrade', step);
}
