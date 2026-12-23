// What a tap on the ground, a building or a person means right now.
import { isOverlayOpen } from '../view/overlays.js';

/** Answers whether the tap was an order to attack somebody. */
function attackAt({ raid, selection, world }, x, y) {
  if (!raid || selection.isEmpty) return false;
  const enemyId = raid.pick(x, y);
  if (!enemyId) return false;
  raid.order(selection.ids, 0, 0, enemyId);
  const { p: enemy } = raid.men.get(enemyId);
  world.ping(enemy.x, enemy.z, true);
  return true;
}

/** In a fight a tap picks somebody for an order. Otherwise it opens everything about them. */
function tapPerson(game, commands, person) {
  if (game.raid) {
    if (person.c.free) commands.pickOne(person.id);
    return;
  }
  game.world.crew.greet(person.id);
  game.ui.open('member', person.id);
}

function sendSelected({ world, raid }, commands, buildingId, spot) {
  const building = world.items.get(buildingId);
  const isBuildingFirst = building && (raid || !spot);
  const [x, z] = isBuildingFirst ? [building.x, building.z] : spot;
  commands.send(buildingId, x, z);
}

const canTap = ({ state, world }) => state && !state.over && !isOverlayOpen() && !world.visit;

/** A tap while nobody is waiting for an order. */
function tapBase({ ui, raid }, buildingId) {
  if (!buildingId) ui.close();
  else if (!raid) ui.open('module', buildingId);
}

/** `x` and `y` are on the screen; `person` and `buildingId` are what is under the finger, if anything. */
export function handleTap(game, commands, { buildingId, person, x, y }) {
  if (!canTap(game)) return;
  const { world, ui, raid, placement, selection } = game;
  const spot = world.floor(x, y);
  const hasSelection = !selection.isEmpty;
  if (placement.isActive) {
    placement.moveTo(...(spot || []));
    return;
  }
  if (attackAt(game, x, y)) return;
  if (person && !ui.sheet && (raid || !hasSelection)) tapPerson(game, commands, person);
  else if (hasSelection && (buildingId || spot)) sendSelected(game, commands, buildingId, spot);
  else tapBase(game, buildingId);
}
