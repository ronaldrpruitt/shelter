// More people, more materials, and something new to build: what to do when nobody is in trouble.
import { amountOf, buildingsOf, hasBuilding, needsBeds } from '../colony.js';
import { BUILD_ROBOT_LABEL } from '../humanoids.js';
import {
  blueprint,
  canSetOut,
  canTravel,
  hasStone,
  isBeingBuilt,
  isBeingWorkedOn,
  nearestPlace,
  nobodyBuilds,
  outpostPlan,
} from './context.js';

const LAB_BREAKTHROUGHS = [
  ['Reactor', 'Build the fusion reactor'],
  ['HeatWell', 'Dig the heat well'],
  ['Shield', 'Switch on the shield'],
];
/** Early: nothing else at home makes materials. */
const FIRST_QUARRY_SOL = 4;
const SECOND_HOMES = [
  ['Cave Colony', 'Move into the cave'],
  ['Second Colony', 'Build a second colony'],
];

const isSavingMaterials = ({ basic }) => /materials/i.test(basic.text);

/** Every robot is one more pair of hands, so build it as soon as the parts are here. */
export function buildAnotherRobot({ state }) {
  const { why, parts } = state.humanoids;
  if (!parts || state.projects.length) return null;
  if (!why) return { text: BUILD_ROBOT_LABEL, sub: 'You have the parts', do: 'open|crew|everybody' };
  const bay = state.modules.find((m) => m.kind === 'RobotBay' && m.next);
  if (!/charger/.test(why) || !bay || amountOf(state, 'Materials') < bay.nextCost) return null;
  return {
    text: 'Make room for more robots',
    sub: 'Every charger is taken',
    do: 'open|build|up:RobotBay',
  };
}

export function buildBunks({ state, materials }) {
  if (!needsBeds(state) || isBeingBuilt(state, 'Habitat')) return null;
  if (materials < blueprint(state, 'Habitat').cost) return null;
  return {
    text: 'Build more bunks',
    sub: `${state.waiting} ${state.waiting > 1 ? 'people want' : 'person wants'} to join`,
    do: 'open|build|Habitat1',
  };
}

export const staffWorkshop = ({ state }) =>
  nobodyBuilds(state)
    ? { text: 'Nobody is building', sub: 'Put someone in the workshop', do: 'staff|3' }
    : null;

/** The ground nearby runs out one day, so dig for more. */
export function buildOreMine(context) {
  const { state, basic, materials } = context;
  const hasMine =
    state.outposts.some((o) => o.makes.Materials) || state.projects.some((p) => /Ore/.test(p.name));
  if (!basic.wait || !isSavingMaterials(context) || hasMine || state.crew.length <= 6) return null;
  const plan = outpostPlan(state, 'Ore Mine');
  const site = state.map.find((m) => m.outposts.includes('Ore Mine'));
  if (!plan || !site || materials < plan.cost) return null;
  return {
    text: 'Build an ore mine',
    sub: 'Materials every sol',
    do: `open|map|${site.id}`,
  };
}

export function digQuarry({ state, basic, materials }) {
  const count = buildingsOf(state, 'Quarry').length;
  const wanted = Math.min(4, 1 + Math.floor(state.sol / 90));
  const isTimely = basic.wait && state.canBuild && state.sol > FIRST_QUARRY_SOL && count < wanted;
  if (!isTimely || isBeingBuilt(state, 'Quarry') || materials < blueprint(state, 'Quarry').cost) return null;
  return {
    text: count ? 'Dig another quarry' : 'Dig a quarry',
    sub: 'Materials every sol, at home',
    do: 'open|build|Quarry1',
  };
}

export function upgradeWorkshop({ state, basic, materials, isBeforeContact, nextGoal }) {
  const isTimely = basic.wait && !isBeforeContact && state.sol > 60 && nextGoal?.id !== 'ice';
  const workshop = state.modules.find((m) => m.kind === 'Workshop' && m.next && m.ok);
  if (!isTimely || !workshop || !state.canBuild) return null;
  if (materials < workshop.nextCost || isBeingWorkedOn(state, workshop.id)) return null;
  return {
    text: `Upgrade: ${workshop.next}`,
    sub: 'It makes materials',
    do: 'open|build|up:Workshop',
  };
}

/** The late game: somewhere to spend what is left over. */
export function foundCity({ state, materials, isMuted }) {
  const { founded, whyNot, shares } = state.city;
  if (founded || whyNot || isMuted('city')) return null;
  if (materials < shares[0].materials + 40 || !hasStone(state, shares[0].stone)) return null;
  return {
    text: 'Found a city',
    sub: 'Together with your trading partners',
    opt: 'city',
    do: 'open|city',
  };
}

export function buildInCity({ state, materials, isMuted }) {
  const { open, work, offers = [], name, places } = state.city;
  const [next] = offers;
  if (!open || work || !next || places.length > 1 || isMuted('city') || materials < next.cost + 40)
    return null;
  return {
    text: `${name} needs a ${next.name.toLowerCase()}`,
    sub: 'Your partners pay their part',
    opt: 'city',
    do: 'open|city',
  };
}

/** Somebody out there, or something. */
export function visitStrangers({ state }) {
  if (!canTravel(state) || state.weather.flareIn) return null;
  const place = nearestPlace(state, 'Settlement', 'Box');
  if (!place || !canSetOut(state, place)) return null;
  const go = `open|map|${place.id}`;
  return place.kind === 'Box'
    ? { text: 'Open the strange box', sub: 'Nobody knows who left it', do: go }
    : { text: 'Visit the small colony', sub: 'Somebody may be alive', do: go };
}

export function buildSecondHome({ state, basic, materials }) {
  const isUnderWay = state.projects.some((p) => /Colony/.test(p.name));
  if (!basic.wait || !state.canBuild || !needsBeds(state) || isUnderWay) return null;
  for (const [name, text] of SECOND_HOMES) {
    const plan = outpostPlan(state, name);
    const site = state.map.find((m) => m.reachable && m.outposts.includes(name));
    if (site && materials >= plan.cost + 10)
      return { text, sub: `${plan.bunks} more bunks`, do: `open|map|${site.id}` };
  }
  return null;
}

/** Eyes in the sky. */
export function flyDrone({ state, power, isCalm, isMuted }) {
  const isTimely = state.sol - state.flown > 25 && state.drones.ready && !isMuted('drone');
  if (!isTimely || !isCalm || power < state.drones.power + 5) return null;
  return { text: 'Fly the drone', sub: 'See what is out there', opt: 'drone', do: 'pilot' };
}

const canExpand = ({ state, isBeforeContact }) => state.canBuild && !isBeforeContact;

export function buildDronePad(context) {
  const { state, materials } = context;
  if (!canExpand(context) || state.drones.pads || isBeingBuilt(state, 'DronePad')) return null;
  if (materials < blueprint(state, 'DronePad').cost + 10) return null;
  return {
    text: 'Build a drone pad',
    sub: 'Then fly it yourself',
    do: 'open|build|DronePad1',
  };
}

/** Something odd is sitting in a crate. */
export function buildLab(context) {
  const { state, materials, isMuted } = context;
  const { finds, lab, things } = state.science;
  if (!canExpand(context) || isMuted('lab') || !finds.length || lab) return null;
  if (isBeingBuilt(state, 'Laboratory') || materials < blueprint(state, 'Laboratory').cost) return null;
  return {
    text: 'Build a lab',
    sub: `To study ${things[finds[0]]}`,
    opt: 'lab',
    do: 'open|build|Laboratory1',
  };
}

export function buildBreakthrough({ state, materials, isMuted }) {
  if (!state.canBuild || isMuted('new') || state.testing) return null;
  const isAvailable = ([kind]) => {
    const plan = state.catalog.find((b) => b.kind === kind);
    return plan && materials >= plan.cost + 10 && !hasBuilding(state, kind) && !isBeingBuilt(state, kind);
  };
  const found = LAB_BREAKTHROUGHS.find(isAvailable);
  if (!found) return null;
  const [kind, text] = found;
  return { text, sub: 'Your lab made this possible', opt: 'new', do: `open|build|${kind}1` };
}

/** Quiet and well stocked: make something better. */
export function upgradeAnything(context) {
  const { state, materials } = context;
  if (isSavingMaterials(context) || !canExpand(context) || state.projects.length >= 2) return null;
  // a bigger dome is only for people who are waiting to move in
  const isWanted = (m) => m.kind !== 'Habitat' || needsBeds(state);
  const cheapest = state.modules
    .filter(
      (m) =>
        isWanted(m) &&
        m.next &&
        m.ok &&
        m.nextCost < materials - 45 &&
        hasStone(state, m.nextStone) &&
        !isBeingWorkedOn(state, m.id),
    )
    .sort((a, b) => a.tier - b.tier || a.nextCost - b.nextCost)[0];
  if (!cheapest) return null;
  return {
    text: `Upgrade: ${cheapest.next}`,
    sub: 'You have the materials',
    do: `open|build|up:${cheapest.kind}`,
  };
}
