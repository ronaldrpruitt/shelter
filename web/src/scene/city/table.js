// The card table in the bar, through your own eyes: green felt, a low lamp, an old robot with very good hands,
// and whoever else turned up tonight.
import * as THREE from 'three';
import { rng } from '../noise.js';
import { at, Hull, PAINTS } from '../models/hull.js';
import { BETWEEN, Card } from './cards.js';
import { ClunkerFigure } from './clunkers.js';
import { LIFE_SIZE } from './crowd.js';
import { Eyes } from './eyes.js';
import { meshOf } from './facades.js';
import { neon } from './signs.js';
import { Townsman } from './townsfolk.js';

const FELT = 0.86, // metres above the floor
  CARD_LIFT = 0.0016,
  SHOE = { x: 0.52, y: FELT + 0.1, z: -0.36 },
  DEALER_Z = -0.26,
  YOURS_Z = 0.3,
  GUEST_SEATS = [
    { x: -1.36, z: -0.2, cards: { x: -0.7, z: 0.1 } },
    { x: 1.36, z: -0.2, cards: { x: 0.7, z: 0.1 } },
    { x: -0.98, z: 0.98, cards: { x: -0.52, z: 0.5 } },
  ],
  STOOL = -0.5, // how much lower somebody sits than they stand
  CHIPS = { 10: '#d9d2c4', 20: '#c5281f', 50: '#2f6fb5', 100: '#26262b' };
const VIEW = {
  wide: { eye: [0, 1.5, 1.34], pitch: -0.31, fov: 58 },
  tall: { eye: [0, 1.6, 1.3], pitch: -0.42, fov: 74 },
};

/** A half moon: straight where the dealer stands, round where people sit. */
function halfMoon(grow) {
  const outline = new THREE.Shape(),
    [wide, deep, back] = [1.12 + grow, 0.98 + grow, 0.46 + grow];
  outline.moveTo(-wide, back);
  outline.lineTo(wide, back);
  outline.absellipse(0, back, wide, deep + back, 0, Math.PI, true);
  return outline;
}

export class CardTable extends Eyes {
  /** guests: the rules' list of who sits there. on: { settled() } once nothing moves any more. */
  constructor(world, spot, guests, on) {
    const view = world.camera.aspect < 1 ? VIEW.tall : VIEW.wide;
    super(world, spot, {
      look: { yaw: -Math.PI / 2, pitch: view.pitch },
      fov: view.fov,
      limits: { pitch: [-0.95, 0.35], yaw: [-Math.PI / 2 - 1.1, -Math.PI / 2 + 1.1] },
    });
    this.on = on;
    this.eye.set(...view.eye);
    this.random = rng(77);
    this.addRoom();
    this.addTable();
    this.addLights();
    this.seat(guests);
    /** Cards by where they lie: 'you0', 'dealer', 'guest1'. */
    this.piles = new Map();
    this.chips = new THREE.Group();
    this.group.add(this.chips);
    this.isBusy = false;
    this.dealing = 0;
    this.poseCamera(0);
  }

  // ------------------------------------------------------------ the room ---
  addRoom() {
    const hull = new Hull(),
      { armour, dark, grey, heat, gold, blue, lamp, printed, orange } = PAINTS,
      wall = (points, look) => hull.skin(points, look, { isOpen: true, gap: 0.03, lift: 0.05, bevel: 0.03 });
    hull.face(printed, [at(-6, 0, 5), at(6, 0, 5), at(6, 0, -5), at(-6, 0, -5)]);
    const across = Array.from({ length: 9 }, (_, i) => 5 - i * 1.25),
      along = Array.from({ length: 8 }, (_, i) => 4 - i * 1.15);
    const heights = [0, 1, 2.4, 3.4];
    wall(
      heights.map((y) => across.map((x) => at(x, y, -4))),
      (row, i) => (row === 1 && i % 3 === 1 ? 'window' : row ? dark : armour),
    );
    wall(
      heights.map((y) => [...along].reverse().map((z) => at(-5, y, z))),
      (row, i) => (row === 1 && i % 2 ? 'window' : row ? dark : armour),
    );
    wall(
      heights.map((y) => along.map((z) => at(5, y, z))),
      (row, i) => (row === 1 && i % 2 ? 'window' : row ? dark : armour),
    );
    hull.face(dark, [at(-5, 3.4, -4), at(5, 3.4, -4), at(5, 3.4, 4), at(-5, 3.4, 4)]);
    // the counter at the back, and bottles in front of the light
    hull.box(dark, 6.4, 1.05, 0.6, 0, 0.53, -3);
    hull.box(armour, 6.5, 0.07, 0.76, 0, 1.09, -3);
    hull.box(heat, 6.4, 0.05, 0.04, 0, 0.98, -2.66);
    for (const y of [1.45, 1.95, 2.45]) {
      hull.box(grey, 6, 0.04, 0.3, 0, y, -3.75);
      hull.box(heat, 6, 0.02, 0.02, 0, y + 0.03, -3.88);
      for (let x = -2.9; x < 2.9; x += 0.17 + this.random() * 0.12) {
        const high = 0.2 + this.random() * 0.16,
          look = [gold, orange, blue, dark, lamp, grey][Math.floor(this.random() * 6)];
        hull.add(new THREE.CylinderGeometry(0.035, 0.04, high, 8), look, x, y + high / 2 + 0.02, -3.75);
        hull.add(new THREE.CylinderGeometry(0.013, 0.018, 0.09, 6), look, x, y + high + 0.05, -3.75);
      }
    }
    hull.trace(
      blue,
      [at(-4.9, 3.3, 3.9), at(-4.9, 3.3, -3.9), at(4.9, 3.3, -3.9), at(4.9, 3.3, 3.9)],
      0.05,
      true,
    );
    this.group.add(meshOf(hull));
    const sign = neon('BAR', '#ff5a4a', 0.62);
    sign.position.set(-1.9, 2.92, -3.55);
    this.group.add(sign);
  }

  addTable() {
    const make = (geometry, material, y) => {
      geometry.userData.isOwn = material.userData.isOwn = true;
      const mesh = new THREE.Mesh(geometry.rotateX(-Math.PI / 2), material);
      mesh.position.y = y;
      mesh.castShadow = mesh.receiveShadow = true;
      this.group.add(mesh);
      return mesh;
    };
    const solid = (depth, bevel) => ({
        depth,
        bevelSize: bevel,
        bevelThickness: bevel,
        bevelSegments: 4,
        curveSegments: 40,
      }),
      felt = new THREE.MeshStandardMaterial({ color: '#14603f', roughness: 0.96 }),
      rim = new THREE.MeshStandardMaterial({ color: '#33201a', roughness: 0.42, metalness: 0.1 }),
      line = new THREE.MeshBasicMaterial({ color: new THREE.Color(1.9, 1, 0.42) });
    const rimShape = halfMoon(0.15);
    rimShape.holes.push(halfMoon(0));
    make(new THREE.ShapeGeometry(halfMoon(0.02), 40), felt, FELT).castShadow = false;
    make(new THREE.ExtrudeGeometry(rimShape, solid(0.05, 0.022)), rim, FELT - 0.03);
    const glow = halfMoon(0.1);
    glow.holes.push(halfMoon(0.06));
    make(new THREE.ShapeGeometry(glow, 40), line, FELT - 0.075);
    make(new THREE.ExtrudeGeometry(halfMoon(-0.35), solid(FELT - 0.1, 0.02)), rim, 0);
    this.addShoe();
    this.addMarks();
  }

  /** Where the cards come from. */
  addShoe() {
    const hull = new Hull();
    hull.box(PAINTS.dark, 0.17, 0.12, 0.3, 0, 0.06, 0);
    hull.box(PAINTS.armour, 0.19, 0.03, 0.32, 0, 0.13, 0);
    hull.box(PAINTS.blue, 0.13, 0.012, 0.01, 0, 0.03, 0.155);
    const shoe = meshOf(hull);
    shoe.position.set(SHOE.x + 0.05, FELT, SHOE.z - 0.02);
    shoe.rotation.y = -0.5;
    this.group.add(shoe);
  }

  /** The places for cards, drawn on the felt. */
  addMarks() {
    const ink = new THREE.MeshBasicMaterial({ color: '#c9b27a', transparent: true, opacity: 0.4 });
    ink.userData.isOwn = true;
    const ring = (x, z, radius) => {
      const mark = new THREE.Mesh(new THREE.RingGeometry(radius, radius + 0.006, 48), ink);
      mark.geometry.userData.isOwn = true;
      mark.rotation.x = -Math.PI / 2;
      mark.position.set(x, FELT + 0.001, z);
      this.group.add(mark);
    };
    ring(0, YOURS_Z - 0.2, 0.07);
    for (const { cards } of GUEST_SEATS) ring(cards.x, cards.z - 0.02, 0.1);
  }

  addLights() {
    const lamp = new THREE.SpotLight('#ffdcab', 8.5, 7, 0.72, 0.65, 1.6),
      shade = new THREE.Mesh(
        new THREE.CylinderGeometry(0.1, 0.4, 0.24, 28, 1, true),
        new THREE.MeshStandardMaterial({ color: '#c4532a', roughness: 0.45, side: THREE.DoubleSide }),
      ),
      bulb = new THREE.Mesh(
        new THREE.SphereGeometry(0.075, 14, 10),
        new THREE.MeshBasicMaterial({ color: new THREE.Color(3, 2.3, 1.4) }),
      ),
      front = new THREE.PointLight('#ffd9b0', 3.4, 5, 1.6),
      back = new THREE.PointLight('#ff6a3c', 9, 6, 1.6);
    for (const mesh of [shade, bulb]) mesh.geometry.userData.isOwn = mesh.material.userData.isOwn = true;
    lamp.position.set(0, 2.5, 0.05);
    lamp.target.position.set(0, FELT, 0.06);
    lamp.castShadow = true;
    lamp.shadow.mapSize.set(1024, 1024);
    lamp.shadow.bias = -0.0006;
    shade.position.set(0, 2.55, 0.05);
    bulb.position.set(0, 2.5, 0.05);
    back.position.set(0, 2.2, -3);
    front.position.set(0.3, 2.1, 0.7);
    this.group.add(lamp, lamp.target, shade, bulb, back, front);
  }

  // ------------------------------------------------------------ the people ---
  seat(guests) {
    this.dealer = new ClunkerFigure({ id: 'dealer', job: 4 });
    this.dealer.scale.setScalar(LIFE_SIZE);
    this.dealer.position.set(0, 0, -0.86);
    this.dealer.rotation.y = -Math.PI / 2;
    this.group.add(this.dealer);
    this.guests = guests.map((guest, i) => {
      const seat = GUEST_SEATS[i],
        seed = [...guest.name].reduce((sum, letter) => sum + letter.charCodeAt(0), 0),
        figure = new Townsman(60 + (seed % 40));
      figure.scale.setScalar(LIFE_SIZE);
      figure.position.set(seat.x, 0, seat.z);
      figure.rotation.y = Math.atan2(seat.z - 0.15, -seat.x);
      this.group.add(figure);
      return { figure, seat, name: guest.name };
    });
  }

  // ------------------------------------------------------------ the cards ---
  /** Deals out whatever is new. table: what the rules say lies there. */
  show(table) {
    if (this.round !== table.round) this.sweep();
    this.round = table.round;
    const fresh = [];
    for (const [key, cards, place] of this.placesOf(table)) {
      const pile = this.pileAt(key);
      cards.forEach((card, i) => {
        const to = place(i, cards.length);
        if (!pile[i]) fresh.push({ pile, card, to, turn: this.orderOf(key, i) });
        else {
          pile[i].moveTo(to);
          if (pile[i].card == null && card != null) fresh.push({ turned: pile[i], card, turn: 90 });
        }
      });
      // half of a pair goes to the new hand
      for (const gone of pile.splice(cards.length)) gone.remove();
    }
    fresh.sort((a, b) => a.turn - b.turn);
    fresh.forEach(({ pile, turned, card, to }, i) => {
      if (turned) turned.turnUp(card, i * BETWEEN);
      else pile.push(new Card(this.group, card, { from: SHOE, to, delay: i * BETWEEN }));
    });
    this.stackChips(table);
    this.isBusy = true;
  }

  /** Once round for the first card, once round for the second, then everybody in turn, the dealer last. */
  orderOf(key, i) {
    const seat = key === 'dealer' ? 9 : key.startsWith('you') ? 5 : Number(key.at(-1));
    return i < 2 && this.pileAt(key).length < 2 ? i * 10 + seat : 30 + (key === 'dealer' ? 70 : seat * 6) + i;
  }

  pileAt(key) {
    if (!this.piles.has(key)) this.piles.set(key, []);
    return this.piles.get(key);
  }

  /** [pile, cards, where the nth card of so many lies] */
  placesOf({ hands, dealer, hidden, guests }) {
    const row =
      (x, z, { gap, tilt, size }) =>
      (i, count) => ({
        x: x + (i - (count - 1) / 2) * gap,
        y: FELT + CARD_LIFT * (i + 1) + (Math.sin(tilt) * 0.152 * size) / 2,
        z,
        tilt,
        size,
      });
    const aside = hands.length > 1 ? 0.2 : 0,
      near = { gap: hands.length > 1 ? 0.052 : 0.072, tilt: 0.34, size: 1.15 };
    return [
      ...guests.map(({ hand }, i) => {
        const { cards } = GUEST_SEATS[i];
        return [`guest${i}`, hand.cards, row(cards.x, cards.z, { gap: 0.05, tilt: 0.02, size: 0.86 })];
      }),
      ...hands.map((hand, i) => [`you${i}`, hand.cards, row((i ? 1 : -1) * aside, YOURS_Z, near)]),
      [
        'dealer',
        hidden && dealer.cards.length ? [...dealer.cards, null] : dealer.cards,
        row(0, DEALER_Z, { gap: 0.115, tilt: 0.3, size: 1.05 }),
      ],
    ];
  }

  sweep() {
    for (const pile of this.piles.values()) for (const card of pile) card.remove();
    this.piles.clear();
  }

  /** One chip for the smallest bets, a stack for the others. */
  stackChips({ hands }) {
    for (const chip of this.chips.children) {
      chip.geometry.dispose();
      chip.material.dispose();
    }
    this.chips.clear();
    hands.forEach(({ bet }, i) => {
      let left = bet,
        high = 0;
      for (const worth of [100, 50, 20, 10])
        for (; left >= worth; left -= worth) {
          const chip = new THREE.Mesh(
            new THREE.CylinderGeometry(0.03, 0.03, 0.011, 24),
            new THREE.MeshStandardMaterial({ color: CHIPS[worth], roughness: 0.4 }),
          );
          chip.geometry.userData.isOwn = chip.material.userData.isOwn = true;
          chip.castShadow = true;
          chip.position.set(
            hands.length > 1 ? (i ? 0.2 : -0.2) : 0,
            FELT + 0.007 + high++ * 0.0125,
            YOURS_Z - 0.2,
          );
          this.chips.add(chip);
        }
    });
  }

  // ------------------------------------------------------------ every frame ---
  step(dt) {
    this.time += dt;
    this.poseCamera(dt);
    this.dealing -= dt;
    let isMoving = false;
    for (const pile of this.piles.values())
      for (const card of pile) {
        if (card.step(dt)) this.dealing = 0.45;
        isMoving ||= card.isMoving;
      }
    this.dealer.act(this.dealing > 0 ? 'deal' : 'dealer', dt);
    for (const { figure } of this.guests) {
      figure.act('sit', dt);
      figure.position.y = STOOL + figure.sunk;
    }
    if (this.isBusy && !isMoving) {
      this.isBusy = false;
      this.on.settled();
    }
  }

  tap() {}
}
