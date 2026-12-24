// How the player likes the screen, kept in this browser for every colony. Private browsing can refuse storage.
const PREFIX = 'shelter.likes.';
/** Used as well, so that a choice holds until the page closes even without storage. */
const remembered = new Map();

export const preferences = {
  read(key) {
    if (remembered.has(key)) return remembered.get(key);
    try {
      return JSON.parse(localStorage.getItem(PREFIX + key));
    } catch {
      return null;
    }
  },
  write(key, value) {
    remembered.set(key, value);
    try {
      localStorage.setItem(PREFIX + key, JSON.stringify(value));
    } catch {
      // it still holds until the page closes
    }
  },
};
