// Giving, trading and making the fine things.
import { sim } from '../../data/sim.js';
import { personNamed, rivalById } from '../../viewmodel/colony.js';
import { sentText } from '../../viewmodel/luxuries.js';

/** Whose it was stays behind the star. */
const withStar = (item) => item.replace(/^[^@]+/, '$&*');

/** `deal` does something to a neighbour and says what came of it. */
export function luxuryCommands(game, deal) {
  const { ui } = game;
  const owned = (item) => game.state.luxuries.owned.find((o) => o.item === item);

  /** The answer appears on the shelf, not beside the thing that has gone. */
  function dealOnce(...args) {
    const picked = ui.choice.item;
    ui.choice.item = '';
    if (!deal(...args)) ui.choice.item = picked;
  }

  return {
    sendLuxury(id, item) {
      const present = owned(item);
      const refusal = sim.sendLuxury(id, item);
      dealOnce(id, refusal, refusal ? '' : sentText(rivalById(sim.state(), id), present));
    },
    buyLuxury(id, wanted) {
      const { name, cellar } = rivalById(game.state, id);
      const { name: what } = cellar.find((o) => o.id === wanted);
      dealOnce(id, sim.buyLuxury(id, wanted), `${name} sold you this: ${what}`);
    },
    swapLuxury(id, yours, theirs) {
      const { cellar } = rivalById(game.state, id);
      const { name } = cellar.find((o) => o.id === theirs);
      const given = owned(yours).name;
      dealOnce(id, sim.swapLuxury(id, yours, theirs), `Swapped. ${name} for ${given}`);
    },
    shareDiscovery(id, scienceId) {
      const { name, lessons } = rivalById(game.state, id);
      const lesson = lessons.find((l) => l.id === Number(scienceId));
      deal(
        id,
        sim.shareDiscovery(id, Number(scienceId)),
        `You taught ${name} about ${lesson.name.toLowerCase()}`,
      );
    },
    sendPerson(id, personId) {
      const leaving = personNamed(game.state, personId);
      deal(id, sim.sendPerson(id, personId), `${leaving} went to live at ${rivalById(game.state, id).name}`);
    },
    sellLuxury(id, item) {
      const { name } = owned(item);
      const { pays, name: colony } = rivalById(game.state, id);
      dealOnce(id, sim.sellLuxury(id, item), `${colony} paid ${pays[item]} materials for this: ${name}`);
    },
    shareWithPeople(item) {
      const { name } = owned(item);
      if (game.attempt(sim.shareWithPeople(item), `Your people loved this: ${name}`)) ui.choice.item = '';
      ui.fill();
    },
    engrave(item) {
      const { name } = owned(item);
      if (game.attempt(sim.engrave(item), `Engraved: ${name}`)) ui.choice.item = withStar(item);
      ui.fill();
    },
    makeKeepsake(id) {
      const { name } = game.state.luxuries.makes.find((m) => m.id === id);
      if (game.attempt(sim.makeKeepsake(id), `Your workshop made this: ${name}`)) ui.choice.item = id;
      ui.fill();
    },
  };
}
