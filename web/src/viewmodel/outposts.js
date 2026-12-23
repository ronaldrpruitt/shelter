// Your mines and other bases away from home.
import { ORDER } from '../content/people.js';
import { OUTPOST_ICONS, OUTPOST_TEXT } from '../content/places.js';
import { guards, outpostAt } from './colony.js';
import { listOf } from './format.js';

/** Who looks after a place, and what can be done about it. Nothing for places that need no guard. */
export function guardPost(state, outpost) {
  if (!outpost.slots || outpost.silent) return null;
  const isGuarded = outpost.guards.length > 0;
  const ours = guards(state);
  return {
    outpostId: outpost.id,
    isGuarded,
    title: isGuarded ? `${listOf(outpost.guards)} on guard` : 'Nobody on guard',
    note: isGuarded ? 'Spies and raiders think twice' : 'Workers cannot stop thieves or raiders',
    hasGuards: ours.length > 0,
    someoneIsFree: ours.some((c) => c.free && !c.infirm),
  };
}

const amounts = (makes, share) =>
  Object.entries(makes).map(([kind, amount]) => ({
    kind: kind === 'LifeSupport' ? 'Water' : kind,
    amount: Math.round(amount * share * 10) / 10,
  }));

/** What is dug or grown there with the people it has, as [{ kind, amount }]. */
export const outputOf = ({ makes, slots, staff }) => amounts(makes, slots ? staff.length / slots : 1);

/** What one more person there brings in. */
export const perWorker = ({ makes, slots }) => amounts(makes, 1 / Math.max(1, slots));

/** Nobody is there to do the work, so nothing comes of it. */
export const isIdle = ({ slots, staff }) => slots > 0 && !staff.length;

const standingOutposts = (state) => state.outposts.filter((o) => o.site);

function staffStatus(outpost) {
  if (outpost.heldBy) return { status: `Held by ${outpost.heldBy}`, isBad: true };
  if (outpost.silent) return { status: 'No contact', isBad: true };
  if (!outpost.slots) return { status: OUTPOST_TEXT[outpost.name] || '', isBad: false };
  if (!outpost.staff.length) return { status: 'Nobody works here', isBad: true };
  return { status: listOf(outpost.staff), isBad: false };
}

export const ownPlaces = (state) =>
  standingOutposts(state).map((outpost) => ({
    go: `${outpost.silent ? 'site' : 'visit'}|${outpost.site}`,
    icon: OUTPOST_ICONS[outpost.name] || 'home',
    name: outpost.name,
    makes: outpost.silent || isIdle(outpost) ? [] : outputOf(outpost),
    ...staffStatus(outpost),
  }));

/** Standing at one of your other places. */
export function visitScreen(state, siteId) {
  const outpost = outpostAt(state, siteId);
  if (!outpost) return null;
  const others = standingOutposts(state).filter((o) => !o.silent);
  const nextPlace = others[(others.indexOf(outpost) + 1) % others.length];
  const worksSomewhere = (person) => state.outposts.some((o) => o.staff.includes(person.name));
  const onTheWay = state.crew.find((c) => c.order === ORDER.outpost && !worksSomewhere(c));
  let staff = 'Nobody here';
  if (outpost.staff.length) staff = listOf(outpost.staff);
  else if (onTheWay) staff = `${onTheWay.name} is on the way`;
  const needsStaff = outpost.slots > outpost.staff.length && !onTheWay;
  return {
    name: outpost.name,
    text: OUTPOST_TEXT[outpost.name],
    makes: outputOf(outpost),
    staff: outpost.slots ? staff : '',
    outpostId: outpost.id,
    oneMore: needsStaff ? perWorker(outpost) : [],
    needsStaff,
    isIdle: needsStaff && !outpost.staff.length,
    guardPost: guardPost(state, outpost),
    nextSite: others.length > 1 ? nextPlace.site : null,
  };
}
