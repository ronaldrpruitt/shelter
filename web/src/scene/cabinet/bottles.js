// Anything that holds a drink.
import * as THREE from 'three';
import { VESSELS } from './shapes.js';
import { clay, glass, gold, label, lacquer, liquid, wood } from './materials.js';

const AROUND = 48,
  WALL = 0.035, // of glass
  CORNER = 0.42,
  ROUNDNESS = 9,
  FULL_TO = 0.8, // of the height
  LABEL_SPAN = 2.1; // radians
const WINE_SHAPES = /bordeaux|burgundy|champagne|port/;

const mesh = (geometry, material) => new THREE.Mesh(geometry, material);

/** Rounds the corners of the outline and leaves the straight parts straight. */
function smooth(outline) {
  const at = outline.map(([radius, height]) => new THREE.Vector2(radius, height)),
    line = [at[0]];
  for (let i = 1; i < at.length - 1; i++) {
    const [before, corner, after] = at.slice(i - 1, i + 2),
      into = corner.clone().lerp(before, CORNER),
      out = corner.clone().lerp(after, CORNER);
    line.push(...new THREE.QuadraticBezierCurve(into, corner, out).getPoints(ROUNDNESS));
  }
  // enough points on the way that heights can be looked up
  const fine = [];
  for (let i = 0; i < line.length - 1; i++)
    for (let step = 0; step < 4; step++) fine.push(line[i].clone().lerp(line[i + 1], step / 4));
  return [...fine, line.at(-1), at.at(-1)];
}

function turned(points, sides) {
  const geometry = new THREE.LatheGeometry(points, sides ? sides : AROUND);
  if (sides) geometry.rotateY(Math.PI / sides);
  return sides ? geometry.toNonIndexed() : geometry;
}

const radiusAt = (points, height) => points.find((p) => p.y >= height)?.x ?? points.at(-1).x;

/** The drink: the same outline, a little smaller, up to where it was filled. */
function contents(points, top, sides) {
  const inside = points
    .filter((p) => p.y <= top)
    .map((p) => new THREE.Vector2(Math.max(0, p.x - WALL), p.y + WALL));
  inside.push(new THREE.Vector2(0, inside.at(-1).y));
  return turned(inside, sides);
}

function paper(item, shape, points) {
  const [low, high] = shape.label,
    height = high - low,
    middle = (low + high) / 2;
  if (shape.sides) {
    const width = radiusAt(points, middle) * Math.SQRT2 * 0.82,
      flat = mesh(new THREE.PlaneGeometry(width, height), label(item, width / height));
    flat.position.set(0, middle, radiusAt(points, middle) * Math.SQRT1_2 + 0.006);
    return flat;
  }
  const top = radiusAt(points, high) + 0.006,
    bottom = radiusAt(points, low) + 0.006,
    around = new THREE.CylinderGeometry(top, bottom, height, 32, 1, true, -LABEL_SPAN / 2, LABEL_SPAN),
    sheet = mesh(around, label(item, (LABEL_SPAN * (top + bottom)) / 2 / height));
  sheet.position.y = middle;
  return sheet;
}

/** Foil, wax or a cut glass stopper. */
function closure(item, shape, points) {
  const top = points.at(-1),
    group = new THREE.Group();
  if (shape.stopper) {
    const neck = mesh(new THREE.CylinderGeometry(top.x * 0.8, top.x * 0.62, 0.24, 24), gold()),
      knob = mesh(new THREE.IcosahedronGeometry(0.27, 0), glassKnob());
    neck.position.y = top.y;
    knob.position.y = top.y + 0.34;
    return group.add(neck, knob);
  }
  const from = top.y - shape.foil,
    skin = points.filter((p) => p.y >= from).map((p) => new THREE.Vector2(p.x + 0.012, p.y)),
    rim = new THREE.Vector2(top.x + 0.012, top.y + 0.05);
  skin.push(rim, new THREE.Vector2(0, rim.y));
  const cover =
    item.rarity > 1 || shape === VESSELS.champagne ? gold() : lacquer(shape.isClay ? '#8c1f1a' : '#2b2320');
  return group.add(mesh(new THREE.LatheGeometry(skin, AROUND), cover));
}

function glassKnob() {
  const material = glass();
  material.opacity = 0.6;
  material.flatShading = true;
  return material;
}

/** One bottle or jar, standing on 0. `look` is the shape and the colour of what is in it. */
export function bottle(item, [shapeName, colour]) {
  const shape = VESSELS[shapeName],
    points = smooth(shape.outline),
    group = new THREE.Group(),
    outside = turned(points, shape.sides);
  if (shape.sides) outside.computeVertexNormals();
  if (shape.isClay) group.add(mesh(outside, clay(colour)));
  else {
    const neck = shape.outline.at(-1)[1],
      isWine = WINE_SHAPES.test(shapeName),
      drink = mesh(contents(points, neck * (isWine ? 0.93 : FULL_TO), shape.sides), liquid(colour));
    if (shape.sides) drink.geometry.computeVertexNormals();
    const skin = mesh(outside, glass());
    skin.renderOrder = 1;
    group.add(drink, skin);
  }
  const front = paper(item, shape, points);
  front.renderOrder = 2;
  return group.add(front, closure(item, shape, points));
}

const SLATS = 3;

/** Three of the same in an open crate. Only wine comes like this. */
export function wineCase(item, look) {
  const group = new THREE.Group(),
    apart = 0.98,
    width = apart * 3 + 0.1,
    depth = 1.05,
    pine = wood('#b98a58');
  for (const place of [-1, 0, 1]) {
    const one = bottle(item, look);
    one.position.set(place * apart, 0.06, 0);
    group.add(one);
  }
  const floor = mesh(new THREE.BoxGeometry(width, 0.06, depth), pine);
  floor.position.y = 0.03;
  group.add(floor);
  for (const side of [-1, 1]) {
    const end = mesh(new THREE.BoxGeometry(0.07, 1.25, depth), pine);
    end.position.set((side * width) / 2, 0.62, 0);
    group.add(end);
  }
  for (let i = 0; i < SLATS; i++) {
    const back = mesh(new THREE.BoxGeometry(width, 0.3, 0.05), pine);
    back.position.set(0, 0.2 + i * 0.4, -depth / 2);
    group.add(back);
  }
  const front = mesh(new THREE.BoxGeometry(width, 0.3, 0.05), pine);
  front.position.set(0, 0.17, depth / 2);
  return group.add(front);
}
