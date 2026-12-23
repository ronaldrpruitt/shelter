// Old bottles, sweets and keepsakes: what you own, what others have, and what their leaders like.
import { KIND_ICONS, LUXURY_LOOKS, RARITY_NAMES } from '../content/luxuries.js';
import { leaderName } from './audience.js';
import { amountOf } from './colony.js';
import { sols } from './format.js';

const TASTES = [
  'They make that themselves',
  'They were polite about it',
  'They enjoyed it',
  'They love these',
];
const MOST_SWAPS = 4;

const taste = (rival, { kind, home }) => (home === rival.id ? TASTES[0] : (TASTES[rival.tastes[kind]] ?? ''));

const asCard = (item, note) => ({ item, go: `showItem|${item.item}`, title: item.name, note });

/** One thing up close. */
const asDetail = (item) => ({
  item,
  name: item.name,
  kind: item.engraved ? `${RARITY_NAMES[item.rarity]}, engraved` : RARITY_NAMES[item.rarity],
  icon: KIND_ICONS[item.kind],
  story: LUXURY_LOOKS[item.id][2],
});

const canPay = (state, cost) => amountOf(state, 'Materials') >= cost;

function engraveAction(state, item) {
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
  if (item.kind === 'Keepsakes') return null;
  return {
    label: treatIn ? `Share one again in ${sols(treatIn)}` : 'Share it with your people',
    go: `shareWithPeople|${item.item}`,
    disabled: treatIn > 0,
  };
}

const sellAction = ({ id, pays, noLuxuries, war }, { item }) =>
  noLuxuries || war ? null : { label: `Sell it for ${pays[item]} materials`, go: `sellLuxury|${id}|${item}` };

/** Everything you own, or the one that was picked. */
export function collectionScreen(state, picked) {
  const { owned, makes, found, all, noWork, awards } = state.luxuries;
  const mine = owned.find((o) => o.item === picked);
  if (mine)
    return { detail: asDetail(mine), share: shareAction(state, mine), engrave: engraveAction(state, mine) };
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

function greatGifts({ luxuries }, { id, lesson, giftIn, war }) {
  const isWaiting = Boolean(giftIn || war);
  const pause = giftIn ? `Again in ${sols(giftIn)}` : '';
  return [
    lesson && {
      go: `shareDiscovery|${id}`,
      icon: 'star',
      title: 'Share a discovery',
      note: pause || lesson,
      disabled: isWaiting,
    },
    luxuries.spare && {
      go: `sendPerson|${id}`,
      icon: 'crew',
      title: 'Send them somebody',
      note: pause || `${luxuries.spare} moves there for good`,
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
  return REACTIONS[delight](leaderName(after), name);
}

/** The luxury a piece of news is about, if it is about one. */
export const itemInNews = (event, state) =>
  [...state.luxuries.owned].reverse().find(({ name }) => event.text.includes(`: ${name}`));

export const luxuriesLink = ({ luxuries }) => ({
  go: 'open|luxuries',
  icon: 'wine',
  title: 'Luxuries and keepsakes',
  note: `You have ${luxuries.owned.length}`,
});
