// Questions about the state of the colony that several screens ask. Pure functions: state in, answer out.
import { ORDER, SKILL } from '../content/people.js';
import { MISSION } from '../content/rivals.js';

export const resource = (state, name) => state.resources.find((r) => r.name === name);

export const amountOf = (state, name) => resource(state, name)?.amount || 0;

export const perSol = (stock) => stock.ledger.reduce((total, line) => total + line.perSol, 0);

export const buildingsOf = (state, kind) => state.modules.filter((m) => m.kind === kind);

export const hasBuilding = (state, kind) => state.modules.some((m) => m.kind === kind);

export const hasWorking = (state, kind) => state.modules.some((m) => m.kind === kind && m.ok);

export const guards = (state) => state.crew.filter((c) => c.order === ORDER.guard);

/** The team that is on its way to a place, or on its way back from it. */
export const tripTo = (state, siteId) => state.trips.find((trip) => trip.site === siteId);

/** Fit to go outside, and not already busy somewhere. */
export const canLeave = (person) => person.eva && person.free;

/** Whoever in security is free and best at working unseen. */
export const bestAgent = (state) =>
  guards(state)
    .filter(canLeave)
    .sort((a, b) => b.levels[SKILL.spying] - a.levels[SKILL.spying])[0];

export const missionOf = (state, personId) => state.missions.find((m) => m.ids.includes(personId));

/** Everybody away on a job that ends soon. A manhunt can take a season, and the colony goes on without it. */
export const teamsAway = (state) => state.missions.filter((m) => m.kind !== MISSION.manhunt);

export const personNamed = (state, id) => state.crew.find((c) => c.id === id)?.name;

export const rivalById = (state, id) => state.rivals.find((r) => r.id === id);

/** Outlaws whose camp we have found. */
export const gangById = (state, id) => state.gangs.find((g) => g.id === id);

export const standingRivals = (state) => state.rivals.filter((r) => !r.beaten);

/** The outpost built on this spot of the map. */
export const outpostAt = (state, siteId) => state.outposts.find((o) => o.site === siteId);

/** The outpost being built there, if one is. */
export const buildingAt = (state, siteId) => state.projects.find((p) => p.site === siteId);

export const beforeContact = (state) => state.phase === 'Blackout';

/** How a neighbour stands towards you, for the colour of their pin and dot. */
export function stance(rival) {
  if (rival.war || rival.relation < -8) return 'foe';
  return rival.treaty !== 'None' || rival.relation >= 18 ? 'friend' : 'fair';
}

/** Every neighbour still standing, as the tabs of a screen. */
export const rivalTabs = (state, currentId) =>
  standingRivals(state).map((rival) => ({
    id: rival.id,
    name: rival.name,
    stance: stance(rival),
    isCurrent: rival.id === currentId,
  }));

/** Robots need no beds, so more only matter when newcomers do not fit in the free ones. */
export const needsBeds = (state) => state.waiting > state.bunks;

/** How many more could work in a building now. A lab is only waited for when there is something to study. */
export const openPlacesIn = (state, { ok, kind, slots, staff }) =>
  ok && (kind !== 'Laboratory' || state.science.finds.length) ? Math.max(0, slots - staff.length) : 0;
