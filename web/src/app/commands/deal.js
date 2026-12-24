// What every deal with a neighbour has in common.
import { relationChanges } from '../../viewmodel/changes.js';

/**
 * Something you did to a neighbour. It goes in the log with what came of it.
 * Answers whether it worked.
 */
export function deal(game, rivalId, refusal, news) {
  const { ui } = game;
  ui.choice.who = '';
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
