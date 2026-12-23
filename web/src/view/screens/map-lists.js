// The two lists over the map: places to go, and places that are yours.
import { wholeNumber } from '../../viewmodel/format.js';
import { each, esc, icon, placeIcon, tag, when } from '../html.js';

function destinationRow({ id, kind, title, name, status, fuel, isWalk }) {
  const right = status || (isWalk ? 'On foot' : tag('Fuel', wholeNumber(fuel), { kind: 'Fuel' }));
  return `<button class="place ${kind}" data-do="site|${id}"><i>${placeIcon(kind)}</i><span><b>${title}</b><small>${esc(name)}</small></span><em>${right}</em></button>`;
}

export function destinationsView({ groups, tooFar }) {
  const group = ({ title, places }) => `<h3>${title}</h3>${each(places, destinationRow)}`;
  const list = groups.length ? each(groups, group) : '<p>Nothing in reach right now.</p>';
  const more = `<p class="hint">${tooFar} more ${tooFar > 1 ? 'are' : 'is'} too far for now.</p>`;
  return { title: '', body: list + when(tooFar, more) };
}

export function ownPlacesView(places) {
  const product = ({ kind, amount }) => tag(kind, `+${amount}`, { kind });
  const row = ({ go, icon: iconName, name, makes, status, isBad }) =>
    `<button class="place Own" data-do="${go}"><i>${icon(iconName)}</i><span><b>${esc(name)}</b><small class="${isBad ? 'bad' : ''}">${esc(status)}</small></span><em>${each(makes, product)}</em></button>`;
  const nothing = '<p>Nothing yet. Build a mine where you find ice or ore.</p>';
  return { title: '', body: each(places, row) || nothing };
}
