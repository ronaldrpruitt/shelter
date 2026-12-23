// Starting, stopping, and moving between windows.
import { saves } from '../../data/saves.js';
import { clearNews } from '../../view/hud.js';

/** The map needs a moment to open before the camera can travel to a place on it. */
const MAP_OPENS_MS = 60;

export const menuCommands = (game, commands) => {
  const { ui, world, sim } = game;

  /** The map with nothing on top of it, looking at a place. A second id stands in if the first is not there. */
  function showOnMap(id, orElse) {
    game.carryOn();
    ui.open('map');
    clearNews();
    setTimeout(() => world.map.watch(id) || (orElse && world.map.watch(orElse)), MAP_OPENS_MS);
  }

  return {
    showOnMap,
    look: showOnMap,
    resume() {
      const save = saves.read();
      if (!save) return;
      if (!game.resume(save)) ui.showTitle(null, sim.sites());
      else if (game.state.raid) commands.alarm();
    },
    land(siteId) {
      game.start(siteId);
      game.stop('You made it down', [
        'Seven people and one robot. Keep everyone alive, and call Earth.',
        'Okonkwo and Vasquez are your security. Rivet, the robot, helps with everything.',
      ]);
    },
    again() {
      game.state = null;
      ui.showTitle(null, sim.sites());
      ui.showLandingSites();
    },
    /** 0, 1 or 4; -1 switches between stopped and the last speed. */
    speed(value) {
      const speed = Number(value);
      if (speed >= 0) game.setSpeed(speed);
      else game.setSpeed(game.speed ? 0 : game.lastSpeed);
    },
    see(name, arg, part) {
      game.carryOn();
      ui.open(name, arg, part);
    },
    recentre() {
      ui.close();
      world.home(false);
    },
    tripDone() {
      game.carryOn();
      commands.celebrate();
    },
  };
};
