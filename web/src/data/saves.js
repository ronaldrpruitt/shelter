// The saved game, kept in this browser. Private browsing can refuse storage; the game still runs.
const KEY = 'shelter.save.1';

export const saves = {
  read() {
    try {
      return JSON.parse(localStorage.getItem(KEY));
    } catch {
      return null;
    }
  },
  write(save) {
    try {
      localStorage.setItem(KEY, JSON.stringify(save));
    } catch {
      // play on unsaved
    }
  },
  clear() {
    try {
      localStorage.removeItem(KEY);
    } catch {
      // nothing was kept
    }
  },
};
