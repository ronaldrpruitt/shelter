// The windows of the city: founding it, looking after it, and doing business there.
import { amounts, choices, each, esc, primary, progressRow, secondary, tabBar, tag, when } from '../html.js';
import { itemPicture, turningItem } from '../turntable.js';

const SPOTS = [
  ['near', 'Next door'],
  ['halfway', 'Halfway to them'],
];
const purse = (credits) =>
  `<div class="purse">${tag('credits', credits.toLocaleString(), { kind: 'credits', label: 'credits' })}</div>`;
const button = ({ label, go, disabled, isQuiet }) =>
  isQuiet ? secondary(esc(label), go) : primary(esc(label), go, disabled);
const back = (go) => `<div class="under"><button data-do="${go}">Back</button></div>`;
const toCity = back('showPart|');

const itemCard = ({ item, go, title, note }) =>
  `<button data-do="${esc(go)}" class="rarity${item.rarity}">${itemPicture(item)}<b>${esc(title)}</b><small>${esc(note)}</small></button>`;
const shelf = (cards) => `<div class="shelf">${each(cards, itemCard)}</div>`;

const foundingView = ({ isPossible, share, shares, spot, spotNote, materials, stone, partners, action }) => ({
  title: 'Found a city',
  body: `<p>Build it together with the colonies you trade with. It has a market, a bar and money of its own.</p>${when(
    isPossible,
    `<h3>Where?</h3>${tabBar('choose|spot', SPOTS, spot)}<p class="hint">${spotNote}</p>
    <h3>How much of it is yours?</h3>${tabBar('choose|share', shares, share)}
    <p class="hint">You pay that part of everything, and get that part of what it earns. ${esc(partners)} pay the rest.</p>
    <div class="line big">${tag('Materials', materials, { kind: 'Materials', label: 'materials' })}${tag('Stone', stone, { kind: 'Stone', label: 'stone' })}</div>`,
  )}`,
  foot: button(action),
});

const offerRow = ({ go, title, text, cost, time, whyNot }) =>
  `<button class="offer" data-do="${go}" ${whyNot ? 'disabled' : ''}><span><b>${title}</b><small>${text}</small>${when(whyNot, `<small class="bad">${esc(whyNot)}</small>`)}</span><em>${tag('Materials', cost, { kind: 'Materials' })}<small>${time}</small></em></button>`;

const overviewView = (screen) => {
  const { name, people, yours, partners, credits, income, upkeep, isRunDown, work, doors, offers } = screen;
  return {
    title: `${esc(name)}<small>${people}</small>`,
    body: [
      purse(credits),
      when(isRunDown, '<p class="warn">The lights are out. It needs materials and power from you.</p>'),
      when(
        work,
        `<div class="jobs">${work ? progressRow(work.name, `${work.left} left`, work.share) : ''}</div>`,
      ),
      when(doors.length, choices(doors)),
      when(offers.length, `<h3>Build there</h3><div class="offers">${each(offers, offerRow)}</div>`),
      '<h3>What you own</h3>',
      `<p>${yours === 'all of it' ? 'All of it is yours.' : `Yours: ${yours}. ${esc(partners)} own the rest.`}</p>`,
      when(
        doors.length,
        `<div class="line">${tag('credits', `+${income}`, { kind: 'credits', label: 'each sol' })}${amounts(upkeep, '−')}</div>`,
      ),
    ].join(''),
  };
};

const marketView = ({ credits, detail, wares, newIn, owned, loads }) => {
  if (detail)
    return {
      title: '',
      body: `<div class="close-up rarity${detail.item.rarity}">${turningItem(detail.item)}</div><h2>${esc(detail.name)}</h2><p class="kind">${esc(detail.kind)}</p><p>${esc(detail.story)}</p>`,
      foot: button(detail.action) + back('showItem|'),
    };
  return {
    title: 'Market',
    body: [
      purse(credits),
      '<h3>For sale</h3>',
      wares.length ? shelf(wares) : '<p>Sold out.</p>',
      `<p class="hint">New things in ${newIn}.</p>`,
      `<h3>Sell from your stores</h3>${choices(loads)}`,
      when(owned.length, `<h3>Sell what you own</h3>${shelf(owned)}`),
    ].join(''),
    foot: toCity,
  };
};

const robotRow = (pictureOf) => (robot) =>
  `<button class="clunker" data-do="showItem|${robot.id}"><img src="${pictureOf(robot.clunker)}" alt=""><span><b>${esc(robot.title)}</b><small>${robot.job}. ${robot.what}</small></span><em>${esc(robot.note)}</em></button>`;

const yardView = ({ title, credits, robots, empty, hint }, pictureOf) => ({
  title,
  body: [
    credits == null ? '' : purse(credits),
    robots.length ? `<div class="clunkers">${each(robots, robotRow(pictureOf))}</div>` : `<p>${empty}</p>`,
    when(hint, `<p class="hint">${hint}</p>`),
  ].join(''),
  foot: toCity,
});

const clunkerView = ({ clunker, title, job, what, past, judged, status, actions }, pictureOf) => ({
  title: '',
  body: `<div class="close-up portrait"><img src="${pictureOf(clunker)}" alt=""></div><h2>${esc(title)}</h2><p class="kind">${job}. ${what}</p><p>${past}</p><p class="hint">${judged}.</p>${when(status, `<p><b>${status}</b></p>`)}`,
  foot: each(actions, button) + back('showItem|'),
});

const barView = ({ credits, heard, rumour, recruit }) => ({
  title: 'Bar',
  body: [
    purse(credits),
    when(heard, `<p class="answer" role="status"><span>${esc(heard)}.</span></p>`),
    choices(recruit ? [rumour, recruit] : [rumour]),
  ].join(''),
  foot: primary('Sit down at the card table', 'sitDown') + toCity,
});

const VIEWS = {
  founding: foundingView,
  overview: overviewView,
  market: marketView,
  yard: yardView,
  clunker: clunkerView,
  bar: barView,
};

/** `pictureOf` answers with a picture of an old robot. */
export const cityView = (screen, pictureOf) => VIEWS[screen.kind](screen, pictureOf);
