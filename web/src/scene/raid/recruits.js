// Finds or makes the figure for each fighter the rules name.
import { Astronaut } from '../crew/astronaut.js';
import { makeOutsider } from '../crew/person.js';

const MUSTER = [0, 12]; // where people gather who have no door to come out of

/** A soldier lent by an ally. */
function makeAlly(crew, { id, x, z }) {
  const at = crew.nav.open(x, z, 6) || MUSTER,
    ally = makeOutsider(id, new Astronaut(), at, { guest: true });
  crew.group.add(ally.figure);
  return ally;
}

function makeRaider(crew, { id, x, z }) {
  const raider = makeOutsider(id, new Astronaut(1.15, true), [x, z], {
    heading: Math.atan2(z, -x),
    start: [x, z],
  });
  crew.group.add(raider.figure);
  return raider;
}

/** One of our own, brought out of doors if need be. Null when they cannot get out. */
function callOut(crew, id) {
  const person = crew.people.get(id);
  if (!person || person.out) return person;
  const door = crew.doors.get(crew.home(person)),
    at = door ? door.out : crew.nav.open(...MUSTER, 6);
  if (!at) return null;
  crew.appear(person, ...at);
  return person;
}

/** The person who fights as `record`, or nothing when there is nobody to draw. */
export function recruit(crew, record) {
  if (record.id.startsWith('ally')) return makeAlly(crew, record);
  return record.ours ? callOut(crew, record.id) : makeRaider(crew, record);
}

/** Where somebody would come into the fight from. */
export function entryPoint(crew, person) {
  if (person.out) return [person.x, person.z];
  return crew.doors.get(crew.home(person))?.out || MUSTER;
}
