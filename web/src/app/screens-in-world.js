// What the 3D view shows for the screen that is open: the building, the map, or a place of yours.
import { Visit } from '../scene/outpost.js';
import { planOf } from '../scene/outpost/plans.js';
import { Siege } from '../scene/outpost/siege.js';
import { outpostAt } from '../viewmodel/colony.js';
import { workersAt } from '../viewmodel/outposts.js';
import { attackOn } from '../viewmodel/siege.js';
import { placeById } from '../viewmodel/place.js';

function showBuilding({ world, state }, id) {
  world.select(id);
  world.coverage(state, id);
  if (id) world.focus(id);
}

function showMap({ world }, name, arg) {
  if (name === 'map') {
    if (!world.map.on) world.map.open();
    world.map.choose(arg);
  } else if (!name || /module|visit/.test(name)) world.map.close();
}

function showOutpost(game, siteId) {
  const { world, state } = game;
  if (world.visit && world.visit.site !== siteId) world.visit.end();
  if (!siteId || world.visit) return;
  const place = placeById(state, siteId);
  const outpost = outpostAt(state, siteId);
  if (place && outpost) new Visit(world, place, planOf(outpost), workersAt(outpost)).site = siteId;
  const attack = attackOn(state, siteId);
  if (!attack) return;
  new Siege(world, { ...attack, isThere: game.landingAt !== siteId }).site = siteId;
  game.landingAt = null;
}

/** These are about the main base, or show something else altogether. */
const LEAVES_A_VISIT = /^(map|module|build)$/;

/** `name` is null when the last screen closes. Whoever is looking at another place then goes on looking. */
export function followScreen(game, name, arg) {
  const { world, state, ui } = game;
  game.isPaused = Boolean(name || state?.over);
  if (name) game.placement.cancel();
  showBuilding(game, name === 'module' ? arg : null);
  if (!name && !world.visit) world.goal = null;
  if (LEAVES_A_VISIT.test(name)) world.visit?.end();
  showMap(game, name, arg);
  if (name === 'visit') showOutpost(game, arg);
  ui.root.classList.toggle('visiting', Boolean(world.visit));
  if (state) game.showBar();
}
