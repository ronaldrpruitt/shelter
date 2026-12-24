// Who works where: the job each person has, and every building with whoever is in it.
import { ORDER, SKILL, SKILLS, SKILL_FOR_BUILDING } from '../content/people.js';
import { inText } from './outposts.js';

/** What it says for a job that is not in a building. Anybody not here and not in a building has none. */
const JOB_BY_ORDER = {
  [ORDER.guard]: 'In security',
  [ORDER.repairs]: 'Does repairs',
  [ORDER.workshop]: 'Builds in the workshop',
};

/** In words, or empty for somebody with nothing to do. */
export function jobOf(state, person) {
  const mine = state.outposts.find((o) => o.staff.includes(person.name));
  if (mine) return `Works at the ${inText(mine)}`;
  if (person.order === ORDER.guard) return JOB_BY_ORDER[ORDER.guard];
  const building = state.modules.find((m) => m.staff.includes(person.name));
  if (building) return `Works in the ${building.name.toLowerCase()}`;
  if (JOB_BY_ORDER[person.order]) return JOB_BY_ORDER[person.order];
  if (person.doing === 'Maintenance') return JOB_BY_ORDER[ORDER.repairs];
  return person.doing === 'Idle' ? '' : 'Busy';
}

/** Really nothing to do. Whoever is on repairs is busy, even when nobody told them to be. */
export const isUnassigned = (state, person) =>
  person.free && !person.infirm && person.doing === 'Idle' && !jobOf(state, person);

/** Who is missed least comes first: nothing to do, then repairs, then everybody else. */
const howMissed = ({ job }) => ['', JOB_BY_ORDER[ORDER.repairs]].indexOf(job) + 1 || 3;

/** Who could go into a building: whoever is missed least first, then the best at it. */
export function staffChoices(state, building) {
  const skill = SKILL_FOR_BUILDING[building.kind] ?? SKILL.building;
  return state.crew
    .filter((c) => c.free && !c.infirm && !building.staff.includes(c.name))
    .map((c) => ({
      id: c.id,
      name: c.name,
      level: c.levels[skill],
      icon: SKILLS[skill][1],
      job: jobOf(state, c),
    }))
    .sort((a, b) => howMissed(a) - howMissed(b) || b.level - a.level);
}

/** Two of a kind get a number behind the name. */
export const numbered = (list) =>
  list.map((building) => {
    const alike = list.filter((other) => other.name === building.name);
    return { building, name: building.name + (alike.length > 1 ? ` ${alike.indexOf(building) + 1}` : '') };
  });

export function workRow({ building, name }, openPlaces) {
  const { id, ok, staff, slots } = building;
  let note = staff.join(', ') || 'Nobody';
  if (!ok) note = 'Broken';
  else if (!openPlaces && staff.length < slots) note = 'Nothing to study right now';
  return {
    go: ok && openPlaces ? `sendInto|${id}` : `open|module|${id}`,
    name,
    note,
    count: `${staff.length} of ${slots}`,
    openPlaces,
    isEmpty: ok && openPlaces > 0 && !staff.length,
  };
}

export const outpostRow = (outpost) => ({
  go: `${outpost.silent ? 'open|map' : 'visit'}|${outpost.site}`,
  name: outpost.name,
  note: outpost.silent ? 'Nobody can reach it' : outpost.staff.join(', ') || 'Nobody',
  count: `${outpost.staff.length} of ${outpost.slots}`,
  isEmpty: !outpost.staff.length && !outpost.silent,
});

/** The emptiest first. */
export const byNeed = (a, b) => b.isEmpty - a.isEmpty || (b.openPlaces || 0) - (a.openPlaces || 0);

/** For example ["Storage", "Shelter ×6"]. */
export function inShort(names) {
  const counts = new Map();
  for (const name of names) counts.set(name, (counts.get(name) || 0) + 1);
  return [...counts].map(([name, count]) => (count > 1 ? `${name} ×${count}` : name));
}
