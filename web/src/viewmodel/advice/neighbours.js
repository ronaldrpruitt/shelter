// How to get on with the others. Advice about people is never an order: each hint can be waved away for good.
import { resource, teamsAway } from '../colony.js';
import { sols } from '../format.js';
import { termsText } from '../talks.js';

const talkHint = (rival, text, sub) => ({
  text,
  sub,
  opt: `talk:${rival.id}`,
  do: `open|map|${rival.id}|talk`,
});

const openToTalk = ({ state, isMuted }) => state.rivals.filter((r) => !r.beaten && !isMuted(`talk:${r.id}`));

/** The rules put the chance of terms in four steps; from here on it is worth going. */
const MIGHT_AGREE = 2;

/** It is over in a few sols, and the others bid too. */
export function bidForColony({ state, materials, isMuted }) {
  const seller = state.rivals.find(
    (r) => r.bidding && !r.bidding.yours && materials >= r.bidding.sizes[0] && !isMuted(`bid:${r.id}`),
  );
  if (!seller) return null;
  return {
    ...talkHint(seller, `Make an offer for ${seller.name}`, `${sols(seller.bidding.sols)} left`),
    opt: `bid:${seller.id}`,
  };
}

const canSendDiplomat = (rival) => !rival.noTalks && !rival.terms;

export function calmDown(context) {
  if (context.basic.bad) return null;
  const angry = openToTalk(context).find((r) => r.war && r.talks && r.raidIn > 3 && canSendDiplomat(r));
  return angry ? talkHint(angry, `Talk to ${angry.name}`, 'Before they attack') : null;
}

export function settleWithTired(context) {
  const tired = openToTalk(context).find(
    (r) => (r.war || r.fault === 'they') && r.talks >= MIGHT_AGREE && canSendDiplomat(r),
  );
  return tired ? talkHint(tired, `Send ${tired.name} a diplomat`, 'They may be ready to settle') : null;
}

export function meetTerms(context) {
  const waiting = openToTalk(context).find((r) => {
    if (!r.terms || r.terms.why) return false;
    const { give, giveAmount } = r.terms;
    return !giveAmount || canSpare(context.state, { what: give, amount: giveAmount });
  });
  return waiting ? talkHint(waiting, `Agree with ${waiting.name}`, termsText(waiting.terms)) : null;
}

function canSpare(state, { what, amount }) {
  const stock = resource(state, what);
  return stock.amount > amount * 2.5 && !(stock.sols < 60);
}

export function sendWhatTheyNeed(context) {
  const asking = openToTalk(context).find((r) => r.need && canSpare(context.state, r.need));
  if (!asking) return null;
  return talkHint(asking, `Help ${asking.name}`, `They ran short of ${asking.need.what.toLowerCase()}`);
}

export function sendDiplomat(context) {
  if (!context.basic.wait || teamsAway(context.state).length) return null;
  const willing = openToTalk(context).find((r) => !r.trading && !r.war && canSendDiplomat(r));
  if (!willing) return null;
  const why =
    willing.fault === 'they' ? 'They robbed or attacked you. Ask them to pay' : 'Hear what they want';
  return talkHint(willing, `Send ${willing.name} a diplomat`, why);
}

const STEP_HINTS = {
  Trade: (name) => [`Trade with ${name}`, 'They are ready to sign'],
  Peace: (name) => [`Make peace with ${name}`, 'Nobody attacks for 60 sols'],
  Alliance: (name) => [`Ally with ${name}`, 'They will fight beside you'],
  Union: (name) => [`Ask ${name} to join you`, 'Their colony would be part of yours'],
};

/** A treaty is cheaper than a lost raid. */
export function signNextStep(context) {
  const willing = openToTalk(context).find((r) => STEP_HINTS[r.step] && !r.stepWhy);
  return willing ? talkHint(willing, ...STEP_HINTS[willing.step](willing.name)) : null;
}

const MOST_GIFTS_BUY = 40;

export function sendGift(context) {
  const { state, materials, nextGoal } = context;
  if (state.sol <= 20 || nextGoal || materials < state.gift + 50) return null;
  const coolest = openToTalk(context)
    .filter((r) => r.trading && r.relation < MOST_GIFTS_BUY && !r.giftIn && !r.bought)
    .sort((a, b) => b.relation - a.relation)[0];
  return coolest ? talkHint(coolest, `Send ${coolest.name} a gift`, 'So they trust you more') : null;
}

function wantedGoods({ basic, brokenCount, materials }) {
  const isSaving = /materials/i.test(basic.text);
  if ((brokenCount && materials < 15) || (isSaving && materials < 60)) return 'Materials';
  return /fuel/i.test(basic.text) ? 'Fuel' : '';
}

/** How much of something the colony keeps for itself. */
function keepBack(state, offer) {
  const isVital = offer.give === 'Food' || offer.give === 'Water';
  return isVital ? (state.crew.length - state.humanoids.count) * 25 : offer.giveAmount * 0.7;
}

export function tradeForGoods(context) {
  const { state, basic, isMuted } = context;
  const wanted = wantedGoods(context);
  if (!basic.wait || !wanted) return null;
  const isGood = (offer) =>
    offer.get === wanted &&
    !offer.why &&
    resource(state, offer.give).amount - offer.giveAmount > keepBack(state, offer);
  const seller = state.rivals.find(
    (r) => !r.beaten && r.trading && !r.tradeIn && !isMuted(`trade:${r.id}`) && r.offers.some(isGood),
  );
  if (!seller) return null;
  return {
    ...talkHint(seller, `Trade with ${seller.name}`, `For ${wanted.toLowerCase()}`),
    opt: `trade:${seller.id}`,
  };
}

/** Peace and alliances rest on trade that goes on. */
export function keepTrading(context) {
  const { state, basic } = context;
  if (!basic.wait) return null;
  const isEasy = (offer) =>
    !offer.why && resource(state, offer.give).amount - offer.giveAmount > keepBack(state, offer);
  const partner = openToTalk(context).find(
    (r) => r.trading && r.treaty !== 'Allied' && !r.tradeIn && r.offers.some(isEasy),
  );
  return partner ? talkHint(partner, `Trade with ${partner.name}`, 'It keeps them on your side') : null;
}
