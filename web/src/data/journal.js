// The diary of the colony: what happened, and what it changed.

const MOST_ENTRIES = 160;

export class Journal {
  constructor(entries = []) {
    this.entries = entries;
    /** Written since the diary was last opened. */
    this.unreadCount = 0;
    /** How many were new when it was opened. */
    this.newCount = 0;
  }

  add(entry) {
    this.entries.unshift({ ...entry, fx: entry.fx?.length ? entry.fx : undefined });
    this.entries.length = Math.min(this.entries.length, MOST_ENTRIES);
    this.unreadCount += 1;
  }

  markRead() {
    this.newCount = this.unreadCount;
    this.unreadCount = 0;
  }
}
