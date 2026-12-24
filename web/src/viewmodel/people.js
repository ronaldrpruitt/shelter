// People: what they are doing, where they are, and what can be asked of them.
import {
  GEAR_NAMES,
  MOST_TALENTS,
  ORDER,
  ROBOT_GEAR_NAMES,
  SKILL,
  SKILLS,
  TALENTS,
} from '../content/people.js';
import { personalityOf } from '../content/personalities.js';
import {
  amountOf,
  gangById,
  guards,
  hasWorking,
  missionOf,
  needsBeds,
  openPlacesIn,
  rivalById,
  standingRivals,
} from './colony.js';
import { asLabel, sols } from './format.js';
import { approvalCard } from './approval.js';
import { gunOffer, gunsLink } from './guns.js';
import { humanoidCard } from './humanoids.js';
import { isUnassigned } from './jobs.js';
import { missionsOnTheRoad } from './map-places.js';
import { inText } from './outposts.js';

const DUTY_NAMES = {
  Maintenance: 'Repairs',
  Idle: 'Off duty',
  Security: 'On patrol',
  Deployment: 'On a trip',
  Mission: 'On a mission',
  Captive: 'Held prisoner',
  OutpostGuard: 'Guarding an outpost',
};
const VETERAN_LEVEL = 3;
const MOST_CANDIDATES = 12;

export function dutyOf(person) {
  if (person.infirm) return `${person.humanoid ? 'Being repaired' : 'Hurt'}, ${sols(person.infirm)}`;
  if (person.humanoid && person.doing === 'Idle') return 'Charging';
  return DUTY_NAMES[person.doing] || person.doing;
}

/** The mine or other place away from home where somebody works. */
const workplaceOf = (state, person) =>
  person.doing === 'Outpost' && state.outposts.find((o) => o.staff.includes(person.name));

/** In words: "At the workshop", "Guarding the ice mine", "Away at Vostok". */
export function whereabouts(state, person) {
  const mission = missionOf(state, person.id);
  const prey = mission && gangById(state, mission.rival);
  if (prey) return `After ${prey.name}`;
  if (mission) return `Away at ${rivalById(state, mission.rival)?.name || 'an outpost'}`;
  const watched = person.watching && state.outposts.find((o) => o.id === person.watching);
  if (watched) return `Guarding the ${inText(watched)}`;
  const mine = workplaceOf(state, person);
  if (mine) return `Working at the ${inText(mine)}`;
  const building = state.modules.find((m) => m.id === person.at);
  if (building) return `At the ${building.name.toLowerCase()}`;
  return person.doing === 'Security' ? 'On patrol' : dutyOf(person);
}

/** Where to look for somebody: a place on the map (with a second best), or a building at home. */
export function findPerson(state, person) {
  const mission = missionOf(state, person.id);
  if (mission) {
    const index = missionsOnTheRoad(state).indexOf(mission);
    return { map: index >= 0 ? `out-${index}-${mission.rival}` : mission.rival, orElse: mission.rival };
  }
  const trip = state.trips.find((t) => t.ids.includes(person.id));
  if (trip) return { map: trip.site };
  if (person.heldBy) return { map: person.heldBy };
  const outpost = state.outposts.find(
    (o) => o.site && (o.staff.includes(person.name) || o.id === person.watching),
  );
  return outpost ? { map: outpost.site } : { building: person.at };
}

/** Who could join security, best first. */
export function securityCandidates(state) {
  const skill = SKILL.combat;
  return {
    order: ORDER.guard,
    skill,
    people: state.crew
      .filter((c) => c.free && !c.infirm && c.order !== ORDER.guard)
      .sort((a, b) => b.levels[skill] - a.levels[skill])
      .slice(0, MOST_CANDIDATES),
  };
}

const inSecurity = (person) => person.order === ORDER.guard;

/** Next to the card about robots, so they are easy to find. */
const robotsFirst = (a, b) => b.humanoid - a.humanoid;

/** Places at the base with nobody in them. */
export const openJobs = (state) => state.modules.reduce((sum, m) => sum + openPlacesIn(state, m), 0);

function headcount(state) {
  const jobs = openJobs(state);
  return [
    `${state.crew.length - state.humanoids.count} people`,
    needsBeds(state) && `${state.waiting - state.bunks} waiting for a bunk`,
    jobs && `${jobs} job${jobs > 1 ? 's' : ''} with nobody to do ${jobs > 1 ? 'them' : 'it'}`,
  ]
    .filter(Boolean)
    .join(', ');
}

export function crewScreen(state) {
  return {
    summary: headcount(state),
    approval: approvalCard(state),
    humanoids: humanoidCard(state),
    skills: SKILLS,
    people: state.crew
      .map((person) => ({
        ...person,
        humanoid: Boolean(person.humanoid),
        inSecurity: inSecurity(person),
        isUnassigned: isUnassigned(state, person),
        status: whereabouts(state, person),
      }))
      .sort((a, b) => b.isUnassigned - a.isUnassigned || robotsFirst(a, b)),
  };
}

const WELL_GUARDED = 0.75;

function safetyText(catchOdds) {
  if (catchOdds > WELL_GUARDED) return 'Well guarded';
  if (catchOdds > 0.5) return 'Fairly safe';
  return catchOdds > 0.25 ? 'Easy to sneak into' : 'Wide open';
}

export function securityScreen(state) {
  const onDuty = guards(state);
  return {
    safety: {
      text: safetyText(state.catchOdds),
      share: state.catchOdds,
      hint:
        state.catchOdds > WELL_GUARDED
          ? ''
          : 'More guards, a sensor mast or a wall make it harder to sneak in.',
    },
    prisoners: {
      count: state.locked.length,
      earns: state.locked.length * state.prisonerWork,
      what: state.prisonersDig.toLowerCase(),
    },
    mostGuards: state.mostGuards,
    guns: gunsLink(state),
    guards: onDuty.map((person) => ({
      ...person,
      status: `${person.levels[SKILL.combat] >= VETERAN_LEVEL ? 'Veteran. ' : ''}${whereabouts(state, person)}`,
    })),
    candidates: onDuty.length < state.mostGuards ? securityCandidates(state) : null,
  };
}

/** Why a button is grey, when it is the price. */
const shortOf = (state, cost) => {
  const missing = Math.ceil(cost - amountOf(state, 'Materials'));
  return missing > 0 ? `You need ${missing} more materials` : '';
};

/** Better gear: what is next, what it costs, and what is in the way. */
function gearOffer(state, person) {
  const tier = Math.min(person.weapon, person.armour);
  const names = person.humanoid ? ROBOT_GEAR_NAMES : GEAR_NAMES;
  if (tier >= state.kit.max)
    return { title: names[tier], note: 'They wear it. There is nothing better', isOwned: true };
  const cost = state.kit.cost[tier];
  const needsBarracks = tier > 0 && !hasWorking(state, 'Barracks');
  return {
    go: `kit|${person.id}|gear`,
    title: `Better gear, ${tier + 1} of ${state.kit.max}`,
    note: [names[tier + 1], needsBarracks ? 'Needs a barracks' : shortOf(state, cost)]
      .filter(Boolean)
      .join('. '),
    cost,
    disabled: needsBarracks || amountOf(state, 'Materials') < cost,
  };
}

/** Only for robots: they fly where others drive. */
function jetpackOffer(state, person) {
  if (!person.humanoid) return [];
  const cost = state.kit.jet;
  if (person.jet)
    return [
      {
        title: 'Jetpack',
        note: `Flies far trips, ${state.kit.jetFuel} fuel each`,
        isOwned: true,
      },
    ];
  const needsBay = !state.testing && !hasWorking(state, 'RobotBay');
  return [
    {
      go: `kit|${person.id}|jet`,
      title: 'Jetpack',
      note: needsBay
        ? 'Needs a robot bay'
        : shortOf(state, cost) || 'Far trips without the rover, and home sooner',
      cost,
      disabled: needsBay || amountOf(state, 'Materials') < cost,
    },
  ];
}

/** What they could learn next, or why nobody can teach them now. Whoever knows three things has no room for more. */
function lessonOffers(state, person) {
  if (person.talents.length >= MOST_TALENTS) return [];
  return TALENTS.map(([key, title, does], index) => ({
    go: `kit|${person.id}|${key}`,
    title,
    note: does,
    cost: state.kit.train,
    disabled: Boolean(person.noLesson),
    index,
  })).filter(({ index }) => !person.talents.includes(index));
}

const talentsOf = (person) =>
  person.talents.map((index) => ({
    title: TALENTS[index][1],
    note: TALENTS[index][2],
  }));

/** Places of yours a guard could look after. */
function guardPosts(state, person) {
  if (!person.free && !person.watching) return [];
  const posts = state.outposts
    .filter((o) => o.site && o.slots && !o.silent && o.id !== person.watching)
    .map((o) => ({
      go: `sendGuard|${person.id}|${o.id}`,
      title: `Guard the ${inText(o)}`,
      note: o.guards.length ? `${o.guards.length} there now` : 'Nobody on guard',
      disabled: o.guards.length >= 2,
    }));
  const home = {
    go: `callHome|${person.id}`,
    title: 'Back to the base',
    note: 'Guard it from home',
  };
  const spot = {
    go: `pickOne|${person.id}|card`,
    title: 'Guard a spot',
    note: 'Then tap the ground',
  };
  return person.watching ? [home, ...posts] : [spot, ...posts];
}

/** A robot nobody gave a job does everything, and drops its tools when raiders come. */
const ROBOT_ON_AUTO = {
  order: ORDER.auto,
  title: 'A bit of everything',
  note: 'Works, repairs, and fights in raids',
};

const ASSIGNMENTS = [
  { order: ORDER.auto, title: 'Where needed', note: 'They pick the most useful job' },
  { order: ORDER.workshop, title: 'Workshop', note: 'Builds everything' },
  { order: ORDER.repairs, title: 'Repairs', note: 'Keeps things running' },
  { order: ORDER.outpost, title: 'Outposts', note: 'Works in a mine' },
];

/** What anybody who fights can be given: better gear, and lessons in either skill. */
const improvements = (state, person) => [
  gearOffer(state, person),
  ...(inSecurity(person) ? gunOffer(state, person) : []),
  ...jetpackOffer(state, person),
];

function workerActions(state, person) {
  const isFull = guards(state).length >= state.mostGuards;
  const hasOutposts = state.outposts.some((o) => o.slots);
  const building = person.order === ORDER.stay && state.modules.find((m) => m.id === person.at);
  const fixedPost = { title: building?.name, note: 'Stays there', go: '', isCurrent: true };
  const everyJob = person.humanoid ? [ROBOT_ON_AUTO, ...ASSIGNMENTS.slice(1)] : ASSIGNMENTS;
  const assignments = everyJob
    .filter((job) => job.order !== ORDER.outpost || hasOutposts)
    .map((job) => ({ ...job, go: `order|${person.id}|${job.order}`, isCurrent: job.order === person.order }));
  const security = {
    go: `order|${person.id}|${ORDER.guard}`,
    title: 'Security',
    note: isFull ? `You have ${state.mostGuards}, the most there can be` : 'Guards, fights, and works unseen',
    disabled: isFull,
  };
  return {
    assignments: [...(building ? [fixedPost] : []), ...assignments, security],
    training: person.humanoid ? improvements(state, person) : [],
  };
}

/** The neighbour somebody would most likely be sent to. */
function quietWorkOffer(state, person) {
  const rivals = standingRivals(state).filter((r) => r.treaty !== 'Allied');
  const worst = rivals.sort((a, b) => a.relation - b.relation)[0];
  if (!worst || !person.free) return [];
  return [
    {
      go: `open|map|${worst.id}|spy`,
      title: 'Go to a neighbour',
      note: 'Scout, steal, sabotage',
    },
  ];
}

const homeOffer = ({ id }, mine) => ({
  go: `bringHome|${id}`,
  title: 'Bring them home',
  note: mine.silent ? 'Nobody can reach them. Send help first' : 'They help at the base again',
  disabled: mine.silent,
});

/** One person or robot: who they are, what they are doing, and only what makes sense for them. */
export function personScreen(state, id) {
  const person = state.crew.find((c) => c.id === id);
  if (!person) return null;
  const screen = {
    person,
    status: `${whereabouts(state, person)}. ${personalityOf(person).name}${person.from ? `, from ${person.from}` : ''}`,
    skills: SKILLS,
    inSecurity: inSecurity(person),
  };
  if (person.doing === 'Captive') return { ...screen, role: 'captive' };
  if (inSecurity(person))
    return {
      ...screen,
      role: 'security',
      posts: [...guardPosts(state, person), ...quietWorkOffer(state, person)],
      talents: talentsOf(person),
      lessons: lessonOffers(state, person),
      noLesson: asLabel(person.noLesson),
      training: improvements(state, person),
    };
  const mine = workplaceOf(state, person);
  // somebody at a mine can be given another job like anybody else
  const isBusy = (!person.free && !mine) || person.infirm;
  return {
    ...screen,
    role: 'worker',
    home: mine ? homeOffer(person, mine) : null,
    ...(isBusy ? {} : workerActions(state, person)),
  };
}
