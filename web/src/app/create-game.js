// Puts the game together: the world, the interface, and the commands that connect them.
import { saves } from '../data/saves.js';
import { sim } from '../data/sim.js';
import { basePicture, picture, portrait } from '../scene/map.js';
import { World } from '../scene/world.js';
import { UI } from '../view/ui.js';
import { buildingCommands } from './commands/building.js';
import { flyingCommands } from './commands/flying.js';
import { leaderCommands } from './commands/leaders.js';
import { menuCommands } from './commands/menu.js';
import { banditCommands } from './commands/bandits.js';
import { missionCommands, neighbourCommands } from './commands/neighbours.js';
import { peopleCommands } from './commands/people.js';
import { raidCommands } from './commands/raids.js';
import { selectionCommands } from './commands/selection.js';
import { settingsCommands } from './commands/settings.js';
import { shootoutCommands } from './commands/shootout.js';
import { staffingCommands } from './commands/staffing.js';
import { travelCommands } from './commands/travel.js';
import { Game } from './game.js';
import { followScreen } from './screens-in-world.js';
import { solCommands } from './sol.js';
import { handleTap } from './taps.js';

const COMMAND_GROUPS = [
  menuCommands,
  peopleCommands,
  staffingCommands,
  selectionCommands,
  buildingCommands,
  neighbourCommands,
  leaderCommands,
  missionCommands,
  banditCommands,
  shootoutCommands,
  travelCommands,
  flyingCommands,
  raidCommands,
  settingsCommands,
  solCommands,
];
const TITLE_SITE = 'utopia';
const TITLE_SEED = 7;
const TITLE_TIME = 0.69;

/** The title screen plays over a real colony. */
function showTitleScene(world) {
  sim.start(TITLE_SITE, TITLE_SEED);
  world.ground.build(TITLE_SITE, TITLE_SEED);
  world.sync(sim.state());
  world.slots = {};
  world.time = TITLE_TIME;
  world.home(true);
}

export function createGame(canvas, root) {
  const world = new World(canvas);
  const game = new Game(world);
  const commands = {};
  game.ui = new UI(root, {
    commands,
    queries: {
      forecast: sim.forecast,
      huntOdds: sim.huntOdds,
      teamWorth: sim.teamWorth,
      pictureOf: (name) => picture(world, name),
      basePictureOf: (id, buildings) => basePicture(world, id, buildings),
      portraitOf: (colony) => portrait(world, colony),
      shareExplored: () => world.map.known,
    },
    events: {
      onScreen: (name, arg) => followScreen(game, name, arg),
      onSelectPlace: (id) => world.map.choose(id),
      onWholeMap: () => world.map.view(),
    },
  });
  for (const group of COMMAND_GROUPS) Object.assign(commands, group(game, commands));
  world.onTap = (buildingId, person, x, y) => handleTap(game, commands, { buildingId, person, x, y });
  world.onAim = (x, z) => game.placement.moveTo(x, z);
  showTitleScene(world);
  game.ui.showTitle(saves.read(), sim.sites());
  return { game, commands };
}
