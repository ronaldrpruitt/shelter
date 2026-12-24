// The player takes the stick of the drone. Time on the ground waits for them.
import { inText } from '../../viewmodel/outposts.js';
import { sim } from '../../data/sim.js';
import { Flight } from '../../scene/flight.js';
import { REACH } from '../../scene/map.js';
import * as flightHud from '../../view/flight-hud.js';
import { clearOverlay } from '../../view/overlays.js';
import { outpostAt, rivalById } from '../../viewmodel/colony.js';
import { placesOnMap } from '../../viewmodel/map-places.js';
import { attackOn } from '../../viewmodel/siege.js';
import { outpostAlert } from '../../viewmodel/news.js';

const SEEN_RADIUS = 27;
const SEEN_GRID = 14;
const TOO_CLOSE_TO_HOME = 48;
const ROUGH_GROUND = 0.5;

const toGrid = (value) => Math.round(value / SEEN_GRID) * SEEN_GRID;

/** Remembers the ground under the drone, so it stays on the map. */
function rememberGround(meta, { x, z }) {
  const flownOver = (meta.air ??= []);
  const patch = [toGrid(x), toGrid(z), SEEN_RADIUS];
  if (!flownOver.some(([px, pz]) => px === patch[0] && pz === patch[1])) flownOver.push(patch);
}

/** Back to the colony. Answers what the drone found. */
function endFlight(game) {
  const { found } = game.flight;
  sim.land();
  game.flight.end();
  game.flight = null;
  game.ui.root.classList.remove('flying');
  clearOverlay();
  game.isPaused = false;
  game.update();
  return found;
}

const flightEvents = (game, commands) => ({
  seen(place) {
    // said again after landing, where nobody is busy flying
    if (outpostAt(game.state, place.id)) game.answer = place;
    game.flight.found.push(place.id);
    const kind = /raider|soldiers/.test(place.text) ? 'raid' : 'drone';
    game.ui.say(kind, place.text, { go: `open|map|${place.id}` });
  },
  /** A shot hit something, or a missile landed. Answers whether the attackers gave up. */
  struck(colonyId, { attackers, defenders, building }, isMissile) {
    const { seen, ...state } = sim.strike(colonyId, attackers, defenders, building, isMissile);
    game.flight.state = { ...game.flight.state, ...state };
    for (const { id: kind, text } of seen)
      game.ui.say(kind, text, { go: colonyId && `open|map|${colonyId}` });
    if (isMissile && !seen.length) game.ui.say('note', 'It hit nothing');
    return seen.some(({ id: kind }) => kind === 'relief');
  },
  tick(flight) {
    rememberGround(game.meta, flight);
    flightHud.drawFlightGauges(flight);
  },
  frame: flightHud.drawFlightNames,
  low: () => game.ui.say('short', 'Battery low. Flying itself home', { go: '' }),
  view: () => commands.view(),
  tag: () => commands.tag(),
  home: () => commands.flyHome(),
  landed() {
    const found = endFlight(game);
    game.ui.say('good', 'The drone is home. It needs a sol to charge');
    const { answer } = game;
    game.answer = null;
    if (answer) {
      const { title, lines, buttons } = outpostAlert(answer, game.state);
      game.stop(title, lines, buttons);
    } else if (found.length) game.ui.open('map', found.at(-1));
  },
  lost(reason) {
    const found = endFlight(game);
    const consolation = found.length ? 'What it saw is on your map.' : '';
    game.stop('You lost the drone', [`${reason}. A new one takes 10 sols.`, consolation]);
  },
});

/** Where it heads by itself: the place or colony asked for, or a base of ours that has gone quiet. */
function headFor({ state, flight }, siteId) {
  const rival = rivalById(state, siteId);
  if (rival && flight.aimAt(rival.id, rival.name)) {
    flightHud.showFlightTarget(rival.name);
    return;
  }
  const outpost = siteId
    ? outpostAt(state, siteId)
    : state.outposts.find((o) => o.silent && o.raiders == null);
  if (outpost && flight.aimAt(outpost.site, outpost.name))
    flightHud.showFlightTarget(`the ${inText(outpost)}`);
}

/** What stands out there. Colonies and the city have a name over them. */
function everythingBelow(state) {
  const named = new Map(placesOnMap(state).map((place) => [place.id, place]));
  const nameOf = ({ id }) => {
    const { name, mood } = named.get(id) || {};
    return { name, mood };
  };
  const city = [...named.values()].filter(({ kind }) => kind === 'City');
  return [
    ...sim.below().map((place) => ({
      ...place,
      ...(place.kind === 'Rival' ? nameOf(place) : {}),
      attack: attackOn(state, place.id),
    })),
    ...city.map(({ id, kind, name, model, x, y }) => ({ id, kind, name, model, x, y, mood: 'friend' })),
  ];
}

function takeOff(game, commands) {
  const { ui, world } = game;
  ui.close();
  game.selection.clear();
  game.showBar();
  game.isPaused = true;
  game.meta.flown = game.state.sol;
  game.flight = new Flight(world, everythingBelow(game.state), sim.fly, flightEvents(game, commands));
  game.flight.found = [];
  ui.root.classList.add('flying');
  flightHud.openFlightHud(game.flight);
}

export const flyingCommands = (game, commands) => ({
  pilot(siteId) {
    if (game.flight || game.raid) return;
    const refusal = sim.takeOff();
    if (refusal) {
      game.ui.say('fail', refusal);
      return;
    }
    takeOff(game, commands);
    headFor(game, siteId);
  },
  /** Through the camera, or from behind. */
  view() {
    game.flight.first = !game.flight.first;
  },
  fireMissile: () => game.flight.missiles.fire(),
  flyHome() {
    game.flight.home = !game.flight.home;
    flightHud.drawFlightGauges(game.flight);
  },
  /** Marks the ground below as a place for a second base. */
  tag() {
    const { flight, ui } = game;
    const roughness = flight.rough();
    const id = sim.tag(flight.x / REACH, -flight.z / REACH, roughness);
    if (!id) {
      const isNear = flight.range < TOO_CLOSE_TO_HOME;
      ui.say('fail', isNear ? 'Too close to home' : 'Not here. Too close to another place');
      return;
    }
    flight.found.push(id);
    flight.light(flight.x, flight.z);
    const ground =
      roughness > ROUGH_GROUND
        ? 'Rough ground: easy to defend, slow to build'
        : 'Flat ground: quick to build';
    ui.say('good', `Marked. ${ground}`);
  },
});
