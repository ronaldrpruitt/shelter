import { sols, wholeNumber } from '../../viewmodel/format.js';
import { blocked, each, esc, icon, placeIcon, primary, tabBar, tag, when } from '../html.js';
import { guardPostView, teamView } from './shared.js';

const under = (...parts) => (parts.some(Boolean) ? `<div class="under">${parts.join('')}</div>` : '');
const fuelTag = (amount) => tag('Fuel', wholeNumber(amount), { kind: 'Fuel', label: 'fuel' });
const teamButton = (isPicking) =>
  `<button data-do="pickTeam">${icon('crew')}${isPicking ? 'Done' : 'Change'}</button>`;

const outputView = (output = []) =>
  when(
    output.length,
    `<p class="line">${each(output, ({ kind, amount }) => tag(kind, `+${amount}`, { kind }))} a sol</p>`,
  );

function headerView({ picture, title, name, text, alarm, isFilmed, output }, pictureOf) {
  const image = picture
    ? `<img src="${pictureOf(picture)}" alt="">`
    : `<div class="q">${placeIcon('Unknown')}</div>`;
  const words = [
    when(alarm, `<b class="bad">${alarm}</b>`),
    text || '',
    when(isFilmed, '<b class="good">Filmed, so safer</b>'),
  ];
  return `<div class="spot">${image}<div><h2>${title}<small>${esc(name)}</small></h2><p>${words.filter(Boolean).join(' ')}</p>${outputView(output)}</div></div>`;
}

function pickerView({ isPickingGuards, most, candidates }, seats) {
  const tabs = [
    ['', `Crew ${seats?.team}`],
    ['guard', `Security ${seats?.escort}`],
  ];
  const note =
    '<p class="hint">Guards fight off ambushes and fewer people get hurt. They learn to fight better.</p>';
  return [
    seats ? tabBar('seat', tabs, isPickingGuards ? 'guard' : '') : '',
    teamView(candidates, isPickingGuards ? 'escorts' : 'toggle', most),
    when(isPickingGuards, note),
  ].join('');
}

function droneView(drone, siteId) {
  if (!drone) return '';
  if (drone.solsLeft != null) return `<span class="sub">Drone: ${sols(drone.solsLeft)}</span>`;
  return `<button data-do="fly|${siteId}" ${drone.isReady ? '' : 'disabled'}>${icon('drone')}Send a drone</button>`;
}

function tripView({ action, id, isPicking }) {
  const { plan, drone } = action;
  return [
    primary(esc(plan.label), `launch|${id}`, plan.disabled),
    under(
      plan.isWalk ? tag('crew', 'On foot') : fuelTag(plan.fuel),
      when(plan.isGuarded, `<span class="good">${icon('shield')} Guarded</span>`),
      when(plan.storesAreFull, '<span class="warn">Stores full</span>'),
      when(plan.canChangeTeam, teamButton(isPicking)),
    ),
    under(droneView(drone, id)),
  ].join('');
}

function rescueView({ action, id, isPicking }) {
  if (action.solsLeft != null) return blocked(`Help: back in ${sols(action.solsLeft)}`);
  const { outpostId, raidersSeen, fuel, send, drone, canFlyThere } = action;
  const sendButton = `<button class="${raidersSeen ? 'go' : 'quiet'}" data-do="help|${outpostId}" ${send.disabled ? 'disabled' : ''}>${esc(send.label)}</button>`;
  return [
    when(!raidersSeen, primary(drone.label, `fly|${id}`, drone.disabled)),
    sendButton,
    under(
      fuelTag(fuel),
      when(canFlyThere, `<button data-do="pilot|${id}">Fly it myself</button>`),
      teamButton(isPicking),
    ),
  ].join('');
}

function underWayView({ action: { isOutbound, solsLeft }, id }) {
  const recall = when(isOutbound, `<button data-do="recallTrip|${id}">Call them back</button>`);
  return blocked(`${isOutbound ? 'There' : 'Home'} in ${sols(solsLeft)}`) + under(recall);
}

function offersView({ action: { offers }, id }) {
  const offer = ({ name, cost, slots, bunks, text, disabled }) => {
    const price = [
      tag('Materials', cost, { kind: 'Materials' }),
      when(slots, tag('crew', slots)),
      when(bunks, tag('bed', bunks)),
    ].join('');
    return `<button data-do="outpost|${id}|${esc(name)}" ${disabled ? 'disabled' : ''}><b>${esc(name)}</b><small>${text}</small><span class="line">${price}</span></button>`;
  };
  return offers.length ? `<div class="outs">${each(offers, offer)}</div>` : '';
}

/** Out of reach: say why, and offer what would change that. */
function blockedView({ action: { reason, way, drone }, id }) {
  const words = `<p><b>${reason}.</b> ${way?.note || ''}</p>`;
  return words + (way?.go ? primary(way.label, way.go) : '') + under(droneView(drone, id));
}

const ACTION_VIEWS = {
  visit: ({ id }) => primary('Go and see it', `visit|${id}`),
  rescue: rescueView,
  underWay: underWayView,
  blocked: blockedView,
  trip: tripView,
  build: offersView,
  building: ({ action: { solsLeft } }) =>
    blocked(solsLeft == null ? 'Waiting for builders' : `Ready in ${sols(solsLeft)}`),
};

export function placeView(place, pictureOf) {
  const { picker, seats, guardPost, action } = place;
  return {
    title: '',
    body: `${headerView(place, pictureOf)}${picker ? pickerView(picker, seats) : ''}${guardPostView(guardPost)}`,
    foot: ACTION_VIEWS[action.type](place),
  };
}

export function travellerView({ title, name, picture, text, isThreat }, pictureOf) {
  return {
    title: '',
    body: `<div class="spot"><img src="${pictureOf(picture)}" alt=""><div><h2>${title}<small>${esc(name)}</small></h2><p class="${isThreat ? 'bad' : ''}">${text}</p></div></div>`,
    foot: when(isThreat, primary('Build defences', 'open|build|Turret1')),
  };
}
