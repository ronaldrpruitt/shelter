// Things that cannot wait: people in danger, bases gone quiet, and broken machines.
import { ORDER } from '../../content/people.js';
import { canLeave, gangById, rivalById } from '../colony.js';
import { sols } from '../format.js';
import { canSetOut, canTravel, nearestMaterials } from './context.js';

const REPAIR_COST = 8;

function decidePrisoner({ state }) {
  if (!state.prisoner) return null;
  return { icon: 'eye', text: 'You have a prisoner', sub: 'Decide what to do', do: 'open|prisoner' };
}

const helpIsOnTheWay = (state, siteId) => state.missions.some((m) => m.rival === siteId);

function retakeBase({ state, isMuted }) {
  const isLost = (o) => o.heldBy && !helpIsOnTheWay(state, o.site) && !isMuted(`lost:${o.site}`);
  const lost = state.outposts.find(isLost);
  if (!lost || state.crew.filter(canLeave).length < 2) return null;
  return {
    icon: 'shield',
    text: `Take back the ${lost.name.toLowerCase()}`,
    sub: `${lost.heldBy} holds it`,
    opt: `lost:${lost.site}`,
    do: `open|map|${lost.site}`,
    bad: true,
  };
}

function lookAtQuietBase({ state, power, isCalm }) {
  const { drones, outposts } = state;
  const isUnseen = (o) =>
    o.silent && o.raiders == null && drones.out[o.site] == null && !helpIsOnTheWay(state, o.site);
  const quiet = outposts.find(isUnseen);
  if (!quiet || !drones.ready || power < drones.power || !isCalm) return null;
  return {
    icon: 'drone',
    text: 'A base has gone quiet',
    sub: 'Send the drone to look',
    do: `open|map|${quiet.site}`,
    bad: true,
  };
}

function helpNeighbour({ state, fuel }) {
  const caller = state.rivals.find((r) => r.distress != null);
  if (!caller || helpIsOnTheWay(state, caller.id) || state.drones.out[caller.id] != null) return null;
  const guardCanGo =
    fuel >= Math.max(state.helpFuel, state.missionFuel) &&
    state.crew.some((c) => c.order === ORDER.guard && canLeave(c) && !c.infirm);
  if (!state.drones.ready && !guardCanGo) return null;
  return {
    icon: 'shield',
    text: `${caller.name} needs help`,
    sub: `${rivalById(state, caller.attacker)?.name || 'Somebody'} attacks. ${sols(caller.distress)} left`,
    do: `open|map|${caller.id}`,
    bad: true,
  };
}

function freeCaptive({ state, materials, agent }) {
  const captive = state.crew.find((c) => c.heldBy);
  const captor = captive && (rivalById(state, captive.heldBy) || gangById(state, captive.heldBy));
  if (!captor || helpIsOnTheWay(state, captor.id)) return null;
  const canPay = materials >= state.ransom;
  if (!canPay && !agent) return null;
  return {
    icon: 'crew',
    text: `Get ${captive.name} back`,
    sub: canPay ? `They want ${state.ransom} materials` : `Send ${agent.name}`,
    do: `open|map|${captor.id}|attack`,
    bad: true,
  };
}

function findMaterials({ state, materials, brokenCount, basic }) {
  const cannotRepair = materials < 15 && brokenCount > 0;
  const isWaiting = basic.wait && materials < 45;
  if ((!cannotRepair && !isWaiting) || !canTravel(state)) return null;
  const place = nearestMaterials(state);
  if (!place || !canSetOut(state, place)) return null;
  return {
    icon: 'Materials',
    text: brokenCount ? 'Find materials for repairs' : 'Find more materials',
    sub: brokenCount ? `${brokenCount} broken` : '',
    do: `open|map|${place.id}`,
    bad: brokenCount > 2,
  };
}

/** Nothing else matters while these are down. */
function repairVitals({ state, materials }) {
  const broken = state.modules.find((m) => !m.ok && /LifeSupport|Workshop/.test(m.kind));
  if (!broken || materials < REPAIR_COST) return null;
  const isUnderWay = state.crew.some(
    (c) => (c.doing === 'Maintenance' || c.order === ORDER.repairs) && !c.infirm,
  );
  if (!isUnderWay) return { icon: 'wrench', text: `Repair: ${broken.name}`, do: 'staff|2', bad: true };
  return {
    icon: 'wrench',
    text: `Repairing: ${broken.name}`,
    sub: 'Tap to speed up time',
    do: 'speed|4',
    wait: true,
  };
}

export const EMERGENCIES = [
  decidePrisoner,
  retakeBase,
  lookAtQuietBase,
  helpNeighbour,
  freeCaptive,
  findMaterials,
  repairVitals,
];
