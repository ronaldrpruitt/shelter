import { sols } from '../../viewmodel/format.js';
import { blocked, each, esc, placeIcon, primary, tag, when } from '../html.js';
import { teamView } from './shared.js';

const materials = (amount) => tag('Materials', amount, { kind: 'Materials' });

const bountyButton = (id, { reward, cost, disabled }) =>
  `<button data-do="postBounty|${id}" ${disabled ? 'disabled' : ''}><b>${reward ? 'Raise the bounty' : 'Offer a bounty'}</b><small>Hunters from every colony go after them</small>${materials(cost)}</button>`;

const men = (count) => (count === 1 ? 'Alone' : `${count} people`);

function wantedRow({ id, name, men: count, isKnown, wantedBy, bounty }) {
  const where = isKnown ? 'You know their camp' : 'Nobody knows where they are';
  const by = wantedBy ? `. Wanted by ${esc(wantedBy)}` : '';
  const price = bounty.reward ? materials(bounty.reward) : 'No bounty';
  const go = isKnown ? `site|${id}` : `postBounty|${id}`;
  const add = isKnown ? '' : `<small>Tap to add ${bounty.cost}</small>`;
  return `<button class="place Gang" data-do="${go}" ${!isKnown && bounty.disabled ? 'disabled' : ''}><i>${placeIcon('Gang')}</i><span><b>${esc(name)}</b><small>${men(count)}. ${where}${by}</small>${add}</span><em>${price}</em></button>`;
}

/** Everybody with a price on their heads. */
export const wantedView = (gangs) => ({
  title: '',
  body: each(gangs, wantedRow) || '<p>Nobody is wanted right now.</p>',
});

function dealsView({ id, ransom, home, bounty }) {
  const pay =
    ransom &&
    `<button data-do="payGang|${id}" ${ransom.disabled ? 'disabled' : ''}><b>Pay the ransom</b><small>They let go of everybody</small>${materials(ransom.cost)}</button>`;
  const join = `<button data-do="offerHome|${id}" ${home.whyNot ? 'disabled' : ''}><b>Offer them a home</b><small>${esc(home.whyNot || 'They stop stealing and live with you')}</small>${materials(home.cost)}</button>`;
  return `<div class="outs">${pay || ''}${bountyButton(id, bounty)}${join}</div>`;
}

function huntView({ id, people, most, odds, send, fuel }) {
  return {
    body: [
      '<h3>Who goes?</h3>',
      teamView(people, 'toggle', most),
      when(odds, `<div class="chance"><b class="${odds?.mood}">${odds?.text}</b></div>`),
    ].join(''),
    foot: `${primary(send.label, `huntGang|${id}`, send.disabled)}<div class="under">${tag('Fuel', fuel, { kind: 'Fuel', label: 'fuel' })}</div>`,
  };
}

export function gangView(gang, pictureOf) {
  const { name, who, skill, loot, bounty, captive, picture, solsLeft, canShoot, id } = gang;
  const top = `<div class="spot"><img src="${pictureOf(picture)}" alt=""><div><h2>${esc(name)}<small>${esc(who)}</small></h2><p>${skill}</p>${when(bounty.reward, `<p class="line">${materials(bounty.reward)} reward</p>`)}${when(loot, `<p class="line">${materials(loot)} stolen</p>`)}</div></div>`;
  const held = when(captive, `<p><b class="bad">They hold ${esc(captive?.names)}.</b> ${captive?.note}</p>`);
  if (canShoot)
    return {
      title: '',
      body: `${top}${held}<h3>Go in as</h3><div class="outs">${each(canShoot, (person) => `<button data-do="shootout|${id}|${person.id}"><b>${esc(person.name)}</b><small>See it through their eyes</small></button>`)}</div>`,
      foot: '<p class="hint">Or leave it to the team.</p>',
    };
  if (solsLeft != null)
    return { title: '', body: top + held, foot: blocked(`Your team: back in ${sols(solsLeft)}`) };
  const hunt = huntView(gang);
  return { title: '', body: top + held + dealsView(gang) + hunt.body, foot: hunt.foot };
}
