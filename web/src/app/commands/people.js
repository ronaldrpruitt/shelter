// Orders to one person.
import { sim } from '../../data/sim.js';
import { asLabel } from '../../viewmodel/format.js';
import { findPerson } from '../../viewmodel/people.js';

const personById = ({ state }, id) => state.crew.find((c) => c.id === id);
const outpostById = ({ state }, id) => state.outposts.find((o) => o.id === id);

/** Points the camera at somebody at the base: where they walk, or the building they are in. */
function lookAtHome({ world }, person, buildingId) {
  const figure = world.crew.people.get(person.id);
  if (figure?.out) {
    world.goTo(figure.x, figure.z);
    return;
  }
  const home = buildingId || world.crew.home(figure);
  if (!home) return;
  world.focus(home, false);
  world.select(home);
}

function standDownNews(person) {
  if (person.watching) return `${person.name} is coming home`;
  return person.free ? `${person.name} is off duty` : `${person.name} stands down when they are back`;
}

/** One guard goes to one of your places, or they all come back from it. */
function guardOutpost(game, outpostId, isSending) {
  const outpost = outpostById(game, outpostId);
  const refusal = sim.guardOutpost(outpostId, isSending);
  if (refusal) {
    game.ui.say('fail', asLabel(refusal));
    return;
  }
  game.update({ isScreenFresh: true });
  const guards = outpostById(game, outpostId)?.guards || [];
  const sent = guards.find((name) => !outpost.guards.includes(name)) || 'A guard';
  const news = `${sent} is guarding the ${outpost.name.toLowerCase()}`;
  game.ui.say('note', isSending ? news : 'They are back at the base');
}

export const peopleCommands = (game, commands) => {
  const { ui, world, selection } = game;
  return {
    /** Go and see somebody, wherever they are. */
    find(id) {
      const person = personById(game, id);
      if (!person) return;
      const place = findPerson(game.state, person);
      ui.close();
      if (place.map) commands.showOnMap(place.map, place.orElse);
      else lookAtHome(game, person, place.building);
      selection.lookUp(id);
    },
    standDown(id) {
      const person = personById(game, id);
      if (!game.attempt(sim.standDown(id), standDownNews(person))) return;
      const figure = world.crew.people.get(id);
      if (!figure) return;
      figure.hold = null;
      if (figure.out && person.free) world.crew.now(figure, null);
    },
    post(id, buildingId) {
      const refusal = sim.post(id, buildingId);
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      world.crew.sendTo(id, buildingId);
      ui.choice.isPicking = false;
      game.update();
    },
    order(id, order) {
      const refusal = sim.order(id, Number(order));
      if (refusal) ui.say('fail', asLabel(refusal));
      game.update({ isScreenFresh: true });
    },
    /** Better gear, or a lesson. */
    kit(id, what) {
      const { name } = personById(game, id);
      const news = { gear: `${name} has it on`, jet: `${name} can fly now` };
      game.attempt(sim.kit(id, what), news[what] || `${name} trained hard`);
    },
    ward: (outpostId, isSending) => guardOutpost(game, outpostId, isSending === '1'),
    /** This guard, to that outpost. */
    sendGuard(id, outpostId) {
      const news = `${personById(game, id).name} is guarding the ${outpostById(game, outpostId).name.toLowerCase()}`;
      game.attempt(sim.sendGuard(id, outpostId), news);
    },
    callHome(id) {
      game.attempt(sim.callGuardHome(id), `${personById(game, id).name} is back at the base`);
    },
  };
};
