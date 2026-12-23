// Says once when a store runs low, and is ready to say it again after it has recovered.

const isLow = (stock) =>
  stock.sols != null ? stock.sols < 20 : stock.name === 'Materials' && stock.amount < 15;

function hasRecovered(stock) {
  if (stock.sols != null) return stock.sols > 60;
  return stock.name !== 'Materials' || stock.amount > 60;
}

export class StoreWarnings {
  #warned = new Set();

  /** What is low from the start is no news. */
  startFrom(state) {
    this.#warned = new Set(state.resources.filter(isLow).map((stock) => stock.name));
  }

  /** A store that just ran low, or nothing. */
  next(state) {
    const stock = state.resources.find((s) => isLow(s) && !this.#warned.has(s.name));
    for (const s of state.resources) if (hasRecovered(s)) this.#warned.delete(s.name);
    return stock;
  }

  markWarned(stock) {
    this.#warned.add(stock.name);
  }
}
