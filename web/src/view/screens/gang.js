import { sols } from '../../viewmodel/format.js';
import { blocked, each, esc, placeIcon, primary, secondary, tabBar, tag, when } from '../html.js';
import { teamView } from './shared.js';

const materials = (amount) => tag('Materials', amount, { kind: 'Materials' });

const bountyButton = (id, { reward, cost, disabled }) =>
  `<button data-do="postBounty|${id}" ${disabled ? 'disabled' : ''}><b>${reward ? 'Raise the bounty' : 'Offer a bounty'}</b><small>Hunters from every colony go after them</small>${materials(cost)}</button>`;

const men = (count) => (count === 1 ? 'Alone' : `${count} people`);

function wantedRow({ id, name, men: count, isKnown, rank, costYou, hunter, reward, paidIn }) {
  const where = isKnown ? 'You know their camp' : 'Nobody knows where they are';
  const cost = when(costYou, `<small class="bad">Cost you ${costYou}</small>`);
  const note = hunter ? `${esc(hunter)} is after them` : `${men(count)}. ${where}`;
  return `<button class="place Gang" data-do="site|${id}"><i>${placeIcon('Gang')}</i><span><b>${esc(name)}</b><small>${rank}. ${note}</small>${cost}</span><em>${reward ? tag(paidIn, reward, { kind: paidIn }) : 'No bounty'}</em></button>`;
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
  const gold =
    ransom?.gold &&
    `<button data-do="payGold|${id}|${esc(ransom.gold.item)}"><b>Pay with gold</b><small>${esc(ransom.gold.name)}</small></button>`;
  const join =
    home &&
    `<button data-do="offerHome|${id}" ${home.whyNot ? 'disabled' : ''}><b>Offer them a home</b><small>${esc(home.whyNot || 'Hungry people, not wanted. They stop stealing and live with you')}</small>${materials(home.cost)}</button>`;
  return `<div class="outs">${pay || ''}${gold || ''}${bountyButton(id, bounty)}${join || ''}</div>`;
}

const WAYS = [
  ['hunter', 'Send a hunter'],
  ['team', 'Storm the camp'],
];

const hunterView = ({ people, budgets, amount, send }) => ({
  body: [
    '<p>They go alone, buy secrets and papers, and find the leader. You hear from them when it matters.</p>',
    teamView(people, 'sendOne', 1),
    `<h3>How much may they spend?</h3>${tabBar('huntBudget', budgets, amount, 'tabs small')}`,
  ].join(''),
  foot: primary(esc(send.label), send.go, send.disabled),
});

const stormView = ({ id, people, most, odds, send, fuel }) => ({
  body: [
    teamView(people, 'toggle', most),
    when(odds, `<div class="chance"><b class="${odds?.mood}">${odds?.text}</b></div>`),
  ].join(''),
  foot: `${primary(send.label, `huntGang|${id}`, send.disabled)}<div class="under">${tag('Fuel', fuel, { kind: 'Fuel', label: 'fuel' })}</div>`,
});

function planView(gang) {
  const plan = gang.way === 'team' ? stormView(gang) : hunterView(gang.hunter);
  const heading = gang.canStorm ? tabBar('huntWay', WAYS, gang.way, 'parts') : '<h3>Send a hunter</h3>';
  return { ...plan, body: heading + plan.body };
}

/** They are in sight: the one decision that is yours. */
function verdictView(id, { left, guards, arrest, kill, shooter }) {
  const button = (go, title, note, odds) =>
    `<button data-do="${go}"><b>${title}</b><small>${note}</small>${when(odds, `<small class="${odds?.mood}">${odds?.text}</small>`)}</button>`;
  const company = guards ? `${guards} of their people with them` : 'Nobody with them';
  return `<h3>${company}. ${left} to decide</h3><div class="outs">${button(`endHunt|${id}|1`, 'Arrest them', 'You get everything they own', arrest)}${button(`endHunt|${id}|2`, 'Kill them', 'Easier. Some of it stays hidden', kill)}${button(`shootout|${id}|${shooter}`, 'Take the shot yourself', 'See it through their eyes')}</div>`;
}

function trailView(id, { name, step, left, share, verdicts, more, isEnding }) {
  const panel = `<div class="trail"><b>${esc(name)}</b><span>${step}</span><i style="--f:${share}"></i><small>${left} materials left to spend</small></div>`;
  if (verdicts) return { body: panel + verdictView(id, verdicts), foot: '' };
  if (isEnding) return { body: panel, foot: '' };
  const add = `<button data-do="addToHunt|${id}|${more.amount}" ${more.disabled ? 'disabled' : ''}><b>Give them more</b>${materials(more.amount)}</button>`;
  return {
    body: `${panel}<div class="outs">${add}</div>`,
    foot: secondary('Call them home', `callHunter|${id}`),
  };
}

/** Whether it is worth it: what they did to you beside what you spend on them. */
const balanceView = ({ costYou, huntCost }) =>
  when(
    costYou || huntCost,
    `<div class="balance"><div><small>They have cost you</small>${materials(costYou)}</div><div><small>The hunt has cost</small>${materials(huntCost)}</div></div>`,
  );

function gangHead(gang, pictureOf) {
  const { name, who, skill, loot, bounty, picture, owns } = gang;
  return `<div class="spot"><img src="${pictureOf(picture)}" alt=""><div><h2>${esc(name)}<small>${esc(who)}</small></h2><p>${skill}</p>${when(bounty.reward, `<p class="line">${materials(bounty.reward)} reward</p>`)}</div></div>${balanceView(gang)}${when(owns.length || loot, `<p>They are said to own: ${esc([...owns, `${loot} materials`].join(', '))}.</p>`)}`;
}

export function gangView(gang, pictureOf) {
  const { captive, solsLeft, canShoot, hunt, id } = gang;
  const held = when(captive, `<p><b class="bad">They hold ${esc(captive?.names)}.</b> ${captive?.note}</p>`);
  const top = gangHead(gang, pictureOf) + held;
  if (canShoot)
    return {
      title: '',
      body: `${top}<h3>Go in as</h3><div class="outs">${each(canShoot, (person) => `<button data-do="shootout|${id}|${person.id}"><b>${esc(person.name)}</b><small>See it through their eyes</small></button>`)}</div>`,
      foot: '<p class="hint">Or leave it to the team.</p>',
    };
  if (hunt) {
    const trail = trailView(id, hunt);
    return { title: '', body: top + trail.body, foot: trail.foot };
  }
  if (solsLeft != null)
    return { title: '', body: top, foot: blocked(`Your team: back in ${sols(solsLeft)}`) };
  const plan = planView(gang);
  return { title: '', body: top + plan.body + dealsView(gang), foot: plan.foot };
}
