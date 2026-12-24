// Guns from the wall: who carries which.
import { sim } from '../../data/sim.js';

export function gunCommands(game) {
  const { ui } = game;
  const owned = (item) => game.state.luxuries.owned.find((o) => o.item === item);
  return {
    giveGun(personId, item) {
      const { name } = game.state.crew.find((c) => c.id === personId);
      if (game.attempt(sim.giveGun(personId, item), `${name} carries it now: ${owned(item).name}`))
        ui.choice.item = '';
      ui.fill({ isFresh: true });
    },
    takeGun(personId) {
      const { name, gun } = game.state.crew.find((c) => c.id === personId);
      game.attempt(sim.takeGun(personId), `${name} hung it on the wall: ${gun.name}`);
      ui.fill({ isFresh: true });
    },
  };
}
