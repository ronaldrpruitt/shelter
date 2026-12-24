// The city: what it takes to found one, what stands there, and what every place in it has to offer.
import { CITY_PLACES, CLUNKER_JOBS, CLUNKER_PASTS, CLUNKER_QUALITY, SHARE_WORDS } from '../content/city.js';
import { SKILLS } from '../content/people.js';
import { amountOf } from './colony.js';
import { asLabel, listOf, sols } from './format.js';
import { asCard, asDetail } from './luxuries.js';

const USUAL_SHARE = 0.5;
const WARE = 'ware:';

/** The nearest everyday word for a part of something. */
export const shareWords = (share) =>
  SHARE_WORDS.reduce((best, words) =>
    Math.abs(words[0] - share) < Math.abs(best[0] - share) ? words : best,
  )[1];

// ------------------------------------------------------------ founding it ---
function whyNotNow(state, { materials, stone }) {
  if (state.city.whyNot) return asLabel(state.city.whyNot);
  if (amountOf(state, 'Materials') < materials) return `Needs ${materials} materials`;
  return amountOf(state, 'Stone') < stone ? `Needs ${stone} stone, from a quarry` : '';
}

function foundingScreen(state, choice) {
  const share = Number(choice.share) || USUAL_SHARE;
  const isHalfway = choice.spot === 'halfway';
  const plan = state.city.shares.find((s) => s.share === share);
  const whyNot = whyNotNow(state, plan);
  return {
    kind: 'founding',
    isPossible: !state.city.whyNot,
    share,
    shares: state.city.shares.map((s) => [s.share, shareWords(s.share)]),
    spot: isHalfway ? 'halfway' : 'near',
    spotNote: isHalfway
      ? 'More people pass by, so it earns more. The rail line is longer.'
      : 'Close to your base. A short, cheap rail line.',
    materials: plan.materials,
    stone: plan.stone,
    partners: listOf(plan.partners.map((p) => p.name)),
    action: {
      label: whyNot || 'Found the city',
      go: `foundCity|${isHalfway ? 1 : 0}|${share}`,
      disabled: Boolean(whyNot),
    },
  };
}

// ------------------------------------------------------------ all of it ---
const isBuilt = ({ city }, name) => city.places.includes(name);

/** Everything there is to do there. The board hangs there from the first sol. */
function doorsOf(state) {
  const { city, clunkers } = state;
  const market = isBuilt(state, 'Market');
  return [
    market && door('market', 'Market', `${city.wares.length} things for sale`),
    market && door('yard', 'Clunker yard', `${city.yard.length} old robots`),
    isBuilt(state, 'Bar') && door('bar', 'Bar', 'Rumours, and people looking for work'),
    isBuilt(state, 'Bar') && { go: 'sitDown', title: 'Card table', note: 'Blackjack for credits' },
    door('wanted', 'Wanted board', `${state.gangs.length} wanted`),
    clunkers.length > 0 && door('robots', 'Your old robots', `You have ${clunkers.length}`),
  ].filter(Boolean);
}
const door = (part, title, note) => ({ go: `showPart|${part}`, title, note });

const offerOf = ({ name, cost, sols: time, whyNot }) => ({
  go: `buildInCity|${name}`,
  title: name === 'Rail' ? 'Rail line' : name,
  text: CITY_PLACES[name],
  cost,
  time: sols(time),
  whyNot: asLabel(whyNot),
});

function workOf({ city }) {
  if (!city.open)
    return {
      name: 'The first dome',
      left: sols(city.opensIn),
      share: Math.max(0, 1 - city.opensIn / city.foundingSols),
    };
  if (!city.work) return null;
  const { name, left, sols: whole } = city.work;
  return { name: name === 'Rail' ? 'Rail line' : name, left: sols(left), share: 1 - left / whole };
}

function overview(state) {
  const { city, credits } = state;
  const partners = listOf(city.partners.map((p) => p.name));
  return {
    kind: 'overview',
    name: city.name,
    people: city.open ? `${city.people} people` : 'Being built',
    yours: shareWords(city.share),
    partners,
    credits,
    income: city.income,
    upkeep: { Materials: city.upkeepMaterials, Power: city.upkeepPower },
    isRunDown: city.runDown,
    work: workOf(state),
    doors: city.open ? doorsOf(state) : [],
    offers: city.open ? city.offers.map(offerOf) : [],
  };
}

// ------------------------------------------------------------ the market ---
function wareDetail({ credits, testing }, ware) {
  const canPay = testing || credits >= ware.cost;
  return {
    ...asDetail(ware),
    action: {
      label: canPay ? `Buy it, ${ware.cost} credits` : `Needs ${ware.cost} credits`,
      go: `buyInCity|${ware.item}`,
      disabled: !canPay,
    },
  };
}

const ownDetail = ({ city }, item) => ({
  ...asDetail(item),
  action: { label: `Sell it for ${city.pays[item.item]} credits`, go: `sellInCity|${item.item}` },
});

function marketScreen(state, picked) {
  const { city, credits, luxuries } = state;
  const ware = city.wares.find((w) => WARE + w.item === picked);
  const own = luxuries.owned.find((o) => o.item === picked);
  const page = { kind: 'market', credits };
  if (ware) return { ...page, detail: wareDetail(state, ware) };
  if (own) return { ...page, detail: ownDetail(state, own) };
  return {
    ...page,
    wares: city.wares.map((w) => ({ ...asCard(w, `${w.cost} credits`), go: `showItem|${WARE}${w.item}` })),
    newIn: sols(city.newWaresIn),
    owned: luxuries.owned.map((item) => asCard(item, `${city.pays[item.item]} credits`)),
    loads: city.loads.map(({ name, kind, pays, enough }) => ({
      go: `sellLoad|${kind}`,
      title: `${city.load} ${name.toLowerCase()}`,
      note: enough ? `${pays} credits` : 'You have less than that',
      disabled: !enough,
    })),
  };
}

// ------------------------------------------------------------ old robots ---
const asClunker = (state, clunker) => {
  const [job, what] = CLUNKER_JOBS[clunker.job];
  let judged = 'Nobody at home knows enough about machines to look it over';
  if (state.judgesClunkers) judged = CLUNKER_QUALITY[clunker.quality];
  return { ...clunker, title: clunker.name, job, what, past: CLUNKER_PASTS[clunker.past], judged, clunker };
};

function yardScreen(state, picked) {
  const { city, credits } = state;
  const chosen = city.yard.find((c) => c.id === picked);
  if (chosen)
    return {
      kind: 'clunker',
      credits,
      ...asClunker(state, chosen),
      actions: [
        {
          label: asLabel(chosen.whyNot) || `Buy it, ${chosen.price} credits`,
          go: `buyClunker|${chosen.id}`,
          disabled: Boolean(chosen.whyNot),
        },
      ],
    };
  return {
    kind: 'yard',
    credits,
    title: 'Clunker yard',
    robots: city.yard.map((c) => ({ ...asClunker(state, c), note: `${c.price} credits` })),
    empty: 'All sold.',
    hint: `New ones in ${sols(city.newYardIn)}. You can keep three.`,
  };
}

function statusOf({ works, backIn, fixed }) {
  if (!works) return backIn > 0 ? `Broken. Back in ${sols(backIn)}` : 'Broken. Needs 4 materials';
  return fixed ? 'Works, and does not break down' : 'Works';
}

function robotsScreen(state, picked) {
  const chosen = state.clunkers.find((c) => c.id === picked);
  if (chosen) {
    const isDone = chosen.fixed;
    return {
      kind: 'clunker',
      ...asClunker(state, chosen),
      status: statusOf(chosen),
      actions: [
        !isDone && {
          label: asLabel(chosen.whyNot) || `Fix it up, ${state.fixClunkerCost} materials`,
          go: `fixClunker|${chosen.id}`,
          disabled: Boolean(chosen.whyNot),
        },
        {
          label: state.halfKit
            ? 'Break it up: completes a set of robot parts'
            : 'Break it up for half a set of parts',
          go: `breakUpClunker|${chosen.id}`,
          isQuiet: true,
        },
      ].filter(Boolean),
    };
  }
  return {
    kind: 'yard',
    title: 'Your old robots',
    robots: state.clunkers.map((c) => ({ ...asClunker(state, c), note: statusOf(c) })),
    empty: 'You have none.',
    hint: state.halfKit ? 'You have half a set of robot parts from one you broke up.' : '',
  };
}

// ------------------------------------------------------------ the bar ---
function barScreen({ city, credits }) {
  const { recruit, noHire, noRumour, rumourPrice, heard } = city;
  return {
    kind: 'bar',
    credits,
    heard,
    rumour: {
      go: 'buyRumour',
      title: 'Buy a round',
      note: asLabel(noRumour) || `Somebody talks. ${rumourPrice} credits`,
      disabled: Boolean(noRumour),
    },
    recruit: recruit && {
      go: 'hireInCity',
      title: `Hire ${recruit.name}`,
      note: asLabel(noHire) || `${SKILLS[recruit.field][0]} ${recruit.level}. ${recruit.price} credits`,
      disabled: Boolean(noHire),
    },
  };
}

const PARTS = {
  market: (state, { item }) => marketScreen(state, item),
  yard: (state, { item }) => yardScreen(state, item),
  robots: (state, { item }) => robotsScreen(state, item),
  bar: barScreen,
  wanted: () => ({ kind: 'wanted' }),
};

/** What has to stand before a page can be shown. */
const NEEDS = { market: 'Market', yard: 'Market', bar: 'Bar' };

/** A page of the city: the whole of it, or one of its places. */
export function cityScreen(state, part, choice) {
  const { city } = state;
  if (!city.founded) return foundingScreen(state, choice);
  const isMissing = NEEDS[part] && !isBuilt(state, NEEDS[part]);
  return PARTS[part] && city.open && !isMissing ? PARTS[part](state, choice) : overview(state);
}
