// Which of the things that happened deserve a window, and where a line in the log leads.
import { ABSORBED_TEXT, BIDDING_TEXT, JOINED_TEXT, PLEA_TEXT } from '../content/rivals.js';
import { BREAKTHROUGHS } from '../content/science.js';
import { leaderName } from './leaders.js';
import { isGun, itemInNews, storyOf } from './luxuries.js';
import { inText } from './outposts.js';
import { attackerFacts } from './siege.js';
import { asLabel, listOf, sols } from './format.js';
import { termsOutcome, termsText } from './talks.js';

const MOST_SHOWN = 6;

const WHERE_KINDS_LEAD = {
  treasure: 'open|luxuries',
  haul: 'open|guns',
  join: 'open|crew',
  level: 'open|crew',
  drone: 'open|map',
  scan: 'open|map',
  drop: 'open|map',
  city: 'open|city',
  prisoner: 'open|prisoner',
};

const outpostNamedIn = (text, { outposts }) =>
  outposts.find((o) => text.toLowerCase().includes(o.name.toLowerCase()));

/** Where tapping a line in the log leads. `tripSite` is where the team was. */
export function linkFor(event, state, tripSite) {
  if (event.kind === 'quiet') return `open|map|${state.outposts.find((o) => o.silent)?.site}`;
  if (event.kind === 'home') return `open|map|${tripSite}`;
  if (WHERE_KINDS_LEAD[event.kind]) return WHERE_KINDS_LEAD[event.kind];
  if (event.kind === 'outpost') return `open|map|${outpostNamedIn(event.text, state)?.site ?? ''}`;
  const gang = state.gangs.find((g) => event.text.includes(g.name) || event.text.includes(g.leader));
  if (gang) return `open|map|${gang.id}`;
  const rival = state.rivals.find(
    (r) => event.text.includes(r.name) && (!r.beaten || event.kind === 'absorb'),
  );
  if (rival) return `open|map|${rival.id}`;
  return event.kind === 'built' ? 'open|build' : '';
}

export function revoltAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  const text = event.text.replace(/^The revolt at \w+ failed\. /, 'It failed. ');
  return {
    title: `Revolt at ${rival.name}`,
    lines: [`${text}.`],
    buttons: { action: { label: 'See it', go: `look|${rival.id}` } },
  };
}

export function deathAlert(events) {
  if (/killed/.test(events[0].text))
    return {
      title: `${listOf(events.map((e) => e.text.split(' — ')[0]))} died`,
      lines: ['Killed in the fighting.'],
    };
  const wasWater = /life support/.test(events[0].text);
  return {
    title: `${listOf(events.map((e) => e.text.split(' — ')[0]))} died`,
    lines: [wasWater ? 'The water ran too low.' : 'There was not enough food.'],
    buttons: { action: { label: 'See why', go: `see|stock|${wasWater ? 'Water' : 'Food'}` } },
  };
}

/** Somebody out there found the colony. They say why they are pleased, or not. */
const FIRST_STEPS = {
  true: 'Send a diplomat to hear what they would trade.',
  false: 'Keep an eye on them.',
};

export function helloAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  const [title, ...rest] = event.text.split('. ');
  const [greeting, gift] = title.split(', and sent ');
  const isFriend = rival.relation >= 0;
  return {
    title: greeting,
    lines: [
      gift ? `They sent ${gift}.` : rest.map((line) => `${line}.`).join(' '),
      rival.grudge ? 'They will attack before long, so have people in security.' : FIRST_STEPS[isFriend],
    ],
    buttons: { action: { label: 'See them', go: `look|${rival.id}` } },
  };
}

/** Somebody who wanted nothing from you until now, except your ground. */
export function turnedAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  const [title, rest] = event.text.split('. ');
  return {
    title,
    lines: [`${rest}. They will attack before long, so have people in security.`],
    buttons: { action: { label: 'See them', go: `look|${rival.id}` } },
  };
}

/** The first dome of your city stands. Everything else that happens there can wait in the log. */
export function cityAlert(event, state) {
  if (!/ is open, and the first people/.test(event.text)) return null;
  return {
    title: `${state.city.name} is open`,
    lines: ['The first people have moved in. They pay in credits there.'],
    buttons: { action: { label: 'See it', go: 'see|city' }, dismiss: { label: 'Later' } },
  };
}

/** A colony lost its war with you, and is part of yours now. */
export function absorbedAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  return {
    title: event.text,
    lines: [ABSORBED_TEXT],
    buttons: { action: { label: 'See it', go: `look|${rival.id}` } },
  };
}

/** Bought, or talked into it. */
export const joinedAlert = (name, id) => ({
  title: `${name} is yours`,
  lines: [JOINED_TEXT],
  buttons: { action: { label: 'See it', go: `look|${id}` } },
});

/** A colony in trouble wants to become part of yours. The offer stands for a while. */
export function pleaAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  if (!rival?.plea) return null;
  return {
    title: `${rival.name} wants to join you`,
    lines: [PLEA_TEXT],
    buttons: { action: { label: 'Let them in', go: `letThemJoin|${rival.id}` }, dismiss: { label: 'Later' } },
  };
}

/** A friend is under attack: by whom, and how strong they are. */
export function helpAlert(event, state) {
  const friend = state.rivals.find((r) => r.distress != null && event.text.includes(`${r.name}. They ask`));
  if (!friend) return null;
  const { name, soldiers } = attackerFacts(state, friend);
  return {
    title: `${friend.name} asks for help`,
    lines: [`${name} is attacking them. ${soldiers}`, `Help within ${sols(friend.distress)}.`],
    buttons: { action: { label: 'See them', go: `see|map|${friend.id}` }, dismiss: { label: 'Not now' } },
  };
}

/** The team lies on a ridge above the camp. The player can go in with them. */
export function campAlert(event, state) {
  const hunt = state.missions.find((m) => m.atCamp);
  const gang = hunt && state.gangs.find((g) => g.id === hunt.rival);
  if (!gang) return null;
  return {
    title: 'They found the camp',
    lines: [`${event.text}. Nobody has seen them yet.`],
    buttons: {
      action: { label: 'Take the shot yourself', go: `shootout|${gang.id}` },
      dismiss: { label: 'Let the team do it' },
    },
  };
}

const gangInNews = ({ text }, state) =>
  state.gangs.find((g) => g.hunt && (text.includes(g.leader) || text.includes(g.name)));

/** A hunter has somebody in sight. It is up to you how it ends, but not for ever. */
export function foundAlert(event, state) {
  const gang = gangInNews(event, state);
  if (!gang?.hunt.watching) return null;
  return {
    title: event.text,
    lines: [`They keep watch for ${sols(gang.hunt.watching)}. Then they try an arrest.`],
    buttons: {
      action: { label: 'Decide', go: `see|map|${gang.id}` },
      dismiss: { label: 'Leave it to them' },
    },
  };
}

export function brokeAlert(event, state) {
  const gang = gangInNews(event, state);
  if (!gang) return null;
  const [more] = state.huntBudgets;
  return {
    title: 'Your hunter needs money',
    lines: [
      `${event.text}. Without it they go on slowly.`,
      `They have cost you ${gang.costYou}. The hunt has cost ${gang.huntCost}.`,
    ],
    buttons: {
      action: { label: `Send ${more} materials`, go: `addToHunt|${gang.id}|${more}` },
      dismiss: { label: 'Later' },
    },
  };
}

/** What an outlaw left behind, on show. */
export function haulAlert(event, state) {
  const [how, had = ''] = event.text.split(' They had: ');
  const [title, ...rest] = how.split('. ');
  const names = had.split(', ');
  const items = state.luxuries.owned.filter((item) => names.includes(item.name)).slice(-MOST_SHOWN);
  const others = names.filter((name) => name && !items.some((item) => item.name === name));
  const hasGun = items.some(isGun);
  return {
    title: title.replace(/\.$/, ''),
    lines: [rest.join('. '), others.length ? `Also: ${others.join(', ')}.` : ''],
    buttons: {
      items,
      ...(hasGun && { action: { label: 'See the guns', go: 'see|guns' } }),
      dismiss: { label: 'Good' },
    },
  };
}

/** Somebody was taken, and what can be done about it. */
export function kidnapAlert(event, state) {
  const gang = state.gangs.find((g) => g.holds.some((name) => event.text.includes(name)));
  if (!gang) return null;
  const [victim] = gang.holds;
  return {
    title: `${victim} was taken`,
    lines: [
      `${event.text}.`,
      `They want ${state.ransom} materials. In ${sols(gang.joinsIn)} ${victim} joins them.`,
    ],
    buttons: { action: { label: 'See their camp', go: `see|map|${gang.id}` }, dismiss: { label: 'Not now' } },
  };
}

/** Our people could not drive them off: who was hurt, and a way to send more. */
export function moreHelpAlert(event, state) {
  const friend = state.rivals.find((r) => event.text.includes(`${r.name} asks for more help`));
  if (friend?.distress == null) return null;
  const [failed, ...rest] = event.text.split('. ');
  return {
    title: `${friend.name} needs more help`,
    lines: [
      `${failed}.`,
      ...rest.slice(0, -1).map((line) => `${line}.`),
      `They hold out for ${sols(friend.distress)}.`,
    ],
    buttons: { action: { label: 'Send more', go: `see|map|${friend.id}` }, dismiss: { label: 'Not now' } },
  };
}

/** The attackers are gone, and what it cost us. */
export function reliefAlert(event) {
  const [saved, ...losses] = event.text.split('. ');
  return {
    title: saved,
    lines: [
      losses.length ? `${losses.join('. ')}.` : 'Nobody was hurt.',
      'They will find a way to thank you.',
    ],
  };
}

/** Somebody you helped sends something back. */
export function thanksAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  const item = itemInNews(event, state);
  return {
    title: `${leaderName(rival)} says thank you`,
    lines: [`${event.text}.`, item && storyOf(item)],
    buttons: { item },
  };
}

/** A team picked up something too pretty for the lab. */
export function treasureAlert(event, state) {
  const item = itemInNews(event, state);
  if (!item) return null;
  return {
    title: item.name,
    lines: ['Your team brought this home.', storyOf(item)],
    buttons: { item, dismiss: { label: 'Keep it' } },
  };
}

const FAILED = /got nowhere with|caught | drove off /,
  REFUSED = /will not sell|will not talk/;

function titleOf({ kind, text }, name) {
  if (kind !== 'fail') return `Report from ${name}`;
  return REFUSED.test(text) ? `${name} says no` : `It went wrong at ${name}`;
}

/** Somebody you sent, or a drone, is back from another colony: what came of it, and what is known there now. */
export function spyAlert(event, state) {
  const rival = state.rivals.find((r) => !r.beaten && event.text.includes(r.name));
  if (!rival || (event.kind === 'fail' && !FAILED.test(event.text) && !REFUSED.test(event.text))) return null;
  const known = [
    rival.people && `${rival.people} people`,
    rival.strength != null && `${rival.strength} soldiers`,
  ].filter(Boolean);
  return {
    title: titleOf(event, rival.name),
    lines: [`${event.text}.`, known.length > 0 && `They have ${listOf(known)}.`].filter(Boolean),
    buttons: {
      action: { label: 'All we know', go: `see|map|${rival.id}|about` },
      dismiss: { label: 'Good' },
    },
  };
}

/** Your diplomat asked, and they named a price for the whole colony. */
export function priceAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  if (!rival?.sale?.price) return null;
  const { price, last, sols: left } = rival.sale;
  const canPay = state.resources.find((r) => r.name === 'Materials').amount >= price;
  return {
    title: `${rival.name} would sell`,
    lines: [
      `${price} materials for the whole colony: its buildings, its people and what they own.`,
      last ? `It is their last price. ${sols(left)} left.` : 'You can pay, or ask for less.',
    ],
    buttons: {
      action:
        canPay && last
          ? { label: 'Buy it', go: `buy|${rival.id}` }
          : { label: 'See the offer', go: `see|map|${rival.id}|talk` },
      dismiss: { label: 'Later' },
    },
  };
}

/** A colony that cannot go on, and everybody may bid for it. */
export function biddingAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.startsWith(r.name));
  if (!rival?.bidding) return null;
  return {
    title: `${rival.name} looks for a new home`,
    lines: ['They cannot go on alone.', BIDDING_TEXT],
    buttons: {
      action: { label: 'Make an offer', go: `see|map|${rival.id}|talk` },
      dismiss: { label: 'Leave it' },
    },
  };
}

/** Your diplomat is back with what they want. It can wait: the offer stands for a while. */
export function termsAlert(event, state) {
  const rival = state.rivals.find((r) => event.text.includes(r.name));
  if (!rival?.terms) return null;
  const { terms } = rival;
  return {
    title: `${rival.name} names its terms`,
    lines: [`${termsText(terms)}.`, terms.why ? `${asLabel(terms.why)}.` : `${termsOutcome(rival)}.`],
    buttons: {
      action: terms.why
        ? { label: 'See them', go: `see|map|${rival.id}|talk` }
        : { label: 'Agree', go: `acceptTerms|${rival.id}` },
      dismiss: { label: 'Later' },
    },
  };
}

/** The thing that would fix it is being built already: finish it sooner. */
function rushAlert(stock, { name, sols: solsLeft, offer }) {
  return {
    title: `${stock.name} is running out`,
    lines: [
      `${sols(stock.sols)} left.`,
      `${name} is ${solsLeft == null ? 'not getting built' : `ready in ${sols(solsLeft)}`}.`,
    ],
    buttons: {
      action: { label: `Rush it, ${offer.cost} materials`, go: offer.go },
      dismiss: { label: 'Wait' },
    },
  };
}

/** `remedy` is a hint that would help, or nothing. `underWay` is what is being built against it. */
export function shortageAlert(stock, remedy, underWay) {
  if (underWay) return rushAlert(stock, underWay);
  const canOpenRemedy = remedy && /^open/.test(remedy.do);
  return {
    title: `${stock.name} is running out`,
    lines: [`${sols(stock.sols)} left.`, remedy ? `${remedy.text}.` : ''],
    buttons: canOpenRemedy
      ? { action: { label: 'Do it', go: remedy.do.replace(/^open/, 'see') }, dismiss: { label: 'Later' } }
      : { action: { label: 'See why', go: `see|stock|${stock.name}` } },
  };
}

/** What happened at a base of ours that had stopped answering, whoever went to look. */
export function outpostAlert({ text }, state) {
  const said = text.toLowerCase();
  const isLost = /took over|driven off/.test(said);
  const outpost = state.outposts.find((o) => said.includes(o.name.toLowerCase()) && (!isLost || o.heldBy));
  const name = outpost ? `the ${inText(outpost)}` : 'your base';
  const lines = [`${text}.`];
  if (isLost && outpost) {
    lines.push('They keep what it makes until you take it back.');
    const action = { label: 'Send help', go: `see|map|${outpost.site}` };
    return { title: `You lost ${name}`, lines, buttons: { action, dismiss: { label: 'Later' } } };
  }
  if (/caught one/.test(said)) {
    const action = { label: 'See the prisoner', go: 'see|prisoner' };
    return { title: `You have ${name} back`, lines, buttons: { action, dismiss: { label: 'Later' } } };
  }
  return { title: /took back|yours again/.test(said) ? `You have ${name} back` : `News from ${name}`, lines };
}

/** Who moved in, where they came from and what they can do. */
export function newcomersAlert(people) {
  const [first] = people;
  return {
    title: people.length > 1 ? `${people.length} people moved in` : `${first.name} moved in`,
    lines: ['Tap somebody to see more.'],
    buttons: { people },
  };
}

export function breakthroughAlert(id, state) {
  const [text, link] = BREAKTHROUGHS[id];
  return {
    title: `Breakthrough: ${state.science.names[id].toLowerCase()}`,
    lines: [`${text}.`],
    buttons: link && { action: { label: link[0], go: link[1] }, dismiss: { label: 'Later' } },
  };
}

export const flareAlert = (state) => ({
  title: `A solar flare hits in ${sols(state.weather.flareIn)}`,
  lines: ['Anyone outside takes heavy radiation. Rock keeps it out.'],
  buttons: {
    action: { label: 'Bring everyone in', go: 'comeIn' },
    dismiss: { label: 'Take the risk' },
  },
});

export const CONTACT_ALERT = {
  title: 'Earth is listening',
  lines: [
    'They thought you were dead. Now they send a supply pod every so often, with parts for one more robot in each.',
  ],
  buttons: { action: { label: 'What next', go: 'see|goals' } },
};

/** The end of the struggle with the neighbours. */
export function settledAlert({ rivals, outposts }) {
  const friends = rivals.filter((r) => !r.beaten).map((r) => r.name);
  const gone = rivals.filter((r) => outposts.some((o) => o.site === r.id)).map((r) => r.name);
  const standing = `${listOf(friends)} stand${friends.length > 1 ? '' : 's'} with you. Nobody is left to fear.`;
  return {
    title: 'Mars is yours',
    lines: [
      friends.length && gone.length
        ? `${listOf(gone)} ${gone.length > 1 ? 'are' : 'is'} part of your colony.`
        : '',
      friends.length ? standing : 'No other colony is left.',
      'You can keep building.',
    ],
  };
}

export const someoneIsOutside = (state) =>
  state.crew.some((c) => /Outpost/.test(c.doing)) || state.trips.some((trip) => trip.phase === 'Outbound');
