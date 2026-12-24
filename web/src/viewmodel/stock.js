// One store: where it comes from, where it goes, and every way to get more of it.
import { blueprintKey } from './buildings.js';
import { perSol, resource } from './colony.js';
import { luxuriesLink } from './luxuries.js';
import { shownAmount, sols } from './format.js';

const ABOUT = {
  Water: 'A little leaks away every sol.',
  Food: 'Greenhouses grow it while people work inside.',
  Power: 'From sunlight. Dust and storms cut it.',
  Materials: 'Pays for everything you build.',
  Stone: 'Walls, turrets, towers, shelters and bigger domes need it.',
  Fuel: 'Trips burn it.',
};
const RUNNING_OUT_SOLS = 12;
const FULL_SHARE = 0.98;
const PLACES = 'open|map||places';

const gain = (kind, amount) => `+${amount} ${kind.toLowerCase()} a sol`;

/** A new building of this kind, if there is one that makes the store. */
function build(state, kind, store, title) {
  const item = state.catalog.find((i) => i.kind === kind && i.tier === 1);
  return {
    go: `open|build|${blueprintKey(item)}`,
    title,
    note: item.makes[store] ? gain(store, item.makes[store]) : '',
  };
}

/** A better one of what you have, if that makes more. */
function upgrade(state, kind, store, title, note) {
  const building = state.modules.find((m) => m.kind === kind && m.next);
  if (!building) return null;
  const more = building.nextMakes[store];
  return {
    go: `open|build|up:${kind}`,
    title,
    note: note || `${building.makes[store] || 0} → ${more} each`,
  };
}

const onTheMap = (title, note, go = PLACES) => ({ go, title, note });

function findIce(state) {
  const ice = state.map.find(
    (site) => site.kind === 'Ice' && (site.deposit || (site.reachable && site.state === 'Detected')),
  );
  return ice
    ? onTheMap('Go to the ice', 'Build an ice mine', `open|map|${ice.id}`)
    : onTheMap('Look for ice', 'For an ice mine');
}

const WAYS = {
  Power: (state) => [
    build(state, 'Generator', 'Power', 'Build solar panels'),
    upgrade(state, 'Generator', 'Power', 'Better solar panels'),
  ],
  Food: (state) => [
    build(state, 'Greenhouse', 'Food', 'Build a greenhouse'),
    upgrade(state, 'Greenhouse', 'Food', 'Better greenhouse'),
  ],
  Fuel: (state) => [
    build(state, 'FuelPlant', 'Fuel', 'Build a fuel plant'),
    upgrade(state, 'FuelPlant', 'Fuel', 'Better fuel plant'),
  ],
  Materials: (state) => [
    build(state, 'Quarry', 'Materials', 'Build a quarry'),
    upgrade(state, 'Quarry', 'Materials', 'Better quarry'),
    onTheMap('Send a trip', 'Bring some home'),
  ],
  Stone: (state) => [
    build(state, 'Quarry', 'Stone', 'Build a quarry'),
    upgrade(state, 'Quarry', 'Stone', 'Better quarry'),
  ],
  Water: (state) => [
    findIce(state),
    build(state, 'Greenhouse', 'Water', 'Build a greenhouse'),
    upgrade(state, 'LifeSupport', 'Water', 'Better recycler', 'Leaks less'),
  ],
};

/** More room: a new building, or a bigger one in place of what stands there. */
function moreRoom(state, store) {
  const next = state.catalog.find((i) => i.kind === 'StorageDepot' && i.tier === 1);
  const small = state.modules.find((m) => m.kind === 'StorageDepot' && m.next);
  return [
    small && {
      go: `open|module|${small.id}`,
      title: 'Bigger storage',
      note: `Your ${small.name.toLowerCase()} becomes a ${small.next.toLowerCase()}`,
    },
    {
      go: `open|build|${blueprintKey(next)}`,
      title: 'Build storage',
      note: `Holds more ${store.toLowerCase()}`,
    },
  ];
}

/** Stone stands with the materials: the two pay for buildings together. */
function stoneLine(state) {
  const stone = resource(state, 'Stone');
  return stone
    ? {
        go: 'open|stock|Stone',
        title: `Stone: ${shownAmount(stone.amount)}`,
        note: ABOUT.Stone,
      }
    : { go: 'open|build|Quarry1', title: 'Stone: none', note: 'It comes from a quarry' };
}

const NEXT_SEASON = { Spring: 'Summer', Summer: 'Autumn', Autumn: 'Winter', Winter: 'Spring' };
const WHAT_IT_DOES = {
  Spring: '',
  Summer: ' The sun is strong, but dust storms are likely.',
  Autumn: '',
  Winter: ' The sun is weak, and heating takes more power.',
};

function seasonLine({ weather: { season, seasonLeft, temp } }) {
  return `${season}, ${temp}°C outside.${WHAT_IT_DOES[season]} ${NEXT_SEASON[season]} in ${sols(seasonLeft)}.`;
}

export function stockScreen(state, name) {
  const stock = resource(state, name);
  const isFull = stock.cap > 0 && stock.amount >= stock.cap * FULL_SHARE;
  const storageHelps = /Materials|Food/.test(name);
  return {
    name,
    about: name === 'Power' ? `${seasonLine(state)} ${ABOUT.Power}` : ABOUT[name],
    amount: shownAmount(stock.amount),
    cap: stock.cap,
    alongside: name === 'Materials' ? [stoneLine(state), luxuriesLink(state)] : [],
    ledger: stock.ledger,
    change: perSol(stock),
    solsLeft: stock.sols,
    isUrgent: stock.sols != null && stock.sols < RUNNING_OUT_SOLS,
    isFull,
    ways: [...WAYS[name](state), ...(storageHelps ? moreRoom(state, name) : [])].filter(Boolean),
  };
}
