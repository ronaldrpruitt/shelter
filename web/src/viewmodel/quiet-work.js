// Quiet work against a neighbour: who could go, what they could do there, and how likely it is to work.
import { SKILL } from '../content/people.js';
import { MISSION, MISSION_TEXT } from '../content/rivals.js';
import { bestAgent, guards } from './colony.js';
import { asLabel } from './format.js';
import { teamCandidates } from './place.js';

const HIGH_RISK = 0.4;
const SOME_RISK = 0.25;
const SMALL_RISK = 0.1;
const WELL_SCOUTED = 2;

export function oddsText(odds) {
  if (odds >= 0.75) return { text: 'Should work', mood: 'good' };
  if (odds >= 0.5) return { text: 'Could go either way', mood: 'even' };
  return { text: odds >= 0.25 ? 'Long shot' : 'Almost hopeless', mood: 'bad' };
}

/** Everything one of your people could do there without being seen, with the odds of your best one. */
export function quietJobs(state, rival, forecast) {
  const agent = bestAgent(state);
  if (!agent) return [];
  const isHoldingSomeone = state.crew.some((c) => c.heldBy === rival.id);
  const { scout, rob, steal, sabotage, revolt, assassinate, rescue } = MISSION;
  const kinds = [...(isHoldingSomeone ? [rescue] : []), scout, rob, steal, sabotage, revolt, assassinate];
  return kinds.map((kind) => {
    const outlook = forecast(rival.id, kind, agent.id);
    const refusal = asLabel(outlook.why);
    const odds = oddsText(outlook.odds);
    return {
      go: `work|${kind}`,
      icon: MISSION_TEXT[kind].icon,
      title: MISSION_TEXT[kind].name,
      note: refusal || odds.text,
      mood: refusal ? '' : odds.mood,
      disabled: Boolean(refusal),
    };
  });
}

/** Everybody in security, with how good a choice each would be for this job. */
export function agentCandidates(state, rival, kind, chosen, forecast) {
  const oddsOf = (id) => oddsText(forecast(rival.id, kind, id).odds);
  const everybody = teamCandidates(guards(state), {
    chosen,
    skill: SKILL.spying,
    gainOf: (id) => [oddsOf(id).text],
  });
  return everybody.map((person) => ({ ...person, mood: person.disabled ? '' : oddsOf(person.id).mood }));
}

export function quietRisk(rival, kind, caught) {
  const advice =
    kind !== MISSION.scout && (rival.intel || 0) < WELL_SCOUTED ? ' Scout them first, it helps.' : '';
  if (caught > HIGH_RISK) return `Very dangerous. They will probably be caught.${advice}`;
  if (caught > SOME_RISK) return `Dangerous. They may well be caught.${advice}`;
  return caught > SMALL_RISK ? `Some risk of being caught.${advice}` : 'Hardly any risk.';
}
