// Food, water, power and beds: what to do when one of them runs short.
import { ORDER } from '../../content/people.js';
import { buildingsOf, perSol, resource } from '../colony.js';
import { sols } from '../format.js';
import { isRunningThin, nearestPlace, outpostPlan } from './context.js';
import { couldFarmMore, possibleFarmers } from './farmers.js';
import { afford, buildStep, driveTo, upgradeStep, waitFor } from './steps.js';

/** Three small greenhouses are everybody can tend; after that, better ones. */
const ENOUGH_GREENHOUSES = 3;
const FIRST_SOLS = 3;

export const sendMiners = { icon: 'crew', text: 'Send people to run the outpost', do: 'staff|4' };

/** Told to go, but kept in by the weather: asking again changes nothing. */
export const minersAreKeptIn = (state) =>
  state.crew.some((c) => c.order === ORDER.outpost && !c.infirm && !/Outpost/.test(c.doing));

export const isFlareNear = ({ weather }) => Boolean(weather.flare || weather.flareIn);

export const staffGreenhouse = (state) =>
  possibleFarmers(state).length
    ? { icon: 'crew', text: 'Put people in the greenhouse', do: 'staff|1' }
    : waitFor('Waiting for the crops');

function waterProject(state) {
  const isRecycler = (id) => state.modules.some((m) => m.id === id && m.kind === 'LifeSupport');
  return state.projects.find((p) => /Ice Mine/.test(p.name) || (p.job === 'Upgrade' && isRecycler(p.id)));
}

function buildIceMine(state) {
  const ice = state.map.find((m) => m.kind === 'Ice' && m.deposit);
  const plan = outpostPlan(state, 'Ice Mine');
  if (!ice || !plan) return null;
  const step = { icon: 'Water', text: 'Build an ice mine', do: `open|map|${ice.id}` };
  return afford(state, plan.cost, 'an ice mine', step);
}

function betterRecyclerOrIce(state) {
  const upgrade = () => upgradeStep(state, 'LifeSupport', 'Upgrade the water recycler');
  const recycler = state.modules.find((m) => m.kind === 'LifeSupport' && m.next);
  if (recycler && resource(state, 'Materials').amount >= recycler.nextCost) return upgrade();
  const search = driveTo(state, nearestPlace(state, 'Ice', 'Unknown'), 'Look for ice', 'Water');
  return search || upgrade() || waitFor('Scanning for ice');
}

export function moreWater(state) {
  const mine = state.outposts.find((o) => o.makes.Water || o.makes.LifeSupport);
  if (mine && !mine.staff.length) {
    const mustWait = minersAreKeptIn(state) || mine.silent || isFlareNear(state);
    return mustWait ? waitFor('Waiting for safe weather to mine') : sendMiners;
  }
  const project = waterProject(state);
  if (project) return waitFor(`Building: ${project.name}`, project.sols);
  return buildIceMine(state) || betterRecyclerOrIce(state);
}

export function biggerFarms(state) {
  const greenhouses = buildingsOf(state, 'Greenhouse');
  const halfEmpty = greenhouses.filter((m) => m.staff.length < m.slots);
  if (halfEmpty.length > 1) return waitFor('Waiting for the crops');
  if (greenhouses.length < ENOUGH_GREENHOUSES)
    return buildStep(state, 'Greenhouse', 'Build another greenhouse');
  return upgradeStep(state, 'Greenhouse', 'Upgrade a greenhouse') || waitFor('Waiting for the crops');
}

export const moreFood = (state) => (couldFarmMore(state) ? staffGreenhouse(state) : biggerFarms(state));

const morePower = (state) => ({
  ...buildStep(state, 'Generator', 'Build more solar panels'),
  sub: 'Power is almost gone',
});

function isPowerFlat(state) {
  const power = resource(state, 'Power');
  return state.sol > FIRST_SOLS && power.amount < 40 && perSol(power) < 3 && !state.weather.storm;
}

function dirtyPanels(state) {
  if (state.dust <= 0.3 || state.crew.some((c) => c.order === ORDER.repairs)) return null;
  const isFarming = ({ name }) => buildingsOf(state, 'Greenhouse').some((m) => m.staff.includes(name));
  const someoneCould = state.crew.some((c) => c.order === ORDER.auto && c.free && !c.infirm && !isFarming(c));
  return someoneCould ? { icon: 'Power', text: 'Clean the solar panels', do: 'staff|2' } : null;
}

function emptyOutposts(state) {
  if (minersAreKeptIn(state) || isFlareNear(state)) return null;
  const isWaiting = state.outposts.some((o) => !o.staff.length && o.slots && !o.silent);
  const spare = state.crew.filter((c) => c.free && !c.infirm && c.order === ORDER.auto);
  return isWaiting && spare.length > 2 ? sendMiners : null;
}

function shortOf(state, name, warnAt, remedy) {
  if (!isRunningThin(state, name, warnAt)) return null;
  const { sols: left } = resource(state, name);
  return { ...remedy(state), sub: `${name} for ${sols(left)}`, bad: left < 20 };
}

/** The most pressing need, or nothing when everyone has enough. */
export function pressingNeed(state) {
  const isFlat = isPowerFlat(state);
  if (isFlat && resource(state, 'Power').amount < 15) return { ...morePower(state), bad: true };
  return (
    shortOf(state, 'Food', couldFarmMore(state) ? 90 : 50, moreFood) ||
    shortOf(state, 'Water', 60, moreWater) ||
    dirtyPanels(state) ||
    (isFlat ? morePower(state) : null) ||
    emptyOutposts(state)
  );
}

export const REMEDIES = { water: moreWater, food: moreFood, power: morePower };

const KIND_THAT_HELPS = { Food: 'Greenhouse', Power: 'Generator' };

/** What is being built or upgraded already that will end a shortage. */
export function helpUnderWay(state, resourceName) {
  if (resourceName === 'Water') return waterProject(state);
  return state.projects.find((p) => p.kind && p.kind === KIND_THAT_HELPS[resourceName]);
}
