// Who can go and farm.
import { ORDER, SKILL } from '../../content/people.js';
import { resource } from '../colony.js';

const THIN_SOLS = 30;
const DESPERATE_SOLS = 12;
const NOT_AVAILABLE = 0;

/** How much somebody would be missed where they are. */
function costOfLeaving(state, person) {
  if (person.infirm) return NOT_AVAILABLE;
  const outpost = state.outposts.find((o) => o.staff.includes(person.name));
  if (outpost) return outpost.makes.Water ? 5 : 4;
  if (!person.free || !/Idle|Maintenance/.test(person.doing)) return NOT_AVAILABLE;
  return { [ORDER.auto]: 1, [ORDER.outpost]: 1, [ORDER.repairs]: 2 }[person.order] || NOT_AVAILABLE;
}

/** Guards help only when the stores are thin: the newest first, and somebody always stays. */
function guardsToSpare(state) {
  const solsLeft = Math.min(...['Food', 'Water'].map((name) => resource(state, name).sols ?? 99));
  if (solsLeft >= THIN_SOLS) return [];
  const onDuty = state.crew
    .filter((c) => c.order === ORDER.guard && c.free && !c.infirm && /Security|Idle/.test(c.doing))
    .sort((a, b) => a.levels[SKILL.combat] - b.levels[SKILL.combat]);
  const staying = solsLeft < DESPERATE_SOLS ? 1 : 2;
  return onDuty.slice(0, Math.max(0, onDuty.length - staying));
}

/** Least missed first; miners come home for it, the ore before the ice. */
export function possibleFarmers(state) {
  const cost = (person) => costOfLeaving(state, person);
  const candidates = [
    ...state.crew.filter((c) => cost(c) > 0).sort((a, b) => cost(a) - cost(b)),
    ...guardsToSpare(state),
  ];
  // somebody has to keep the lights on: farms without power grow nothing
  const repairing = state.crew.filter((c) => c.doing === 'Maintenance' && !c.infirm);
  if (repairing.length > 1) return candidates.filter((c) => c !== repairing.at(-1));
  return candidates.filter((c) => c.doing !== 'Maintenance');
}

const hasFreePlace = (building) => building.staff.length < building.slots;

/** A greenhouse stands half empty, and somebody could work in it. */
export const couldFarmMore = (state) =>
  state.modules.some((m) => m.kind === 'Greenhouse' && m.ok && hasFreePlace(m)) &&
  possibleFarmers(state).length > 0;
