// Dealing with outlaws: go after them, pay them, or take them in.
import { sim } from '../../data/sim.js';
import { gangById } from '../../viewmodel/colony.js';

export const banditCommands = (game) => {
  const { ui } = game;
  const finish = (refusal, success) => {
    if (!refusal) ui.close();
    game.attempt(refusal, success);
  };
  return {
    huntGang: (id) =>
      finish(sim.huntGang(id, [...(ui.choice.team || [])].join()), 'Your team is on its way. Back in 2 sols'),
    postBounty: (id) => game.attempt(sim.postBounty(id), 'The bounty is up. Hunters will hear about it'),
    payGang(id) {
      const names = gangById(game.state, id).holds.join(' and ');
      finish(sim.payGang(id), `${names} is free`);
    },
    offerHome(id) {
      const { name } = gangById(game.state, id);
      finish(sim.offerHome(id), `${name} will live with you from now on`);
    },
  };
};
