import { esc, when } from '../html.js';

/** What to do with somebody you caught. The numbers are the fates the rules know. */
const FATE = { interrogate: 0, trade: 1, imprison: 2, recruit: 3 };

function chanceToJoin({ prisoner, struggling, bunks, waiting }) {
  if (bunks <= waiting) return 'No free bunk';
  return struggling ? `Life is hard in ${esc(prisoner)}. They may say yes` : 'They would rather go home';
}

export function prisonerView(state) {
  const { prisoner, crew, prisonerWork, prisonersDig, prisonRoom, talked, refused, tradeFor, outlaw } = state;
  if (!prisoner) return { title: 'Prisoner', body: '<p>Nobody is waiting.</p>' };
  const captive = crew.find((c) => c.doing === 'Captive' && /^gang/.test(c.heldBy) === Boolean(outlaw));
  const earns = `+${prisonerWork} ${prisonersDig.toLowerCase()} every sol`;
  const button = (className, fate, label, note, disabled = false) =>
    `<button class="${className}" data-do="prisoner|${fate}" ${disabled ? 'disabled' : ''}>${label}<small>${note}</small></button>`;
  const interrogate = button(
    'quiet',
    FATE.interrogate,
    'Interrogate',
    outlaw ? 'Learn where their camp is' : 'Learn their soldiers and next raid',
  );
  const recruit = button(
    'quiet',
    FATE.recruit,
    'Ask them to join you',
    chanceToJoin(state),
    state.bunks <= state.waiting,
  );
  const swap = captive
    ? button('quiet', FATE.trade, `Swap for ${esc(captive.name)}`, 'You get your person back')
    : button('quiet', FATE.trade, ...(outlaw ? ['Let them go', ''] : ['Trade', `+${tradeFor} materials`]));
  return {
    title: `Prisoner from ${esc(prisoner)}`,
    body:
      when(talked, '<p>They told you what they know.</p>') +
      when(refused, '<p>They do not want to join you.</p>'),
    foot: [
      button('go', FATE.imprison, 'Imprison', prisonRoom ? earns : 'No room for more', !prisonRoom),
      when(!refused, recruit),
      when(!talked, interrogate),
      swap,
    ].join(''),
  };
}
