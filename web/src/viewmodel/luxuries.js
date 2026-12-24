// Old bottles, sweets and keepsakes: what you own, what others have, and what their leaders like.
import { GUNS } from '../content/guns.js';
import { LUXURY_LOOKS, RARITY_NAMES } from '../content/luxuries.js';
import { leaderName } from './leaders.js';
import { amountOf } from './colony.js';
import { sols } from './format.js';

const TASTES = [
  'They make that themselves',
  'They were polite about it',
  'They enjoyed it',
  'They love these',
];
const MOST_SWAPS = 4;
const MOST_OFFERS = 2;

const INSULTED = 'They took it as a threat';

function taste(rival, { kind, home }) {
  if (home === rival.id) return TASTES[0];
  const liked = rival.tastes[kind];
  return liked < 0 ? INSULTED : (TASTES[liked] ?? '');
}

export const isGun = ({ kind }) => kind === 'Guns';

/** Guns say who made them too. Whose it was last makes it dearer. */
export function storyOf({ id, owner }) {
  const gun = GUNS[id];
  const story = gun ? `${gun.maker}. ${gun.story}` : LUXURY_LOOKS[id][2];
  return owner ? `${story} The last to carry it was ${owner}.` : story;
}

export const asCard = (item, note) => ({ item, go: `showItem|${item.item}`, title: item.name, note });

/** One thing up close. */
export const asDetail = (item) => ({
  item,
  name: item.name,
  kind: item.engraved ? `${RARITY_NAMES[item.rarity]}, engraved` : RARITY_NAMES[item.rarity],
  story: storyOf(item),
});

const canPay = (state, cost) => amountOf(state, 'Materials') >= cost;

export function engraveAction(state, item) {
  const { engraving, noWork } = state.luxuries;
  if (item.engraved) return null;
  return {
    label: noWork || `Engrave it, ${engraving} materials`,
    go: `engrave|${item.item}`,
    disabled: Boolean(noWork) || !canPay(state, engraving),
  };
}

/** For the whole colony. A keepsake cannot be shared out. */
function shareAction({ treatIn }, item) {
  if (/Keepsakes|Jewellery/.test(item.kind)) return null;
  return {
    label: treatIn ? `Share one again in ${sols(treatIn)}` : 'Share it with your people',
    go: `shareWithPeople|${item.item}`,
    disabled: treatIn > 0,
  };
}

const sellAction = ({ id, pays, noLuxuries, war }, { item }) =>
  noLuxuries || war ? null : { label: `Sell it for ${pays[item]} materials`, go: `sellLuxury|${id}|${item}` };

/** Who would pay most for it, without walking round to ask everybody. */
export function bestOffers(state, { item }) {
  return [...cityOffer(state, item), ...colonyOffers(state, item)];
}

const cityOffer = ({ city }, item) =>
  city.places?.includes('Market')
    ? [
        {
          go: `sellInCity|${item}`,
          title: `Sell it in ${city.name}`,
          note: `${city.pays[item]} credits`,
        },
      ]
    : [];

function colonyOffers(state, item) {
  return state.rivals
    .filter((r) => !r.beaten && !r.war && !r.noLuxuries)
    .sort((a, b) => b.pays[item] - a.pays[item])
    .slice(0, MOST_OFFERS)
    .map((r) => ({
      go: `sellLuxury|${r.id}|${item}`,
      title: `Sell to ${r.name}`,
      note: `${r.pays[item]} materials`,
    }));
}

/** Everything you own, or the one that was picked. Guns hang on a wall of their own. */
export function collectionScreen(state, picked) {
  const { makes, found, all, noWork, awards } = state.luxuries;
  const owned = state.luxuries.owned.filter((item) => !isGun(item));
  const mine = owned.find((o) => o.item === picked);
  if (mine)
    return {
      detail: asDetail(mine),
      offers: bestOffers(state, mine),
      share: shareAction(state, mine),
      engrave: engraveAction(state, mine),
    };
  const making = makes.find((m) => `make:${m.id}` === picked);
  if (making)
    return {
      detail: asDetail(making),
      make: {
        label: noWork || `Make it, ${making.cost} materials`,
        go: `makeKeepsake|${making.id}`,
        disabled: Boolean(noWork) || !canPay(state, making.cost),
      },
    };
  return {
    progress: `${found} of ${all} found`,
    awards,
    owned: owned.map((item) => asCard(item, RARITY_NAMES[item.rarity])),
    makes: makes.map((item) => ({
      ...asCard(item, `${item.cost} materials`),
      go: `showItem|make:${item.id}`,
    })),
  };
}

function sendAction(rival, item) {
  const onlyPipe = rival.war && item.id !== 'peacepipe';
  const why = (onlyPipe && 'You are at war') || (rival.giftIn && `Again in ${sols(rival.giftIn)}`);
  return {
    label: why || `Send it to ${leaderName(rival)}`,
    go: `sendLuxury|${rival.id}|${item.item}`,
    disabled: Boolean(why),
  };
}

function buyAction(state, { id, noLuxuries }, item) {
  return {
    label: noLuxuries || `Buy it, ${item.cost} materials`,
    go: `buyLuxury|${id}|${item.id}`,
    disabled: Boolean(noLuxuries) || !canPay(state, item.cost),
  };
}

/** What of yours they would take for it: as rare, and not from their own cellar. The least rare first. */
const swapsFor = (state, rival, wanted) =>
  rival.noLuxuries
    ? []
    : state.luxuries.owned
        .filter((mine) => mine.rarity >= wanted.rarity && mine.home !== rival.id)
        .sort((a, b) => a.rarity - b.rarity)
        .slice(0, MOST_SWAPS)
        .map((mine) => ({
          ...asCard(mine, 'Give this for it'),
          go: `swapLuxury|${rival.id}|${mine.item}|${wanted.id}`,
        }));

function greatGifts({ luxuries }, { lessons, giftIn, war }) {
  const isWaiting = Boolean(giftIn || war);
  const pause = (war && 'You are at war') || (giftIn && `Again in ${sols(giftIn)}`);
  return [
    lessons.length && {
      go: 'pickWho|lesson',
      title: 'Share a discovery',
      note: pause || (lessons.length > 1 ? `Pick one of ${lessons.length}` : lessons[0].name),
      disabled: isWaiting,
    },
    luxuries.spare && {
      go: 'pickWho|move',
      title: 'Send them somebody',
      note: pause || 'Pick who moves there for good',
      disabled: isWaiting,
    },
  ].filter(Boolean);
}

export function luxuryScreen(state, rival, picked) {
  const mine = state.luxuries.owned.find((o) => o.item === picked);
  if (mine)
    return {
      detail: asDetail(mine),
      taste: taste(rival, mine),
      action: sendAction(rival, mine),
      sell: sellAction(rival, mine),
    };
  const theirs = rival.cellar.find((o) => `their:${o.id}` === picked);
  if (theirs)
    return {
      detail: asDetail(theirs),
      action: buyAction(state, rival, theirs),
      swaps: swapsFor(state, rival, theirs),
    };
  return {
    name: rival.name,
    owned: state.luxuries.owned.map((item) => asCard(item, taste(rival, item) || RARITY_NAMES[item.rarity])),
    great: greatGifts(state, rival),
    cellar: rival.cellar.map((item) => ({
      ...asCard(item, `${item.cost} materials`),
      go: `showItem|their:${item.id}`,
    })),
    noLuxuries: rival.noLuxuries,
  };
}

const REACTIONS = [
  (leader, name) => `${leader} smiles. They make ${name} themselves`,
  (leader) => `${leader} says a polite thank you`,
  (leader, name) => `${leader} opens it at once. A good choice, ${name}`,
  (leader, name) => `${leader} loves it: ${name}`,
];

/** What came of sending one. `after` is how things stand once they have it. */
export function sentText(after, { id, kind, home, name }) {
  if (id === 'peacepipe') return `${leaderName(after)} shares the peace pipe. A diplomat will be heard`;
  const delight = home === after.id ? 0 : after.tastes[kind];
  if (delight < 0) return `${leaderName(after)} asks if that was a threat: ${name}`;
  return REACTIONS[delight](leaderName(after), name);
}

/** The luxury a piece of news is about, if it is about one. */
export const itemInNews = (event, state) =>
  [...state.luxuries.owned].reverse().find(({ name }) => event.text.includes(`: ${name}`));

export const luxuriesLink = ({ luxuries }) => ({
  go: 'open|luxuries',
  title: 'Luxuries and keepsakes',
  note: `You have ${luxuries.owned.filter((item) => !isGun(item)).length}`,
});
