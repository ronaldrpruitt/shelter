// One place on the map: what it is, and what can be done there.
import { SKILL } from '../content/people.js';
import { MAP_FILTERS, OUTPOST_TEXT, PLACE_NAMES, PLACE_PICTURES, PLACE_TEXT } from '../content/places.js';
import { amountOf, buildingAt, canLeave, guards, hasWorking, outpostAt, resource, tripTo } from './colony.js';
import { listOf, sols } from './format.js';
import { kindsIn, placesOnMap, visiblePlaces } from './map-places.js';

import { guardPost, isIdle, outputOf, perWorker } from './outposts.js';

const DEFAULT_TEAM_SIZE = 2;
const RESCUE_SEATS = 4;
const NOT_A_DESTINATION = /Raiders|Team|Rival|Gang/;
const joinIds = (ids) => [...ids].join();

/** The most experienced scouts who have nothing better to do. */
export function defaultTeam(state) {
  const available = state.crew.filter(canLeave);
  const idle = available.filter((c) => /Idle|Maintenance/.test(c.doing));
  const pool = idle.length ? idle : available;
  return new Set(
    [...pool]
      .sort((a, b) => b.levels[SKILL.scouting] - a.levels[SKILL.scouting])
      .slice(0, Math.min(DEFAULT_TEAM_SIZE, idle.length || 1))
      .map((c) => c.id),
  );
}

/** Who takes a place back: security first, the best fighters of them. */
export function rescueTeam(state) {
  const fighters = guards(state)
    .filter(canLeave)
    .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat])
    .slice(0, DEFAULT_TEAM_SIZE);
  return fighters.length ? new Set(fighters.map((c) => c.id)) : defaultTeam(state);
}

/** The team with one person added, or taken out if they were in it. */
export function withOneChanged(team, id) {
  const changed = new Set(team);
  if (!changed.delete(id)) changed.add(id);
  return changed;
}

function unavailableReason(person) {
  if (canLeave(person)) return '';
  if (!person.infirm) return 'Away';
  return person.humanoid ? 'In repair' : 'Hurt';
}

/** People to choose from, each with what they would add. */
export function teamCandidates(people, { chosen, skill, gainOf }) {
  return people
    .filter((c) => c.doing !== 'Captive')
    .sort((a, b) => chosen.has(b.id) - chosen.has(a.id) || b.levels[skill] - a.levels[skill])
    .map((c) => {
      const reason = unavailableReason(c);
      return {
        id: c.id,
        name: c.name,
        skill,
        level: c.levels[skill],
        isChosen: chosen.has(c.id),
        disabled: Boolean(reason),
        notes: reason ? [reason] : gainOf(c.id),
      };
    });
}

function gainForTrip({ team, escort }, teamWorth) {
  const escortIds = joinIds(escort);
  const worth = teamWorth(joinIds(team), escortIds);
  return (id) => {
    const other = teamWorth(joinIds(withOneChanged(team, id)), escortIds);
    const differs = (measure) => Math.round(Math.abs(other[measure] - worth[measure]) * 100) > 0;
    return [differs('haul') && 'Carries more', differs('odds') && 'Safer'].filter(Boolean);
  };
}

function teamPicker(state, choice, teamWorth, canHaveEscort) {
  const { team, escort, isPickingGuards } = choice;
  if (canHaveEscort && isPickingGuards)
    return {
      isPickingGuards: true,
      most: state.kit.seats,
      candidates: teamCandidates(
        guards(state).filter((c) => !team.has(c.id)),
        { chosen: escort, skill: SKILL.combat, gainOf: (id) => (escort.has(id) ? ['Going'] : []) },
      ),
    };
  const people = canHaveEscort ? state.crew.filter((c) => !escort.has(c.id)) : [...state.crew];
  if (!canHaveEscort)
    return {
      isPickingGuards: false,
      most: RESCUE_SEATS,
      candidates: teamCandidates(people, { chosen: team, skill: SKILL.combat, gainOf: () => [] }),
    };
  return {
    isPickingGuards: false,
    most: state.vehicle.seats,
    candidates: teamCandidates(people, {
      chosen: team,
      skill: SKILL.scouting,
      gainOf: gainForTrip(choice, teamWorth),
    }),
  };
}

const namesOf = (state, ...teams) =>
  state.crew.filter((c) => teams.some((team) => team.has(c.id))).map((c) => c.name);

function sendLabel(names) {
  if (!names.length) return 'Pick someone';
  return `Send ${names.length > 3 ? `${names.length} people` : listOf(names)}`;
}

/** Why nobody can go there at all, or nothing. */
function outOfReach(state, place) {
  if (place.state === 'RivalClaimed') return 'Someone else got here first';
  if (place.reachable) return '';
  if (state.vehicle.tier >= 2) return 'Too far';
  if (/fl[iy]/i.test(place.why || '')) return 'Only a hopper can land here';
  return `Too far for the ${state.vehicle.name.toLowerCase()}`;
}

const HOPPER_TIER = 2;

/** What would get somebody there: the hopper, or the garage it is built in. */
function wayToReach(state, place) {
  const { vehicle, projects } = state;
  if (place.state === 'RivalClaimed' || vehicle.tier >= HOPPER_TIER) return null;
  const comingUp = projects.find((p) => p.job === 'Vehicle' || p.kind === 'VehicleBay');
  if (comingUp) return { note: `Being built: ${comingUp.name}` };
  if (!hasWorking(state, 'VehicleBay'))
    return {
      label: 'Build a vehicle bay',
      go: 'open|build|VehicleBay1',
      note: 'A hopper gets there. It is built in a vehicle bay.',
    };
  const bay = state.modules.find((m) => m.kind === 'VehicleBay' && m.ok);
  return { label: 'Build the hopper', go: `open|module|${bay.id}`, note: 'A hopper gets there.' };
}

/** Sols until the team that is out is home again. */
const solsUntilHome = ({ phase, sols: left, leg }) => (phase === 'Outbound' ? left + leg : left);

/** Everybody who goes has a jetpack, so the vehicle stays here. */
function goesByJet(state, place, { team, escort }) {
  const everybody = state.crew.filter((c) => team.has(c.id) || escort.has(c.id));
  return !place.walk && everybody.length > 0 && everybody.every((c) => c.jet);
}

const fuelFor = (state, place, choice) =>
  goesByJet(state, place, choice) ? state.kit.jetFuel * (choice.team.size + choice.escort.size) : place.fuel;

function launchLabel(state, place, choice) {
  const { vehicle } = state;
  const driving = state.trips.find((trip) => !trip.walk && !trip.jet);
  const needsVehicle = !place.walk && !goesByJet(state, place, choice);
  const missingFuel = fuelFor(state, place, choice) - amountOf(state, 'Fuel');
  if (!state.crew.some(canLeave)) return { label: 'Nobody is free to go', disabled: true };
  if (driving && needsVehicle)
    return { label: `${vehicle.name} is out. Back in ${sols(solsUntilHome(driving))}`, disabled: true };
  if (vehicle.readyIn && needsVehicle)
    return { label: `${vehicle.name} ready in ${sols(vehicle.readyIn)}`, disabled: true };
  if (missingFuel > 0) return { label: `Need ${Math.ceil(missingFuel)} more fuel`, disabled: true };
  return {
    label: sendLabel(choice.team.size ? namesOf(state, choice.team, choice.escort) : []),
    disabled: !choice.team.size,
  };
}

function tripPlan(state, place, choice, teamWorth) {
  const store = resource(state, 'Materials');
  return {
    ...launchLabel(state, place, choice),
    fuel: fuelFor(state, place, choice),
    isWalk: place.walk,
    isGuarded: teamWorth(joinIds(choice.team), joinIds(choice.escort)).guarded,
    storesAreFull: store.amount >= store.cap * 0.9 && !/HighGround|Spot/.test(place.kind),
    canChangeTeam: true,
  };
}

/** A drone can take a look first at places nobody knows. */
function droneLook(state, place) {
  const { drones } = state;
  const isUnseen = place.state === 'Detected' && !place.charted && place.kind === 'Unknown';
  if (!isUnseen || !drones.pads || place.ring > drones.reach) return null;
  return { solsLeft: drones.out[place.id], isReady: drones.ready };
}

function droneLabel({ drones }, siteId) {
  if (drones.out[siteId] != null) return 'The drone is on its way';
  if (!drones.pads) return 'Needs a drone pad';
  return drones.ready ? 'Send the drone to look' : 'No drone ready';
}

/** A base that has stopped answering: go and look, or go and fight. */
function rescuePlan(state, outpost, choice) {
  const underWay = state.missions.find((m) => m.rival === outpost.site);
  if (underWay) return { solsLeft: underWay.sols };
  const missingFuel = state.helpFuel - amountOf(state, 'Fuel');
  const names = namesOf(state, choice.team);
  const raidersSeen = Boolean(outpost.heldBy);
  return {
    outpostId: outpost.id,
    raidersSeen,
    fuel: state.helpFuel,
    send: {
      label: missingFuel > 0 ? `Need ${Math.ceil(missingFuel)} more fuel` : sendLabel(names),
      disabled: !names.length || missingFuel > 0,
    },
    drone: {
      label: droneLabel(state, outpost.site),
      disabled: !state.drones.ready || state.drones.out[outpost.site] != null,
    },
    canFlyThere: !raidersSeen && state.drones.ready,
  };
}

/** A mine is worth what it digs up; the rest are worth more than their output. */
function offerText({ name, makes, slots }) {
  const [output, ...others] = perWorker({ makes, slots });
  if (!output || others.length || !/Mine/.test(name)) return OUTPOST_TEXT[name];
  return `${output.amount} ${output.kind.toLowerCase()} every sol for each worker, up to ${slots}`;
}

function outpostOffers(state, place) {
  return place.outposts.map((name) => {
    const { cost, slots, bunks, makes } = state.outpostCatalog.find((o) => o.name === name);
    const disabled = amountOf(state, 'Materials') < cost || !state.canBuild;
    return { name, cost, slots, bunks, text: offerText({ name, makes, slots }), disabled };
  });
}

/** Who runs a place that was taken from you. */
function describeHolders({ heldBy, raiders, theirWorker }) {
  const guardsThere = raiders ? `${raiders} guard${raiders > 1 ? 's' : ''}` : 'no guards';
  return theirWorker
    ? { alarm: `${heldBy} took it.`, text: `One worker, ${guardsThere}. They keep what it makes` }
    : { alarm: `${heldBy} took it.`, text: `${guardsThere} and no worker, so it makes nothing` };
}

/** A mine that could do better with one more pair of hands. */
function roomForMore(outpost) {
  if (!/Mine/.test(outpost.name) || outpost.staff.length >= outpost.slots) return '';
  return '. Room for one more';
}

/** The words under the name. `alarm` comes first and in red. */
function describe(place, outpost, project) {
  if (project) return { text: `${project.name}, being built` };
  if (place.state === 'Surveyed') return { text: 'You have been here. Build something?' };
  if (place.state !== 'Exploited') return { text: PLACE_TEXT[place.kind] };
  if (!outpost) return { text: 'Your outpost' };
  if (outpost.heldBy) return describeHolders(outpost);
  if (outpost.silent) return { alarm: 'No contact.', text: 'It could be the radio, or an attack' };
  if (isIdle(outpost)) return { alarm: 'Nobody works here.', text: 'It makes nothing until somebody does' };
  const staff = outpost.staff.length ? `. ${listOf(outpost.staff)} at work` : '';
  return { text: `${outpost.name}${staff}${roomForMore(outpost)}`, output: outputOf(outpost) };
}

/** What the bottom of the card offers. Only one of these applies at a time. */
function actionFor(state, place, outpost, choice, teamWorth) {
  if (outpost?.silent) return { type: 'rescue', ...rescuePlan(state, outpost, choice) };
  if (outpost) return { type: 'visit' };
  const project = buildingAt(state, place.id);
  if (project) return { type: 'building', solsLeft: project.sols };
  const trip = tripTo(state, place.id);
  if (trip) return { type: 'underWay', isOutbound: trip.phase === 'Outbound', solsLeft: trip.sols };
  const reason = place.state === 'Exploited' ? '' : outOfReach(state, place);
  if (reason)
    return { type: 'blocked', reason, way: wayToReach(state, place), drone: droneLook(state, place) };
  if (place.state === 'Detected')
    return {
      type: 'trip',
      plan: tripPlan(state, place, choice, teamWorth),
      drone: droneLook(state, place),
    };
  return { type: 'build', offers: outpostOffers(state, place) };
}

/** A place somebody could go to, or already lives at. */
export function placeScreen(state, place, choice, teamWorth) {
  const isOurs = place.state === 'Exploited';
  const outpost = isOurs ? outpostAt(state, place.id) : null;
  const action = actionFor(state, place, outpost, choice, teamWorth);
  const canGo = action.type === 'trip';
  const needsTeam = canGo || action.type === 'rescue';
  return {
    id: place.id,
    name: place.name,
    title: PLACE_NAMES[place.kind],
    picture: isOurs && !place.won ? 'Habitat1' : PLACE_PICTURES[place.kind],
    ...describe(place, outpost, buildingAt(state, place.id)),
    isFilmed: Boolean(place.charted) && canGo && place.kind !== 'Spot',
    isPicking: choice.isPicking,
    seats: canGo && {
      team: `${choice.team.size}/${state.vehicle.seats}`,
      escort: `${choice.escort.size}/${state.kit.seats}`,
    },
    picker: choice.isPicking && needsTeam ? teamPicker(state, choice, teamWorth, canGo) : null,
    guardPost: outpost ? guardPost(state, outpost) : null,
    action,
  };
}

/** Somebody or something moving across the map. */
export function travellerScreen(place) {
  const { kind, name, left } = place;
  if (kind === 'Raiders')
    return {
      title: 'Raiders',
      name,
      picture: 'RaidRover',
      text: left ? `Here in ${sols(left)}` : 'Almost here',
      isThreat: true,
    };
  const arrival = kind === 'TeamDrone' ? `Reports back in ${sols(left)}` : `${sols(left)} to go`;
  return {
    title: PLACE_NAMES[kind],
    name,
    picture: { TeamFly: 'Hopper', TeamDrone: 'Drone' }[kind] || 'Rover',
    text: left ? arrival : 'Almost there',
    isThreat: false,
  };
}

export const placeById = (state, id) => placesOnMap(state).find((place) => place.id === id);

function placeStatus(state, place) {
  if (tripTo(state, place.id)) return { status: 'Team there' };
  if (place.outposts.length) return { status: 'Build here' };
  return place.state === 'Surveyed' ? { status: 'Visited' } : { fuel: place.fuel, isWalk: place.walk };
}

/** Places somebody could go or build, nearest first within each kind. */
export function destinations(state) {
  const visible = visiblePlaces(state);
  const reachable = visible
    .filter((p) => p.reachable && p.state !== 'Exploited' && !NOT_A_DESTINATION.test(p.kind))
    .sort((a, b) => a.fuel - b.fuel);
  const toRow = (place) => ({
    id: place.id,
    kind: place.kind,
    title: PLACE_NAMES[place.kind],
    name: place.name,
    ...placeStatus(state, place),
  });
  const buildable = reachable.filter((p) => p.outposts.length);
  const unvisited = reachable.filter((p) => !p.outposts.length);
  const byKind = MAP_FILTERS.slice(1).map((filter) => ({
    title: filter[0] === 'Bases' ? 'Marked' : filter[1],
    places: unvisited.filter((p) => kindsIn(filter).includes(p.kind)).map(toRow),
  }));
  return {
    groups: [{ title: 'Ready to build on', places: buildable.map(toRow) }, ...byKind].filter(
      (group) => group.places.length,
    ),
    tooFar: visible.filter((p) => !p.reachable && p.state === 'Detected').length,
  };
}
