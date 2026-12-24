// A neighbour: how they feel, what they would trade, and what could be done to them.
import { CHARACTER_NAMES } from '../content/leaders.js';
import { DECLARE_WAR, MISSION, MISSION_TEXT, TEMPERS } from '../content/rivals.js';
import { SKILL } from '../content/people.js';
import { leaderName } from './leaders.js';
import { amountOf, canLeave, guards, bestAgent, rivalTabs } from './colony.js';
import { asLabel, capitalize, listOf, sols } from './format.js';
import { securityCandidates } from './people.js';
import { agentCandidates, oddsText, quietJobs, quietRisk } from './quiet-work.js';
import { targetText } from './targets.js';
import { attackerFacts } from './siege.js';
import { teamCandidates, withOneChanged } from './place.js';
import { DISLIKE, biddingText, friendlyChoices, hostileChoices, tradeHint } from './talks.js';

const WEAK_SPOT_INTEL = 3;
const GUARDS_FOR_ATTACK = 3;
const MOST_ATTACKERS = 6;
const MOST_HELPERS = 2;
const NOTICEABLE_GAIN = 0.03;

export function moodText(rival) {
  if (rival.grudge) return 'Hates you, no deals';
  if (rival.war) return 'At war with you';
  if (rival.treaty === 'Allied') return 'Your ally';
  if (rival.treaty === 'Peace') return `At peace, ${sols(rival.peaceLeft)}`;
  if (rival.relation < -30) return 'Hates you';
  if (rival.relation < DISLIKE) return 'Hostile';
  if (rival.trading) return 'Trading with you';
  return rival.relation < 18 ? 'Neutral' : 'Friendly';
}

/** What another visit would be good for. */
function scoutingAdvice({ seenAgo }, foundWeakSpot, isKnown) {
  const age = seenAgo ? `Seen ${sols(seenAgo)} ago. ` : '';
  if (!isKnown) return 'You know nothing about them yet. Scout them to find out.';
  if (!foundWeakSpot) return `${age}Scout them to learn more.`;
  return seenAgo ? `${age}Scout them again to bring this up to date.` : 'Up to date.';
}

function factsAbout(rival) {
  const isStudied = rival.temper || rival.intel;
  const foundWeakSpot = rival.intel > WEAK_SPOT_INTEL;
  const facts = [
    { label: 'People', value: rival.people },
    { label: 'Soldiers', value: rival.strength },
    {
      label: 'Buildings',
      value: rival.buildings?.map((b) => capitalize(b.toLowerCase())).join(', '),
    },
    { label: 'Their mood', value: isStudied ? TEMPERS[rival.temper] : null },
    {
      label: leaderName(rival),
      value: foundWeakSpot ? CHARACTER_NAMES[rival.leader.character] : null,
    },
    { label: 'Weak spot', value: foundWeakSpot ? 'Found. Every job is easier' : null },
  ];
  const isKnown = facts.some(({ value }) => value != null);
  return { advice: scoutingAdvice(rival, foundWeakSpot, isKnown), facts: isKnown ? facts : [] };
}

/** Only the first sentence of a refusal: there is no room for more on a button. */
const firstSentence = (text) => (text || '').replace(/\. .*|\.$/, '');

function favours(rival) {
  if (rival.treaty !== 'Allied') return null;
  const refusal = (reason) => (rival.helpIn ? `Again in ${sols(rival.helpIn)}` : firstSentence(reason));
  const soldiers = rival.lent
    ? `${rival.lentMen} here for ${sols(rival.lent)}`
    : refusal(rival.noMen) || `${rival.men} of theirs, 25 sols`;
  return {
    owed: rival.owed,
    choices: [
      {
        go: `askHelp|${rival.id}|1`,
        title: 'Borrow soldiers',
        note: soldiers,
        disabled: Boolean(rival.noMen),
      },
      {
        go: `askHelp|${rival.id}|0`,
        title: 'Ask for supplies',
        note: refusal(rival.noGoods) || `They would send ${rival.helpWith.toLowerCase()}`,
        disabled: Boolean(rival.noGoods),
      },
    ],
  };
}

const NO_DEALS =
  'They hate you and want nothing to do with you. Only once fighting you has cost them enough will they listen.';

const talkPart = (state, rival) =>
  rival.grudge
    ? { choices: hostileChoices(rival), intro: NO_DEALS }
    : {
        choices: friendlyChoices(state, rival),
        intro: biddingText(rival),
        hint: tradeHint(rival),
        favours: favours(rival),
      };

function spyPart(state, rival, forecast) {
  const isStaffed = guards(state).length > 0;
  const nextBack = Math.min(...state.missions.map((m) => m.sols ?? Infinity));
  return {
    drone: state.drones.pads
      ? {
          go: `fly|${rival.id}`,
          title: 'Fly a drone over',
          note: state.drones.ready ? 'No risk to people' : 'No drone ready',
          disabled: !state.drones.ready,
        }
      : null,
    pilot: state.drones.ready
      ? { go: `pilot|${rival.id}`, title: 'Fly it yourself', note: 'See their base up close' }
      : null,
    jobs: quietJobs(state, rival, forecast),
    backIn: Number.isFinite(nextBack) ? nextBack : null,
    candidates: isStaffed ? null : securityCandidates(state),
    hasTreaty: rival.treaty !== 'None',
  };
}

const isTheirFault = ({ fault }) => fault === 'they';

function attackPart(state, rival) {
  const captive = state.crew.find((c) => c.heldBy === rival.id);
  const count = guards(state).length;
  const isTooFew = count < GUARDS_FOR_ATTACK;
  return {
    captiveName: captive?.name,
    rescue: [
      {
        go: 'ransom',
        title: 'Pay',
        note: `${state.ransom} materials`,
        disabled: amountOf(state, 'Materials') < state.ransom,
      },
      { go: `work|${MISSION.rescue}`, title: 'Send a rescue', note: 'One person, or a team' },
    ],
    war: rival.war
      ? []
      : [
          {
            go: `work|${DECLARE_WAR}`,
            title: MISSION_TEXT[DECLARE_WAR].name,
            note: isTheirFault(rival) ? 'They attacked you first' : 'The others will not like it',
          },
        ],
    attack: {
      go: `work|${MISSION.attack}`,
      title: MISSION_TEXT[MISSION.attack].name,
      note: isTooFew
        ? `Needs ${GUARDS_FOR_ATTACK} in security. You have ${count}`
        : `${count} of yours, against ${rival.strength ?? '?'}`,
      disabled: isTooFew,
    },
  };
}

const PARTS = {
  about: (state, rival) => factsAbout(rival),
  talk: talkPart,
  spy: spyPart,
  attack: attackPart,
};

/** The part somebody most likely wants to see first. */
function likelyPart(state, rival) {
  if (rival.war || state.crew.some((c) => c.heldBy === rival.id)) return 'attack';
  return rival.relation < DISLIKE ? 'spy' : 'talk';
}

/** Why no drone can help them now, or nothing. */
function whyNoArmedDrone({ drones }) {
  if (!drones.pads) return 'Needs a drone pad';
  if (!drones.armed) return 'Give somebody a weapon first';
  return drones.ready ? '' : 'No drone ready';
}

/** Sent by itself, or flown by the player. */
function droneHelp(state, rival) {
  const refusal = whyNoArmedDrone(state);
  const isGrounded = Boolean(refusal);
  return [
    {
      go: `pilot|${rival.id}`,
      title: 'Fly the drone yourself',
      note: refusal || 'A gun and four missiles. Mind their buildings',
      disabled: isGrounded,
    },
    {
      go: `fly|${rival.id}`,
      title: 'Send the drone',
      note: refusal || 'You may lose it',
      disabled: isGrounded,
    },
  ];
}

const rescueCall = (state, rival) => ({
  solsLeft: rival.distress,
  attacker: attackerFacts(state, rival),
  choices: [
    {
      go: `visit|${rival.id}`,
      title: 'Watch from a drone',
      note: state.drones.ready ? 'High up, so it is safe' : 'No drone ready',
      disabled: !state.drones.ready,
    },
    { go: `work|${MISSION.help}`, title: 'Send security', note: 'By land or hopper' },
    ...droneHelp(state, rival),
  ],
});

export function rivalScreen(state, rival, requestedPart, forecast) {
  const part = requestedPart || likelyPart(state, rival);
  let warning = '';
  if (rival.war) warning = rival.raidIn != null ? `Attack in ${sols(rival.raidIn)}` : 'They mean to attack';
  return {
    id: rival.id,
    tabs: rivalTabs(state, rival.id),
    mood: moodText(rival),
    isAtWar: rival.war,
    warning,
    trust: rival.relation,
    revoltLeft: rival.revolt || 0,
    distress: rival.distress == null ? null : rescueCall(state, rival),
    part,
    content: PARTS[part](state, rival, forecast),
  };
}

/** What a war with them would cost, before it is declared. */
export function warScreen(rival) {
  const { id, name, treaty, trading } = rival;
  const lost = [trading && 'trade', treaty === 'Peace' && 'peace', treaty === 'Allied' && 'your alliance'];
  return {
    rivalId: id,
    rivalName: name,
    ...MISSION_TEXT[DECLARE_WAR],
    costs: [
      lost.some(Boolean) && `It ends ${listOf(lost.filter(Boolean))} with ${name}.`,
      isTheirFault(rival)
        ? 'They attacked you first, so nobody will blame you.'
        : 'The other colonies will trust you less.',
    ].filter(Boolean),
  };
}

// ------------------------------------------------------------------ missions ---
const HOPPER = 2;
const isFight = (kind) => kind === MISSION.attack || kind === MISSION.help;
const isForTeam = (kind) => isFight(kind) || kind === MISSION.rescue;

/** Whoever goes when nobody has been picked yet. */
export function missionTeam(state, kind, chosen) {
  if (chosen) return chosen;
  if (!isFight(kind)) {
    const agent = bestAgent(state);
    return new Set(agent ? [agent.id] : []);
  }
  return new Set(
    guards(state)
      .filter(canLeave)
      .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat])
      .slice(0, kind === MISSION.attack ? MOST_ATTACKERS : MOST_HELPERS)
      .map((c) => c.id),
  );
}

function riskText(rival, kind, caught) {
  if (kind === MISSION.help) return '';
  if (kind !== MISSION.attack) return quietRisk(rival, kind, caught);
  return rival.war || isTheirFault(rival)
    ? 'They will know it was you.'
    : 'You are not at war. The other colonies will trust you less.';
}

/** Whether the hopper takes them, or why it does not. */
function hopperText({ vehicle }, kind, team) {
  if (kind !== MISSION.help || vehicle.tier < HOPPER) return '';
  if (vehicle.out || vehicle.readyIn) return 'The hopper is not ready, so they drive.';
  return team.size > vehicle.seats
    ? `The hopper seats ${vehicle.seats}. More than that have to drive.`
    : 'The hopper lands them right beside the fight.';
}

function sendButton(state, kind, team, refusal) {
  if (refusal) {
    const nobodyFree = !guards(state).some(canLeave);
    return { label: nobodyFree ? 'Nobody is free right now' : asLabel(refusal), disabled: true };
  }
  const names = state.crew.filter((c) => team.has(c.id)).map((c) => c.name);
  return { label: `Send ${names.length > 3 ? `${names.length} of them` : listOf(names)}`, disabled: false };
}

/** Whether taking somebody along, or leaving them, makes a difference. */
const gainForMission = (rival, kind, team, outlook, forecast) => (id) => {
  const changed = withOneChanged(team, id);
  if (!changed.size || !team.size) return [];
  const difference = Math.abs(outlook.odds - forecast(rival.id, kind, [...changed].join()).odds);
  return difference < NOTICEABLE_GAIN ? [] : ['Helps'];
};

export function missionScreen(state, rival, { missionKind: kind, team, building }, forecastAny) {
  const forecast = (id, job, crew) => forecastAny(id, job, crew, building || '');
  const screen = {
    rivalId: rival.id,
    rivalName: rival.name,
    kind,
    ...MISSION_TEXT[kind],
    isForTeam: isForTeam(kind),
    ...(building && { name: `Sabotage the ${building.toLowerCase()}`, about: targetText(building) }),
  };
  if (!guards(state).length) return { ...screen, candidates: securityCandidates(state) };
  const outlook = forecast(rival.id, kind, [...team].join());
  const pickTeam = () =>
    teamCandidates(guards(state), {
      chosen: team,
      skill: isFight(kind) ? SKILL.combat : SKILL.spying,
      gainOf: gainForMission(rival, kind, team, outlook, forecast),
    });
  return {
    ...screen,
    people: isForTeam(kind) ? pickTeam() : agentCandidates(state, rival, kind, team, forecast),
    most: outlook.most,
    odds: oddsText(outlook.odds),
    risk: riskText(rival, kind, outlook.caught) || hopperText(state, kind, team),
    fuel: outlook.fuel,
    send: sendButton(state, kind, team, outlook.why),
  };
}
