import { attackerView } from './siege.js';
import { sols } from '../../viewmodel/format.js';
import { changeChips, choices, each, esc, icon, primary, tabBar, tag, when } from '../html.js';
import { candidatesView, rivalTabsView, teamView } from './shared.js';

const PARTS = [
  ['about', 'About'],
  ['talk', 'Talk'],
  ['spy', 'Spy'],
  ['attack', 'Attack'],
];

function aboutView({ facts, advice }) {
  const fact = ({ icon: iconName, label, value }) =>
    `<div class="${value == null ? 'dim' : ''}">${icon(iconName)}<span>${label}</span><b>${value ?? '?'}</b></div>`;
  return `<div class="facts">${each(facts, fact)}</div><p class="hint">${advice}</p>`;
}

function favoursView({ choices: list, owed }) {
  const debt = `<p class="hint">You owe them ${owed > 1 ? 'two favours' : 'a favour'}. Send what they ask for, or a gift.</p>`;
  return `<h3>Ask for a favour</h3>${choices(list)}${when(owed, debt)}`;
}

const talkView = ({ intro, choices: list, hint, favours }) =>
  when(intro, `<p>${intro}</p>`) +
  choices(list) +
  when(hint, `<p class="hint">${hint}</p>`) +
  (favours ? favoursView(favours) : '');

function spyPartView({ drone, pilot, jobs, backIn, candidates, hasTreaty }) {
  const back = when(backIn != null, ` Somebody is back in ${sols(backIn ?? 0)}.`);
  const ours = jobs.length
    ? `<h3>Send one person</h3>${choices(jobs)}`
    : `<p class="hint">Nobody in security is free.${back}</p>`;
  return [
    drone ? choices([drone, pilot].filter(Boolean)) : '',
    candidates ? candidatesView(candidates, 'Nobody is in security. Pick someone') : ours,
    when(hasTreaty, '<p class="hint">If somebody is caught, they will trust you less.</p>'),
  ].join('');
}

function attackView({ captiveName, rescue, attack, war }) {
  const captive = when(captiveName, `<h3>They hold ${esc(captiveName)}</h3>${choices(rescue)}`);
  return captive + choices([attack, ...war]);
}

const PART_VIEWS = { about: aboutView, talk: talkView, spy: spyPartView, attack: attackView };

function standingView({ mood, isAtWar, warning, trust, revoltLeft }) {
  return `<div class="stand"><b class="${isAtWar ? 'bad' : ''}">${mood}</b>${when(warning, `<span class="bad">${warning}</span>`)}</div>
    <div class="trust" role="img" aria-label="Trust ${trust}" style="--f:${(trust + 100) / 200}"></div>
    ${when(revoltLeft, `<p class="last even">Revolt in the streets. Over in ${sols(revoltLeft)}.</p>`)}`;
}

const answerView = ({ text, changes }) =>
  `<p class="answer" role="status">${icon('check')}<span>${esc(text)}${changeChips(changes)}</span></p>`;

const distressView = ({ solsLeft, attacker, choices: list }) =>
  `<p class="last bad">Under attack. Help within ${sols(solsLeft)}.</p>${attackerView(attacker)}${choices(list)}`;

/** `answer` is what they said to the last thing you did, in the window where you did it. */
export function rivalView(rival, answer) {
  return {
    title: '',
    body: [
      rivalTabsView(rival.tabs, 'site'),
      standingView(rival),
      tabBar('rivalPart', PARTS, rival.part, 'parts'),
      answer ? answerView(answer) : '',
      rival.distress ? distressView(rival.distress) : '',
      PART_VIEWS[rival.part](rival.content),
    ].join(''),
  };
}

const BACK = '<button data-do="work|">Back</button>';

export const warView = ({ rivalId, rivalName, name, about, costs }) => ({
  title: '',
  body: `<h2>${name}<small>${esc(rivalName)}</small></h2><p>${about}</p>${each(costs, (cost) => `<p>${esc(cost)}</p>`)}`,
  foot: `${primary(name, `declareWar|${rivalId}`)}<div class="under">${BACK}</div>`,
});

export function missionView(mission) {
  const {
    rivalId,
    rivalName,
    kind,
    name,
    about,
    isForTeam,
    people,
    most,
    candidates,
    odds,
    risk,
    fuel,
    send,
  } = mission;
  const top = `<h2>${name}<small>${esc(rivalName)}</small></h2><p>${about}</p>`;
  if (candidates)
    return {
      title: '',
      body: top + candidatesView(candidates, 'Nobody is in security. Pick someone'),
      foot: `<div class="under">${BACK}</div>`,
    };
  return {
    title: '',
    body: [
      top,
      when(!isForTeam, '<h3>Who goes?</h3>'),
      teamView(people, isForTeam ? 'toggle' : 'sendOne', most),
      `<div class="chance"><b class="${odds.mood}">${odds.text}</b><p>${risk}</p></div>`,
      when(isForTeam, '<p class="hint">Whoever you send is not here if you are attacked.</p>'),
    ].join(''),
    foot: `${primary(esc(send.label), `mission|${rivalId}|${kind}`, send.disabled)}<div class="under">${tag('Fuel', fuel, { kind: 'Fuel', label: 'fuel' })}${BACK}</div>`,
  };
}
