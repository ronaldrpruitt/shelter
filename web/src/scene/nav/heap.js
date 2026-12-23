/** A queue that always gives back the cheapest entry first. Entries are [cost, item]. */
export class Heap {
  constructor() {
    this.entries = [];
  }

  get size() {
    return this.entries.length;
  }

  push(cost, item) {
    const { entries } = this;
    let i = entries.length;
    entries.push([cost, item]);
    while (i) {
      const parent = (i - 1) >> 1;
      if (entries[parent][0] <= cost) break;
      this.swap(parent, i);
      i = parent;
    }
  }

  pop() {
    const { entries } = this,
      cheapest = entries[0],
      last = entries.pop();
    if (!entries.length) return cheapest;
    entries[0] = last;
    let i = 0;
    for (;;) {
      let child = i * 2 + 1;
      if (child >= entries.length) break;
      if (child + 1 < entries.length && entries[child + 1][0] < entries[child][0]) child++;
      if (entries[child][0] >= entries[i][0]) break;
      this.swap(child, i);
      i = child;
    }
    return cheapest;
  }

  swap(a, b) {
    [this.entries[a], this.entries[b]] = [this.entries[b], this.entries[a]];
  }
}
