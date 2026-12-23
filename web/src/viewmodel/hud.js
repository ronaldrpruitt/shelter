// The bars round the edge of the screen: stores, weather, and everything that is under way.
import { approvalCard } from './approval.js';
import { OUTPOST_ICONS } from '../content/places.js';
import { perSol } from './colony.js';
import { listOf, shownAmount, signed, sols, wholeNumber } from './format.js';

const LOW_SOLS = 12;
const LOW_SHARE = 0.1;
const MOST_OUTPOST_CHIPS = 4;

function trendOf(change) {
  if (Math.abs(change) <= 0.05) return '';
  return change > 0 ? 'up' : 'dn';
}

function storeGauge(stock) {
  const isLow = stock.sols != null ? stock.sols < LOW_SOLS : stock.amount < stock.cap * LOW_SHARE;
  const change = perSol(stock);
  const lowText = stock.sols != null ? sols(stock.sols) : 'low';
  return {
    name: stock.name,
    amount: shownAmount(stock.amount),
    change: signed(change),
    trend: trendOf(change),
    lowText: isLow ? lowText : '',
    share: stock.cap ? Math.min(1, stock.amount / stock.cap) : 0,
    description: `${stock.name}, ${wholeNumber(stock.amount)} of ${wholeNumber(stock.cap)}, ${signed(change)} each sol`,
  };
}

function weatherWarning({ flare, flareIn, storm, left, warning }) {
  if (flare) return `Solar flare: ${sols(flare)}`;
  if (flareIn) return `Solar flare in ${sols(flareIn)}`;
  if (storm) return `Dust storm: ${sols(left)}`;
  return warning > 0 ? `Dust storm in ${sols(warning)}` : '';
}

const chip = (go, icon, label, text) => ({ go, icon, label, text });

const tripChips = ({ trips }) =>
  trips.map((trip) => {
    const arrival = `${trip.phase === 'Outbound' ? 'there' : 'home'} in ${sols(trip.sols)}`;
    return chip(`open|map|${trip.site}`, 'map', `${listOf(trip.team)}: ${arrival}`, trip.sols);
  });

const missionChips = ({ missions }) =>
  missions
    .filter((m) => m.sols != null)
    .map((m) => chip(`open|map|${m.rival}`, 'eye', `${listOf(m.team)}: back in ${sols(m.sols)}`, m.sols));

const droneChips = ({ drones }) =>
  Object.entries(drones.out)
    .filter(([target]) => target !== 'charging')
    .map(([target, solsLeft]) =>
      target === 'rebuilding'
        ? chip('open|build|DronePad1', 'drone', `New drone: ${sols(solsLeft)}`, solsLeft)
        : chip(`open|map|${target}`, 'drone', `Drone: ${sols(solsLeft)}`, solsLeft),
    );

function labChips({ science }) {
  if (!science.finds.length || !science.lab) return [];
  const label = `The lab is studying ${science.things[science.finds[0]]}`;
  return [chip('open|science', 'flask', label, science.sols > 0 ? science.sols : '!')];
}

const outpostChips = ({ outposts }) =>
  outposts
    .filter((o) => o.site && !o.silent)
    .slice(0, MOST_OUTPOST_CHIPS)
    .map((o) => chip(`visit|${o.site}`, OUTPOST_ICONS[o.name] || 'home', o.name, o.name));

export const storeGauges = (state) => state.resources.map(storeGauge);

/** The line under the hint: goals, people, weather, and what is out there. */
export const statusLine = (state) => ({
  goals: state.objectives.map((goal) => goal.met),
  people: state.crew.length - state.humanoids.count,
  robots: state.humanoids.count,
  approval: approvalCard(state),
  warning: weatherWarning(state.weather),
  underWay: [tripChips, missionChips, droneChips, labChips].flatMap((chips) => chips(state)),
  outposts: outpostChips(state),
});
