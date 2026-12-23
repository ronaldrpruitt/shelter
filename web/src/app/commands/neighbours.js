// Dealing with the other colonies: talking, trading, and less friendly things.
import { MISSION } from '../../content/rivals.js';
import { sim } from '../../data/sim.js';
import { relationChanges } from '../../viewmodel/changes.js';
import { thanksFrom } from '../../viewmodel/audience.js';
import { rivalById } from '../../viewmodel/colony.js';
import { termsText } from '../../viewmodel/talks.js';
import { luxuryCommands } from './luxuries.js';
import { isOverlayOpen } from '../../view/overlays.js';

const joinIds = (ids) => [...(ids || [])].join();

const DEPARTURES = {
  [MISSION.scout]: 'They left quietly. Back in 3 sols',
  [MISSION.attack]: 'Your team is on its way. Back in 5 sols',
  [MISSION.help]: 'Help is on the way. Back in 5 sols',
};
const QUIET_DEPARTURE = 'They left quietly. Back in 5 sols';

const SIGNED = {
  Trade: (name) => `${name} trades with you now`,
  Peace: (name) => `You are at peace with ${name}`,
  Alliance: (name) => `${name} is your ally now`,
  Union: (name) => `${name} is part of your colony now, with its base and its people`,
};

const agreed = ({ name, terms, war }) =>
  `Deal with ${name}: ${termsText(terms).toLowerCase()}${war ? '. The war is over' : ''}`;

export const neighbourCommands = (game, commands) => {
  const { ui } = game;

  /**
   * Something you did to a neighbour. It goes in the log with what came of it.
   * Answers whether it worked.
   */
  function deal(rivalId, refusal, news) {
    if (refusal) return game.attempt(refusal);
    const before = game.state;
    game.update();
    const changes = relationChanges(before, game.state, rivalId, 1);
    const isOnScreen = ui.sheet === 'map' && ui.arg === rivalId;
    ui.setAnswer(rivalId, news, changes);
    ui.say('deal', news, { go: `open|map|${rivalId}|talk`, fx: changes, isQuiet: isOnScreen });
    ui.fill({ isFresh: true });
    return true;
  }
  const nameOf = (id) => rivalById(game.state, id).name;

  return {
    sendDiplomat(id) {
      const { name, diplomat } = rivalById(game.state, id);
      ui.choice.missionKind = null;
      deal(id, sim.sendDiplomat(id), `${diplomat} is on the way to ${name}. Back in 3 sols`);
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
    propose(id) {
      const { name, step } = rivalById(game.state, id);
      const news = SIGNED[step](name);
      if (deal(id, sim.propose(id), news)) commands.celebrate();
    },
    letThemJoin(id) {
      const { name } = rivalById(game.state, id);
      if (isOverlayOpen()) game.carryOn();
      if (deal(id, sim.letThemJoin(id), SIGNED.Union(name))) commands.celebrate();
    },
    bid(id, size) {
      const { name, bidding } = rivalById(game.state, id);
      deal(id, sim.bid(id, Number(size)), `You offered ${bidding?.sizes[size]} materials for ${name}`);
    },
    buy(id) {
      const { name } = rivalById(game.state, id);
      if (deal(id, sim.buy(id), SIGNED.Union(name))) commands.celebrate();
    },
    declareWar(id) {
      const { name } = rivalById(game.state, id);
      ui.choice.missionKind = null;
      deal(id, sim.declareWar(id), `You are at war with ${name}`);
    },
  };
};

/** Sending people out, and those who are caught on either side. */
export const missionCommands = (game) => {
  const { ui, world } = game;

  /** They take off here and come down there. Whoever is busy with something else is not dragged along. */
  function flyToTheFight(id) {
    ui.say('note', 'Your guards are in the hopper. Back in 2 sols', { go: `visit|${id}` });
    world.travel(true, () => {
      game.landingAt = id;
      if (!ui.sheet && !isOverlayOpen() && !game.raid && !game.flight) ui.open('visit', id);
    });
  }
  return {
    ransom: () => game.attempt(sim.ransom(), 'They are free'),
    mission(id, kind) {
      const refusal = sim.sendMission(id, Number(kind), joinIds(ui.choice.team), ui.choice.building);
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.close();
      game.update();
      const isByHopper = game.state.missions.some((m) => m.hopper && m.rival === id);
      if (isByHopper && Number(kind) === MISSION.help) flyToTheFight(id);
      else ui.say('note', DEPARTURES[kind] || QUIET_DEPARTURE);
    },
    prisoner(fate) {
      const news = sim.prisoner(Number(fate));
      ui.close();
      if (news) ui.say('spy', news, { go: '' });
      game.update();
    },
  };
};
