// Orders to one person.
import { ORDER } from '../../content/people.js';
import { sim } from '../../data/sim.js';
import { asLabel } from '../../viewmodel/format.js';
import { jobOf } from '../../viewmodel/jobs.js';
import { inText } from '../../viewmodel/outposts.js';
import { findPerson } from '../../viewmodel/people.js';

const SOLS_AT_HOME = 20;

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

function newJobText(name, order) {
  if (order === ORDER.guard) return `${name} is in security now`;
  return order === ORDER.auto ? `${name} helps wherever it is needed` : `${name} has a new job`;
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
  const news = `${sent} is guarding the ${inText(outpost)}`;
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
      if (place.map) commands.showOnMap(place.map, place.orElse, true);
      else lookAtHome(game, person, place.building);
      selection.lookUp(id);
    },
    /** Off a mine. They are not sent straight back: somebody else goes. */
    bringHome(id) {
      const { name } = personById(game, id);
      if (!game.attempt(sim.bringHome(id), `${name} is back at the base`)) return;
      (game.meta.rested ||= {})[id] = game.state.sol + SOLS_AT_HOME;
      game.save();
      ui.fill({ isFresh: true });
    },
    standDown(id) {
      const person = personById(game, id);
      if (!game.attempt(sim.standDown(id), standDownNews(person))) return;
      const figure = world.crew.people.get(id);
      if (!figure) return;
      figure.hold = null;
      if (figure.out && person.free) world.crew.now(figure, null);
    },
    /** Opens a building with everybody who could work there. */
    sendInto(buildingId) {
      ui.open('module', buildingId);
      ui.choice.isPicking = true;
      ui.fill({ isFresh: true });
    },
    post(id, buildingId) {
      const left = jobOf(game.state, personById(game, id));
      const refusal = sim.post(id, buildingId);
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      world.crew.sendTo(id, buildingId);
      ui.choice.isPicking = false;
      game.update();
      const { name } = game.state.modules.find((m) => m.id === buildingId);
      const before = left.startsWith('Works') ? `, not ${left.replace('Works ', '')}` : '';
      ui.say('good', `${personById(game, id).name} works in the ${name.toLowerCase()} now${before}`);
    },
    order(id, order) {
      const refusal = sim.order(id, Number(order));
      if (refusal) ui.say('fail', asLabel(refusal));
      else ui.say('good', newJobText(personById(game, id).name, Number(order)));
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
      const news = `${personById(game, id).name} is guarding the ${inText(outpostById(game, outpostId))}`;
      game.attempt(sim.sendGuard(id, outpostId), news);
    },
    callHome(id) {
      game.attempt(sim.callGuardHome(id), `${personById(game, id).name} is back at the base`);
    },
  };
};
