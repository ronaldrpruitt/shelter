// Who is out in the street: people with somewhere to go, people who stopped to talk, and a robot with a broom.
import { angleBetween, randomBetween, randomItem } from '../maths.js';
import { ClunkerFigure } from './clunkers.js';
import { STREET } from './facades.js';
import { Townsman } from './townsfolk.js';

/** Somebody in the city is as tall as they really are. */
export const LIFE_SIZE = 1 / 0.42;
const WALK = 1.15, // metres a second
  CLEAR = { side: 1.25, ahead: 4.5, too: 0.85 }, // how wide a way round you people go, and from how far. In metres
  LANES = [-2.1, -1.2, 1.3, 2.2],
  ENDS = [STREET.from - 2, STREET.to + 1],
  TALKING = ['talk', 'explain', 'nod', 'laugh', 'armsCrossed'];

export class Crowd {
  constructor(group, count, robots) {
    this.group = group;
    this.walkers = Array.from({ length: count }, (_, i) => this.addWalker(i));
    this.talkers = [
      [-2.7, -19.5],
      [2.75, -15],
      [2.6, 14.4],
    ].flatMap(([x, z], i) => this.addPair(x, z, 40 + i * 2));
    this.sweeper = this.add(new ClunkerFigure({ id: 'street', job: 0 }), 0.4, -3);
    this.sweeper.heading = 1.6;
    this.shown = robots.map((clunker, i) => this.showRobot(clunker, i));
  }

  add(figure, x, z) {
    figure.scale.setScalar(LIFE_SIZE);
    figure.position.set(x, 0, z);
    this.group.add(figure);
    return { figure, x, z, heading: 0 };
  }

  addWalker(i) {
    const z = randomBetween(ENDS[1], ENDS[0]),
      way = i % 2 ? 1 : -1,
      person = this.add(new Townsman(i + 1), 0, z);
    return Object.assign(person, {
      way,
      x: this.laneFor(way),
      pace: WALK * randomBetween(0.8, 1.15),
      wait: 0,
      aside: 0,
    });
  }

  /** Everybody keeps to the right. */
  laneFor = (way) => randomItem(LANES.filter((x) => Math.sign(x) === -way)) + randomBetween(-0.25, 0.25);

  addPair(x, z, seed) {
    return [-1, 1].map((side, i) => {
      const person = this.add(new Townsman(seed + i), x, z + side * 0.42);
      person.figure.rotation.y = side > 0 ? Math.PI / 2 : -Math.PI / 2;
      return Object.assign(person, { pose: randomItem(TALKING), wait: randomBetween(2, 6) });
    });
  }

  /** The old robots for sale stand in a row in the yard. */
  showRobot({ clunker, x, z, turn }) {
    const robot = this.add(new ClunkerFigure(clunker), x, z);
    robot.figure.rotation.y = turn;
    return robot;
  }

  step(dt, eye) {
    for (const person of this.walkers) this.walk(person, dt, eye);
    for (const person of this.talkers) {
      person.wait -= dt;
      if (person.wait < 0) Object.assign(person, { pose: randomItem(TALKING), wait: randomBetween(3, 8) });
      person.figure.act(person.pose, dt);
    }
    this.sweep(dt);
    this.makeRoom(eye);
    for (const { figure } of this.shown) figure.act('', dt);
  }

  walk(person, dt, eye) {
    const { figure } = person;
    if (person.z * person.way > (person.way > 0 ? ENDS[0] : -ENDS[1])) {
      person.way *= -1;
      person.x = this.laneFor(person.way);
    }
    person.z += person.way * person.pace * dt;
    const heading = person.way > 0 ? -Math.PI / 2 : Math.PI / 2;
    figure.rotation.y += angleBetween(figure.rotation.y, heading) * Math.min(1, dt * 5);
    person.aside += (this.asideFor(person, eye) - person.aside) * Math.min(1, dt * 5);
    figure.position.set(person.x + person.aside, 0, person.z);
    figure.act('walk', dt, person.pace);
  }

  /** How far to step out of their lane, to go round whoever is looking. */
  asideFor({ x, z }, eye) {
    const near = 1 - Math.abs(z - eye.z) / CLEAR.ahead;
    if (near <= 0) return 0;
    const wanted = CLEAR.side * Math.min(1, near * 1.8),
      off = x - eye.x;
    if (Math.abs(off) >= wanted) return 0;
    // on the side where there is room
    const isRight = Math.abs(eye.x) > 1 ? eye.x < 0 : off >= 0;
    return (isRight ? wanted : -wanted) - off;
  }

  /** Whoever still ends up right in front of your eyes is not drawn: you would look inside them. */
  makeRoom(eye) {
    for (const { figure } of [...this.walkers, ...this.talkers, this.sweeper])
      figure.visible = Math.hypot(figure.position.x - eye.x, figure.position.z - eye.z) > CLEAR.too;
  }

  /** Slowly up and down the middle, whether there is dust or not. */
  sweep(dt) {
    const { sweeper } = this;
    if (Math.abs(sweeper.z + 3) > 9) sweeper.heading = sweeper.z > -3 ? Math.PI / 2 : -Math.PI / 2;
    sweeper.z -= Math.sin(sweeper.heading) * 0.35 * dt;
    sweeper.figure.position.z = sweeper.z;
    sweeper.figure.rotation.y +=
      angleBetween(sweeper.figure.rotation.y, sweeper.heading) * Math.min(1, dt * 2);
    sweeper.figure.act('sweep', dt, 0.35);
  }
}
