// Dealing with outlaws: go after them, pay them, or take them in.
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';
import { gangById } from '../../viewmodel/colony.js';

export const banditCommands = (game) => {
  const { ui } = game;
  const finish = (refusal, success) => {
    if (!refusal) ui.close();
    game.attempt(refusal, success);
  };
  /** The page stays open and shows what changed. */
  const act = (refusal, success) => {
    game.attempt(refusal, success);
    ui.fill({ isFresh: true });
  };
  return {
    huntGang: (id) =>
      finish(sim.huntGang(id, [...(ui.choice.team || [])].join()), 'Your team is on its way. Back in 2 sols'),
    postBounty: (id) => game.attempt(sim.postBounty(id), 'The bounty is up. Hunters will hear about it'),
    payGang(id) {
      const names = gangById(game.state, id).holds.join(' and ');
      finish(sim.payGang(id), `${names} is free`);
    },
    payGold(id, item) {
      const names = gangById(game.state, id).holds.join(' and ');
      finish(sim.payGangInGold(id, item), `${names} is free. They took the gold`);
    },
    startManhunt(id, hunterId, amount) {
      const { name } = game.state.crew.find((c) => c.id === hunterId);
      act(
        sim.startManhunt(id, hunterId, Number(amount)),
        `${name} is after ${gangById(game.state, id).name} now`,
      );
    },
    addToHunt(id, amount) {
      if (isOverlayOpen()) game.carryOn();
      act(sim.addToHunt(id, Number(amount)), `Your hunter has ${amount} more to spend`);
    },
    callHunter: (id) => act(sim.callHunterHome(id), 'Your hunter is on the way home'),
    endHunt(id, verdict) {
      const { leader } = gangById(game.state, id);
      act(sim.endManhunt(id, Number(verdict)), `The order is out. Next sol you know about ${leader}`);
    },
    offerHome(id) {
      const { name } = gangById(game.state, id);
      finish(sim.offerHome(id), `${name} will live with you from now on`);
    },
  };
};
