// The log: which page something belongs on, and whether it was good for you.
import { COLONY_NAMES } from '../content/rivals.js';

const FIGHT_KINDS = /^(raid|prisoner|death|theft|kidnap|bandits)$/;
const COLONY_KINDS = /^(spy|talk|revolt|hello|city)$/;
const PEOPLE_KINDS = /^(join|level|crew|contact)$/;
const BAD_KINDS = /^(raid|fail|claim|death|theft|kidnap|quiet|short|flare|meteor|quake)$/;
const GOOD_KINDS = /^(good|join|built|level|found|home|drop|contact|revolt|science|absorb|city)$/;

export function pageOf({ kind, text, fx }) {
  if (FIGHT_KINDS.test(kind) || /raid|wounded|beat |took over|took back|driven off/.test(text)) return 'war';
  if (COLONY_KINDS.test(kind) || fx || COLONY_NAMES.test(text)) return 'out';
  return PEOPLE_KINDS.test(kind) ? 'people' : 'base';
}

export function toneOf({ kind, text }) {
  if (BAD_KINDS.test(kind) || /wounded|was hurt|took over|driven off|lights are going out/.test(text))
    return 'worse';
  return GOOD_KINDS.test(kind) ? 'better' : '';
}

/** The entries of one page, newest first. Each knows whether it is new and whether it starts a sol. */
export function logEntries(history, page, unreadCount) {
  const shown = history
    .map((entry, index) => ({ ...entry, isNew: index < unreadCount, tone: toneOf(entry) }))
    .filter((entry) => !page || pageOf(entry) === page);
  return shown.map((entry, index) => ({ ...entry, startsSol: shown[index - 1]?.sol !== entry.sol }));
}
