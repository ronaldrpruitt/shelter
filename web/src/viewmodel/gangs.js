// A gang of outlaws: who they are, what they have of yours, and what can be done about them.
import { SKILL } from '../content/people.js';
import { amountOf, canLeave, gangById, guards } from './colony.js';
import { listOf, sols } from './format.js';
import { onBearing } from './map-places.js';
import { teamCandidates } from './place.js';
import { oddsText } from './quiet-work.js';

const MOST_HUNTERS = 4;
const HOW_GOOD = ['Clumsy', 'Sly', 'Good with machines', 'Can hack robots', 'Deadly'];

/** Whoever fights best of security, unless you say otherwise. */
export function huntTeam(state) {
  const fighters = guards(state)
    .filter(canLeave)
    .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat]);
  return new Set(fighters.slice(0, MOST_HUNTERS).map((c) => c.id));
}

/** A camp one of your teams is lying in front of: who is in there, whose eyes to see it through, and who else came. */
export function campBeingWatched(state, gangId, shooterId) {
  const hunt = state.missions.find((m) => m.rival === gangId && m.atCamp);
  const gang = gangById(state, gangId);
  if (!hunt || !gang) return null;
  const team = state.crew
    .filter((c) => hunt.ids.includes(c.id))
    .sort((a, b) => b.levels[SKILL.combat] + b.weapon - a.levels[SKILL.combat] - a.weapon);
  const shooter = team.find((c) => c.id === shooterId) || team[0];
  const { x, y } = onBearing(gang.angle, gang.distance);
  return { gang: { ...gang, x, y }, shooter, mates: team.filter((c) => c !== shooter) };
}

function sendButton(state, team, fuel) {
  if (!guards(state).length) return { label: 'Nobody is in security', disabled: true };
  if (!team.size) return { label: 'Pick someone', disabled: true };
  if (amountOf(state, 'Fuel') < fuel) return { label: `Need ${Math.ceil(fuel)} fuel`, disabled: true };
  return { label: 'Drive them out', disabled: false };
}

/** What you could add to the price on their heads. */
function bountyOffer(state, gang) {
  const isHighest = gang.reward + state.bountyStep > state.highestReward;
  return {
    reward: gang.reward,
    cost: state.bountyStep,
    disabled: isHighest || amountOf(state, 'Materials') < state.bountyStep,
  };
}

/** The board: everybody with a price on their heads, the most wanted first. */
export const wantedList = (state) =>
  state.gangs
    .toSorted((a, b) => b.reward - a.reward)
    .map((gang) => ({
      id: gang.id,
      name: gang.name,
      men: gang.men,
      isKnown: gang.known,
      wantedBy: gang.wantedBy,
      bounty: bountyOffer(state, gang),
    }));

const hunters = (state, hunt) =>
  state.crew.filter((c) => hunt.ids.includes(c.id)).map(({ id, name }) => ({ id, name }));

export function gangScreen(state, gang, { team }, huntOdds) {
  const underWay = state.missions.find((m) => m.rival === gang.id);
  const [captive] = gang.holds;
  return {
    id: gang.id,
    name: gang.name,
    picture: 'Lost',
    who: gang.men === 1 ? `Thrown out of ${gang.from}` : `${gang.men} outlaws led by ${gang.leader}`,
    skill: HOW_GOOD[gang.skill],
    loot: gang.loot,
    captive: captive && { names: listOf(gang.holds), note: `Joins them in ${sols(gang.joinsIn)}` },
    solsLeft: underWay?.sols,
    canShoot: campBeingWatched(state, gang.id)?.gang && [...hunters(state, underWay)],
    people: teamCandidates(guards(state), { chosen: team, skill: SKILL.combat, gainOf: () => [] }),
    most: MOST_HUNTERS,
    odds: team.size ? oddsText(huntOdds(gang.id, [...team].join())) : null,
    fuel: state.helpFuel,
    send: sendButton(state, team, state.helpFuel),
    ransom: captive && { cost: state.ransom, disabled: amountOf(state, 'Materials') < state.ransom },
    bounty: bountyOffer(state, gang),
    home: { cost: gang.homeCost, whyNot: gang.noHome },
  };
}
