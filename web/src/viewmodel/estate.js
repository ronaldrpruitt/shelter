// Everything you own at once: each colony with its buildings, and whatever is being built, wherever that is.
import { ORDER } from '../content/people.js';
import { amountOf, openPlacesIn } from './colony.js';
import { percent, sols } from './format.js';
import { inShort, numbered, outpostRow, byNeed, workRow } from './jobs.js';
import { isIdle, workersAt } from './outposts.js';

export const HOME = 'Home base';

const plural = (count, word) => `${count} ${word}${count === 1 ? '' : 's'}`;

/** Whether it is a colony with buildings of its own, and not a mine or a relay. */
const isColony = (outpost) => Boolean(outpost.buildings);

const emptyAtHome = (state) =>
  state.modules.filter((m) => m.slots && !m.staff.length && openPlacesIn(state, m) > 0);
const emptyMines = (state) => state.outposts.filter((o) => o.site && !o.silent && isIdle(o));

function placeName(state, siteId) {
  if (!siteId) return HOME;
  const outpost = state.outposts.find((o) => o.site === siteId);
  return outpost ? outpost.name : 'Out on the map';
}

const progress = (share, left) => ({ share, percent: percent(share), left });

/** What the workshop at home makes, and what goes up at each of the others. */
function underWay(state) {
  const isMoving = state.fabrication > 0;
  const home = state.projects.map((project) => ({
    name: project.job === 'Upgrade' ? `${project.name}, upgrade` : project.name,
    where: placeName(state, project.site),
    go: project.site ? `open|map|${project.site}` : 'open|build',
    ...progress(
      project.progress,
      project.sols != null && (isMoving || project.rushed) ? sols(project.sols) : 'Waiting for a builder',
    ),
  }));
  const away = state.outposts
    .filter((o) => o.work)
    .map((o) => ({
      name: o.work,
      where: o.name,
      go: `visit|${o.site}`,
      ...progress(Math.max(0, 1 - o.workLeft / o.workSols), sols(o.workLeft)),
    }));
  return [...home, ...away].sort((a, b) => b.share - a.share);
}

const MOST_KINDS = 9;

/** The home base has dozens: what there is most of, and how many more. Everything is under "Who works where". */
function shortList(names) {
  if (names.length <= MOST_KINDS + 1) return names;
  const count = (name) => Number(/×(\d+)$/.exec(name)?.[1] || 1);
  const most = [...names].sort((a, b) => count(b) - count(a)).slice(0, MOST_KINDS);
  return [...most, `${names.length - MOST_KINDS} more kinds`];
}

function homeCard(state, work) {
  const empty = emptyAtHome(state).length;
  return {
    go: 'estateTab|work',
    name: HOME,
    note: `${plural(state.crew.length, 'person').replace('persons', 'people')} and robots`,
    trouble: empty ? `${empty} empty` : '',
    buildings: shortList(inShort(state.modules.filter((m) => m.kind !== 'Wall').map((m) => m.name))),
    building: work.filter((job) => job.where === HOME).length,
  };
}

function colonyCard(outpost, work) {
  const broken = outpost.buildings.filter((b) => b.down).length;
  const isUnguarded = !outpost.silent && !outpost.guards.length;
  let trouble = isUnguarded ? 'No guard' : '';
  if (broken) trouble = `${broken} damaged`;
  if (outpost.silent) trouble = 'No contact';
  return {
    go: `${outpost.silent ? 'open|map' : 'visit'}|${outpost.site}`,
    name: outpost.name,
    note: `${workersAt(outpost)} at work`,
    trouble,
    buildings: inShort([...outpost.buildings.map((b) => b.name), ...(outpost.rail ? ['Rail line'] : [])]),
    building: work.filter((job) => job.where === outpost.name).length,
  };
}

function cityCard({ city, credits }) {
  const go = 'open|city';
  if (!city.founded)
    return { go, name: 'Found a city', note: city.whyNot || 'Together with your partners', buildings: [] };
  const note = city.open ? `${city.people} people · ${credits} credits` : `Opens in ${sols(city.opensIn)}`;
  return {
    go,
    name: city.name,
    note,
    trouble: city.runDown ? 'Run down' : '',
    buildings: city.places,
    building: city.work ? 1 : 0,
  };
}

function overview(state) {
  const work = underWay(state);
  const standing = state.outposts.filter((o) => o.site);
  return {
    work,
    colonies: [
      homeCard(state, work),
      ...standing.filter(isColony).map((o) => colonyCard(o, work)),
      cityCard(state),
    ],
    mines: standing
      .filter((o) => !isColony(o))
      .map(outpostRow)
      .sort(byNeed),
  };
}

function whoWorksWhere(state) {
  const places = numbered(state.modules.filter((m) => m.slots));
  const alone = state.modules.filter((m) => !m.slots && m.kind !== 'Wall');
  return {
    buildings: places.map((place) => workRow(place, openPlacesIn(state, place.building))).sort(byNeed),
    alone: inShort(alone.map((m) => m.name)).join(', '),
  };
}

/** How many places stand empty that somebody could work in. */
export const emptyPlaces = (state) => emptyAtHome(state).length + emptyMines(state).length;

/** The colony shares people out between buildings only with this much food in store, as in the rules. */
const ENOUGH_FOOD_SOLS = 25;

const PINNED = [ORDER.stay, ORDER.repairs, ORDER.workshop];
const isPinned = (person) => person.free && !person.infirm && PINNED.includes(person.order);

/** Why places are empty although everybody has a job. */
export function whyEmpty(state) {
  const empty = emptyPlaces(state);
  const eaters = state.crew.filter((c) => !c.humanoid).length;
  if (amountOf(state, 'Food') < eaters * ENOUGH_FOOD_SOLS)
    return 'Everybody has a job. Food comes first, so these fill once more is in store.';
  return `Everybody has a job. You need ${empty === 1 ? 'one more person' : 'more people'}.`;
}

function staffing(state) {
  const empty = emptyPlaces(state);
  if (!empty) {
    const isLabWaiting = state.modules.some((m) => m.kind === 'Laboratory' && !m.staff.length);
    const labs = 'The lab fills when there is something to study.';
    return {
      title: 'No place is short of people',
      text: isLabWaiting ? labs : 'People go where they are needed by themselves.',
    };
  }
  const canFill = state.crew.some(isPinned);
  const text = canFill ? 'Some people are fixed to one job. This lets them move.' : whyEmpty(state);
  return { title: `${plural(empty, 'place')} with nobody`, text, isShort: true, canFill };
}

export function estateScreen(state, tab) {
  return {
    tab,
    staffing: staffing(state),
    ...(tab === 'work' ? whoWorksWhere(state) : overview(state)),
  };
}
