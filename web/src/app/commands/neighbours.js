// Dealing with the other colonies: talking, trading, and less friendly things.
import { sim } from '../../data/sim.js';
import { thanksFrom } from '../../viewmodel/leaders.js';
import { personNamed, rivalById } from '../../viewmodel/colony.js';
import { termsText } from '../../viewmodel/talks.js';
import { deal as dealWith } from './deal.js';
import { luxuryCommands } from './luxuries.js';
import { isOverlayOpen } from '../../view/overlays.js';

const agreed = ({ name, terms, war }) =>
  `Deal with ${name}: ${termsText(terms).toLowerCase()}${war ? '. The war is over' : ''}`;

export const neighbourCommands = (game) => {
  const { ui } = game;

  const deal = (...what) => dealWith(game, ...what);
  const nameOf = (id) => rivalById(game.state, id).name;

  return {
    sendDiplomat(id, personId) {
      const { name } = rivalById(game.state, id);
      ui.choice.missionKind = null;
      deal(
        id,
        sim.sendDiplomat(id, personId),
        `${personNamed(game.state, personId)} is on the way to ${name}. Back in 3 sols`,
      );
    },
    acceptTerms(id) {
      const rival = rivalById(game.state, id);
      // the answer may come from the alert that brought the terms
      if (isOverlayOpen()) game.carryOn();
      deal(id, sim.acceptTerms(id), agreed(rival));
    },
    sendNeed(id) {
      deal(id, sim.sendNeed(id), thanksFrom(rivalById(game.state, id)));
    },
    askHelp(id, wantsSoldiers) {
      const isForSoldiers = wantsSoldiers === '1';
      const news = `${nameOf(id)} sent you ${isForSoldiers ? 'soldiers' : 'supplies'}`;
      deal(id, sim.askForHelp(id, isForSoldiers), news);
    },
    trade(id, index) {
      const { name, offers } = rivalById(game.state, id);
      const { get, getAmount } = offers[index];
      const news = `Trade done with ${name}. You got ${getAmount} ${get.toLowerCase()}`;
      deal(id, sim.trade(id, Number(index)), news);
    },
    gift(id) {
      const news = `You sent ${nameOf(id)} ${game.state.gift} materials. They liked it`;
      deal(id, sim.gift(id), news);
    },
    ...luxuryCommands(game, deal),
    declareWar(id) {
      const { name } = rivalById(game.state, id);
      ui.choice.missionKind = null;
      deal(id, sim.declareWar(id), `You are at war with ${name}`);
    },
  };
};
