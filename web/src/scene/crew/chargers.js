// Robots' batteries, and the stalls where they charge and are repaired.
import { stallsOf } from '../models/robotStations.js';

/** Under this a robot stops what it is doing and goes to charge. A full battery is 1. */
const LOW = 0.25;
const SECONDS_OF_WORK = 150,
  SECONDS_TO_FILL = 26;

export class Chargers {
  constructor(crew) {
    this.crew = crew;
    /** Each is { at: [x, z], face: [x, z], isForRepairs }. */
    this.docks = [];
  }

  /** Finds the stalls again after anything is built: the one by the door, and those of every robot bay. */
  place(shelter, buildings) {
    const bays = buildings.filter((item) => item.kind === 'RobotBay' && !item.build);
    this.docks = [...shelter.stalls, ...bays.flatMap((bay) => stallsOf(bay.model, bay.group.matrixWorld))];
  }

  /** A stall nobody else is using or walking to. The ones with a repair arm are for repairs first. */
  freeDock(person, action) {
    const others = [...this.crew.people.values()].filter((other) => other !== person && other.out),
      free = this.docks.filter((dock) => !others.some((other) => other.dock === dock)),
      isRepair = action === 'repair';
    return free.find((dock) => dock.isForRepairs === isRepair) || free[0];
  }

  /** Walks to a stall and stays there: to fill up, or for as long as the repair takes. */
  visit(person, action, seconds) {
    const dock = this.freeDock(person, action);
    if (!dock) return null;
    person.dock = dock;
    return [{ go: dock.at }, { do: action, face: dock.face, t: seconds }];
  }

  secondsToFill({ battery }) {
    return Math.max(10, (1 - battery) * SECONDS_TO_FILL);
  }

  /** Batteries run down while robots are out and about, and fill up on a charger. */
  step(dt) {
    const robots = [...this.crew.people.values()].filter((person) => person.c?.humanoid),
      isCrowded = robots.length > this.docks.length;
    for (const person of robots) {
      person.battery ??= 0.35 + Math.random() * 0.65;
      const isCharging = isOnDock(person) || (isCrowded && !person.out);
      if (isCharging) person.battery = Math.min(1, person.battery + dt / SECONDS_TO_FILL);
      else if (person.out) person.battery = Math.max(0, person.battery - dt / SECONDS_OF_WORK);
      if (!person.out || !person.todo.some(({ do: action }) => /charge|repair/.test(action)))
        person.dock = null;
    }
  }
}

export const isOnDock = ({ out, todo }) => out && /charge|repair/.test(todo[0]?.do);

export const isLow = ({ c, battery }) => Boolean(c?.humanoid) && battery < LOW;
