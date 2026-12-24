// Bringing colonies closer: treaties, and everything that makes one of them part of yours.
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';
import { personNamed, rivalById } from '../../viewmodel/colony.js';
import { joinedAlert } from '../../viewmodel/news.js';
import { deal as dealWith } from './deal.js';

const SIGNED = {
  Trade: (name) => `${name} trades with you now`,
  Peace: (name) => `You are at peace with ${name}`,
  Alliance: (name) => `${name} is your ally now`,
  Union: (name) => `${name} is part of your colony now, with its base and its people`,
};

export const unionCommands = (game, commands) => {
  const deal = (...what) => dealWith(game, ...what);

  /** A whole colony became part of yours. If it was the last one, there is something bigger to celebrate. */
  function welcomeColony(name, id) {
    if (commands.celebrate()) return;
    const { title, lines, buttons } = joinedAlert(name, id);
    game.stop(title, lines, buttons);
  }

  return {
    propose(id) {
      const { name, step } = rivalById(game.state, id);
      const news = SIGNED[step](name);
      if (!deal(id, sim.propose(id), news)) return;
      if (step === 'Union') welcomeColony(name, id);
      else commands.celebrate();
    },
    letThemJoin(id) {
      const { name } = rivalById(game.state, id);
      if (isOverlayOpen()) game.carryOn();
      if (deal(id, sim.letThemJoin(id), SIGNED.Union(name))) welcomeColony(name, id);
    },
    bid(id, size) {
      const { name, bidding } = rivalById(game.state, id);
      deal(id, sim.bid(id, Number(size)), `You offered ${bidding?.sizes[size]} materials for ${name}`);
    },
    /** The first time for a price, and once more for a lower one. */
    askToSell(id, personId) {
      const { name } = rivalById(game.state, id);
      deal(
        id,
        sim.askToSell(id, personId),
        `${personNamed(game.state, personId)} is on the way to ${name}. Back in 3 sols`,
      );
    },
    buy(id) {
      const { name } = rivalById(game.state, id);
      if (isOverlayOpen()) game.carryOn();
      if (deal(id, sim.buy(id), SIGNED.Union(name))) welcomeColony(name, id);
    },
  };
};
