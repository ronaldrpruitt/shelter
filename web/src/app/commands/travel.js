// Trips, drones, and places away from home.
import { sim } from '../../data/sim.js';
import { tripTo } from '../../viewmodel/colony.js';
import { sols } from '../../viewmodel/format.js';

const joinIds = (ids) => [...(ids || [])].join();

export const travelCommands = (game) => {
  const { ui, world } = game;
  return {
    /** Sends them and gets on with things. */
    launch(siteId) {
      const { team, escort } = ui.choice;
      const refusal = sim.launch(siteId, joinIds(team), joinIds(escort));
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.close();
      game.refresh();
      const trip = tripTo(game.state, siteId);
      if (!trip.walk && !trip.jet) world.travel(true);
      ui.say('note', `They will be there in ${sols(trip.sols)}`);
      game.save();
    },
    recallTrip: (siteId) => game.attempt(sim.recallTrip(siteId), 'They are turning round'),
    /** To a base of ours that raiders hold. */
    help(outpostId) {
      const refusal = sim.sendHelp(outpostId, joinIds(ui.choice.team));
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.say('note', 'Help is on the way');
      ui.close();
      game.update();
    },
    /** Sends a drone, which flies and reports by itself. */
    fly(siteId) {
      const refusal = sim.sendDrone(siteId);
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      const go = `open|map|fly-${siteId}`;
      ui.say('note', 'The drone is on its way. It reports back in 2 sols', { go });
      game.update();
      if (!world.map.on) ui.close();
    },
    /** Goes to look at a place of yours. */
    visit: (siteId) => ui.open('visit', siteId),
  };
};
