// Going into an outlaw camp in person. The clock of the colony waits until it is over.
import { sim } from '../../data/sim.js';
import { Shootout } from '../../scene/shootout.js';
import { listenToKeys } from '../../view/shootout-keys.js';
import { drawShootout, openShootoutHud, showHit, showHurt } from '../../view/shootout-hud.js';
import { clearOverlay } from '../../view/overlays.js';
import { campBeingWatched } from '../../viewmodel/gangs.js';

export const shootoutCommands = (game) => {
  const { ui, world } = game;
  let stopListening = () => {};

  function close() {
    game.flight?.end();
    game.flight = null;
    stopListening();
    document.exitPointerLock?.();
    ui.root.classList.remove('flying');
    clearOverlay();
    game.isPaused = false;
    game.update();
  }

  function finish({ gang, shooter }, hasWon, down) {
    const isHurt = game.flight.health <= 0;
    sim.finishShootout(gang.id, shooter.id, down, isHurt);
    close();
    game.save();
    if (hasWon)
      game.stop('The camp is yours', [`${shooter.name} and the team are on their way home with everything.`]);
    else if (isHurt)
      game.stop(`${shooter.name} was hit`, ['The team pulled back. They are bringing them home.']);
    else ui.say('note', 'The team pulled back');
  }

  return {
    /** `shooterId` is whose eyes it is. The best fighter there, unless somebody else is asked for. */
    shootout(gangId, shooterId) {
      const camp = campBeingWatched(game.state, gangId, shooterId);
      if (!camp || game.flight || game.raid) return;
      ui.close();
      clearOverlay();
      game.selection.clear();
      game.showBar();
      game.isPaused = true;
      ui.root.classList.add('flying');
      const fight = new Shootout(world, camp, {
        tick: drawShootout,
        hit: showHit,
        hurt: showHurt,
        over: (hasWon, down) => finish(camp, hasWon, down),
      });
      game.flight = fight;
      openShootoutHud(fight);
      stopListening = listenToKeys(fight);
    },
    /** Before anybody is hit the team simply does it without you. After that it counts as pulling back. */
    pullBack() {
      const { flight } = game;
      if (!flight) return;
      if (flight.down || flight.health < flight.most) flight.on.over(false, flight.down);
      else close();
    },
  };
};
