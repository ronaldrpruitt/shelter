// Windows that stop the game until somebody answers.
import { SKILLS } from '../content/people.js';
import { PLACE_PICTURES } from '../content/places.js';
import { listOf, siteName } from '../viewmodel/format.js';
import { itemPicture, turningItem } from './turntable.js';
import { $, amounts, each, esc, icon, primary, secondary, when } from './html.js';

const closeUp = (item) => `<div class="close-up rarity${item.rarity}">${turningItem(item)}</div>`;
const CARRY_ON = 'tripDone';

const paragraph = (text) => `<p>${esc(text)}</p>`;
const panel = (content, className = '') =>
  `<section class="trip"><div class="panel done ${className}">${content}</div></section>`;
const show = (html) => {
  $('#over').innerHTML = html;
};

export const isOverlayOpen = () => Boolean($('#over > *'));

export function clearOverlay() {
  $('#over')?.replaceChildren();
}

const skillOf = (level, index) => when(level, `<span>${SKILLS[index][0]} <b>${level}</b></span>`);

/** Somebody new: tapping the row opens everything about them. */
const newcomerRow = ({ id, name, from, levels }) =>
  `<button data-do="see|member|${id}"><b>${esc(name)}</b>${when(from, `<small>From ${esc(from || '')}</small>`)}<div>${levels.map(skillOf).join('') || '<span>No training yet</span>'}</div>${icon('right')}</button>`;

const haulCard = (item) =>
  `<div class="rarity${item.rarity}">${itemPicture(item)}<b>${esc(item.name)}</b></div>`;

/** Something the player must not miss. `action` and `dismiss` are { label, go }. */
export function showAlert(title, lines, { action, dismiss, item, items = [], people = [] } = {}) {
  const leave = { label: 'Carry on', go: CARRY_ON, ...dismiss };
  const buttons = action
    ? primary(esc(action.label), action.go) + secondary(esc(leave.label), leave.go)
    : primary(esc(leave.label), leave.go);
  show(
    panel(
      `${item ? closeUp(item) : ''}<h2>${esc(title)}</h2>${each(lines.filter(Boolean), paragraph)}${when(items.length, `<div class="shelf haul">${each(items, haulCard)}</div>`)}${when(people.length, `<div class="newcomers">${each(people, newcomerRow)}</div>`)}${buttons}`,
    ),
  );
}

/** The mystery is solved, and the game simply goes on. */
export const showSignalFound = () =>
  showAlert(
    'You found the signal',
    [
      'It came from three astronauts who landed here in secret, before you. They died years ago, but their radio kept calling.',
      'Mystery solved. Your colony carries on.',
    ],
    { dismiss: { label: 'Keep playing', go: CARRY_ON } },
  );

export function showGameOver({ site, sol }) {
  show(
    panel(
      `<h2>The colony is lost</h2><p>${esc(siteName(site))} went quiet on sol ${sol}.</p>${primary('Land again', 'again')}`,
    ),
  );
}

function broughtBack({ haul, cargo, found, wasted, lost }) {
  if (Object.keys(haul).length) return `<div class="line big">${amounts(haul, '+')}</div>`;
  if (cargo || found.length || wasted) return '';
  return `<p>They came back ${lost ? 'with nothing' : 'empty-handed'}.</p>`;
}

/** They are back. What they brought, who got hurt, what they found. */
export function showHomecoming(trip, team, place, pictureOf) {
  const picture = PLACE_PICTURES[place?.kind];
  const broughtNothing = !Object.keys(trip.haul).length;
  const arrival = `${esc(listOf(team) || 'The team')} ${team.length === 1 ? 'is' : 'are'} back`;
  const canBuild = place?.outposts.length > 0;
  const buttons = canBuild
    ? primary('Build something there', `see|map|${place.id}`) + secondary('Later', CARRY_ON)
    : primary('Good', CARRY_ON);
  const content = [
    `<div class="spot">${when(picture, `<img src="${pictureOf(picture)}" alt="">`)}<h2>${trip.lost ? 'It went badly' : arrival}</h2></div>`,
    broughtBack(trip),
    each(trip.found, (find) => `<p class="last">${esc(find)}.</p>`),
    when(trip.hurt.length, `<p class="last bad">${esc(listOf(trip.hurt))} got hurt.</p>`),
    when(trip.wasted && broughtNothing, '<p class="sub">Your stores were full.</p>'),
    buttons,
  ];
  show(panel(content.join(''), 'back'));
}
