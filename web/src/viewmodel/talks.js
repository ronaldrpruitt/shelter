// Getting on with a neighbour: a diplomat, their terms, regular trade, and what there is to sign next.
import { LUXURIES } from '../content/luxuries.js';
import { SPEAK } from '../content/leaders.js';
import { BIDDING_TEXT, LADDER, TRADE_HINTS } from '../content/rivals.js';
import { speakChoice } from './audience.js';
import { amountOf } from './colony.js';
import { asLabel, sols } from './format.js';

/** Below this they do not like you. */
export const DISLIKE = -8;

const amountText = (amount, what) => `${amount} ${what.toLowerCase()}`;

/** What they want, as the thing you would do about it. */
export function termsText({ give, giveAmount, get, getAmount }) {
  if (!getAmount) return `Pay ${amountText(giveAmount, give)}`;
  if (!giveAmount) return `Take ${amountText(getAmount, get)}`;
  return `Give ${amountText(giveAmount, give)}, get ${amountText(getAmount, get)}`;
}

/** What meeting their terms is good for. */
export function termsOutcome({ war, fault, relation }) {
  if (war) return 'Ends the war';
  return fault || relation < DISLIKE ? 'Settles it between you' : 'They will trust you more';
}

function termsChoice(rival) {
  const { id, terms } = rival;
  return {
    go: `acceptTerms|${id}`,
    icon: 'check',
    title: termsText(terms),
    note: terms.why ? asLabel(terms.why) : `${termsOutcome(rival)}. ${sols(terms.sols)} left`,
    disabled: Boolean(terms.why),
  };
}

const CHANCES = ['They will say no', 'They will probably say no', 'They might agree'];
const PURPOSES = { you: 'They will name a price', they: 'Ask them to pay for what they did' };

function diplomatChoice({ id, noTalks, talks, fault, diplomat }) {
  return {
    go: `sendDiplomat|${id}`,
    icon: 'crew',
    title: 'Send a diplomat',
    note:
      asLabel(noTalks) ||
      CHANCES[talks] ||
      PURPOSES[fault] ||
      `${diplomat} goes. Experience gets you a better deal`,
    disabled: Boolean(noTalks),
  };
}

export const needsDiplomat = ({ trading, fault, war, relation }) =>
  !trading || Boolean(fault) || war || relation < DISLIKE;

function talksChoice(rival) {
  if (rival.terms) return [termsChoice(rival)];
  return needsDiplomat(rival) ? [diplomatChoice(rival)] : [];
}

function tradeChoices({ id, trading, offers, tradeIn }) {
  if (!trading) return [];
  const noteFor = (offer) => {
    if (tradeIn) return `Next convoy in ${sols(tradeIn)}`;
    const isNeededAtHome = offer.why?.startsWith('your own');
    return `For ${amountText(offer.giveAmount, offer.give)}${isNeededAtHome ? '. Your people need it' : ''}`;
  };
  return offers.map((offer, index) => ({
    go: `trade|${id}|${index}`,
    icon: 'deal',
    title: `Get ${amountText(offer.getAmount, offer.get)}`,
    note: noteFor(offer),
    disabled: Boolean(tradeIn || offer.why),
  }));
}

function ladderChoice({ id, step, stepWhy, stepCost }) {
  const next = LADDER[step];
  if (!next) return [];
  return [
    {
      go: `propose|${id}`,
      icon: 'star',
      title: next.title,
      note:
        asLabel(stepWhy) || [next.note, stepCost && `Costs ${stepCost} materials`].filter(Boolean).join('. '),
      disabled: Boolean(stepWhy),
    },
  ];
}

function needChoice(state, { id, need }) {
  if (!need) return [];
  return [
    {
      go: `sendNeed|${id}`,
      icon: need.what,
      title: `Send ${amountText(need.amount, need.what)}`,
      note: `They asked. ${sols(need.sols)} left`,
      disabled: amountOf(state, need.what) < need.amount,
    },
  ];
}

function pleaChoice({ id, plea }) {
  if (!plea) return [];
  return [
    {
      go: `letThemJoin|${id}`,
      icon: 'deal',
      title: 'Let them join you',
      note: `They asked. ${sols(plea)} left`,
    },
  ];
}

const BID_NAMES = ['A small offer', 'A fair offer', 'A generous offer'];

/** They look for somebody to take them in: one offer, of three sizes. */
function bidChoices(state, { id, bidding }) {
  if (!bidding || bidding.yours) return [];
  return bidding.sizes.map((size, index) => ({
    go: `bid|${id}|${index}`,
    icon: 'deal',
    title: BID_NAMES[index],
    note: `${size} materials`,
    disabled: amountOf(state, 'Materials') < size,
  }));
}

/** How the bidding stands, in words. */
export function biddingText({ bidding }) {
  if (!bidding) return '';
  if (bidding.yours) return `You offered ${bidding.yours} materials. They choose in ${sols(bidding.sols)}.`;
  return `They look for a colony to take them in. ${sols(bidding.sols)} left. ${BIDDING_TEXT}`;
}

function buyChoice(state, { id, price }) {
  if (!price) return [];
  return [
    {
      go: `buy|${id}`,
      icon: 'deal',
      title: 'Buy their colony',
      note: `${price} materials. An ally may join for less`,
      disabled: amountOf(state, 'Materials') < price,
    },
  ];
}

function giftChoice(state, { id, bought, giftIn }) {
  let note = `${state.gift} materials`;
  if (giftIn) note = `Again in ${sols(giftIn)}`;
  if (bought) note = 'Presents will not get you further';
  return {
    go: `gift|${id}`,
    icon: 'Materials',
    title: 'Send materials',
    note,
    disabled: Boolean(giftIn || bought) || amountOf(state, 'Materials') < state.gift,
  };
}

const luxuryChoice = ({ war }) => ({
  go: `work|${LUXURIES}`,
  icon: 'wine',
  title: war ? 'Send a peace pipe' : 'Luxuries',
  note: war ? 'If you have one' : 'Give, sell, buy or swap',
});

/** What trade is for, or how to use it. */
export const tradeHint = ({ trading, war, bidding }) => {
  if (war || bidding) return '';
  return trading ? TRADE_HINTS.after : TRADE_HINTS.before;
};

/** Everything friendly there is to do with them, the most pressing first. */
export const friendlyChoices = (state, rival) => [
  ...pleaChoice(rival),
  ...bidChoices(state, rival),
  ...needChoice(state, rival),
  speakChoice(rival, SPEAK),
  ...talksChoice(rival),
  ...tradeChoices(rival),
  ...ladderChoice(rival),
  ...buyChoice(state, rival),
  luxuryChoice(rival),
  giftChoice(state, rival),
];
