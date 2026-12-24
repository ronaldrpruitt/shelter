// The saved games, kept in this browser. Private browsing can refuse storage; the game still runs.
const OWN = 'shelter.save.1';
/** The ready-made colony of test mode has a place of its own, so it never touches the player's game. */
const READY_MADE = 'shelter.ready.1';
const LAST_PLAYED = 'shelter.last';

/** Answers null when storage is refused or holds nonsense. */
function attempt(action) {
  try {
    return action();
  } catch {
    return null;
  }
}

let current = attempt(() => localStorage.getItem(LAST_PLAYED)) === READY_MADE ? READY_MADE : OWN;

const select = (key) => {
  current = key;
  attempt(() => localStorage.setItem(LAST_PLAYED, key));
};

export const saves = {
  get isReadyMade() {
    return current === READY_MADE;
  },
  read: () => attempt(() => JSON.parse(localStorage.getItem(current))),
  write: (save) => attempt(() => localStorage.setItem(current, JSON.stringify(save))),
  clear: () => attempt(() => localStorage.removeItem(current)),
  hasReadyMade: () => Boolean(attempt(() => localStorage.getItem(READY_MADE))),
  useOwn: () => select(OWN),
  useReadyMade: () => select(READY_MADE),
};
