// The wall round a colony and its gate: printed Mars rock under a cream armour band, a dark recess with a light
// line, and an angular gate whose two doors sink into the ground. Every section is SECTION long, outside at +z.
import * as THREE from 'three';
import { SECTION } from '../defence/wall.js';
import { cutOut, drawnOut, Kit, paint } from './kit.js';
import { models } from './registry.js';

const armour = paint('#d9d5cb', { metal: 0.15, rough: 0.5 }),
  printed = paint('#9a6a50', { rough: 0.85 }),
  dark = paint('#454a50', { metal: 0.45, rough: 0.5 }),
  orange = paint('#c4532a', { metal: 0.1, rough: 0.55 }),
  glow = paint('#4fc8ff', { glow: 1 }),
  lamp = paint('#ffd9a0', { glow: 0.95 });

const OVERLAP = 0.12, // so the corners show no gap
  LENGTH = SECTION + OVERLAP,
  BURIED = -1.5, // deep enough for a slope
  RIB = 0.42,
  VENTS = [-1.5, -1.24, -0.98];

const box = (x, y, z) => new THREE.BoxGeometry(x, y, z);

/** `top` is how high it stands, `half` half its thickness at the band. */
function wallSection({ top, half, foot, isArmoured }) {
  const kit = new Kit(),
    band = top * 0.6, // where the armour band starts
    waist = half - 0.16,
    base = isArmoured ? armour : printed;
  const footLine = [
    [-half - 0.02, BURIED],
    [half + 0.22, BURIED],
    [half + 0.22, foot * 0.35],
    [waist, foot],
    [-waist, foot],
    [-half - 0.02, foot * 0.6],
  ];
  const bandLine = [
    [-half, band],
    [half, band],
    [half + 0.04, top - 0.24],
    [half - 0.18, top],
    [-half + 0.12, top],
    [-half, top - 0.14],
  ];
  kit.add(drawnOut(footLine, LENGTH), base);
  kit.add(box(LENGTH, band - foot + 0.1, waist * 2), dark, 0, (band + foot) / 2);
  kit.add(drawnOut(bandLine, LENGTH), armour);
  for (const side of [-1, 1]) kit.add(box(LENGTH, 0.05, 0.05), glow, 0, band - 0.05, side * (waist + 0.02));

  // a rib over every joint
  const rib = [
    [-half - 0.08, BURIED],
    [half + 0.3, BURIED],
    [half + 0.3, foot * 0.4],
    [half + 0.1, foot + 0.12],
    [half + 0.12, top - 0.2],
    [half - 0.14, top + 0.08],
    [-half + 0.08, top + 0.08],
    [-half - 0.08, top - 0.12],
  ];
  kit.add(drawnOut(rib, RIB).translate(-SECTION / 2, 0, 0), isArmoured ? dark : armour);
  kit.add(box(RIB * 0.5, 0.05, 0.06), lamp, -SECTION / 2, band + 0.12, half + 0.13);

  for (const x of VENTS)
    kit.add(box(0.1, (top - band) * 0.4, 0.04), dark, x, band + (top - band) * 0.4, half + 0.02);
  kit.add(box(0.7, 0.07, 0.04), orange, 1.6, band + (top - band) * 0.4, half + 0.02);
  if (isArmoured) addBraces(kit, foot, band, waist);
  return kit.finish();
}

/** Slanting braces across the recess, both sides. */
function addBraces(kit, foot, band, waist) {
  const rise = band - foot - 0.12;
  for (const side of [-1, 1])
    for (const x of [-1.3, 0.1, 1.5]) {
      const lean = [
        [x - 0.55, foot],
        [x - 0.3, foot],
        [x + 0.55, foot + rise],
        [x + 0.3, foot + rise],
      ];
      kit.add(cutOut(lean, 0.1), armour, 0, 0, side * (waist + 0.03));
    }
}

const GATE = { open: 1.8, high: 3.05, top: 3.75, deep: 1.1, out: SECTION / 2 + 0.3 };
const mirrored = (outline, side) => (side > 0 ? outline : outline.map(([x, y]) => [-x, y]).reverse());

function gateFrame() {
  const kit = new Kit(),
    { open, high, top, deep, out } = GATE;
  const leg = [
    [open, BURIED],
    [out, BURIED],
    [out, 1.5],
    [out - 0.25, 2.1],
    [out - 0.25, 3.1],
    [out - 0.8, top],
    [open - 0.5, top],
    [open - 0.5, high + 0.32],
    [open, high - 0.25],
  ];
  const inlay = [
    [open + 0.28, 0.35],
    [out - 0.28, 0.35],
    [out - 0.28, 1.35],
    [out - 0.52, 2.05],
    [out - 0.52, 2.75],
    [open + 0.28, 2.95],
  ];
  for (const side of [-1, 1]) {
    kit.add(cutOut(mirrored(leg, side), deep), armour);
    kit.add(cutOut(mirrored(inlay, side), deep + 0.08), dark);
    kit.add(box(0.06, high - 0.4, 0.06), glow, side * (open + 0.12), high / 2, deep / 2 + 0.02);
    kit.add(box(0.06, high - 0.4, 0.06), glow, side * (open + 0.12), high / 2, -deep / 2 - 0.02);
    kit.add(box(0.36, 0.1, deep + 0.14), orange, side * (open + 0.52), 1.3);
    kit.add(box(0.36, 0.1, deep + 0.14), orange, side * (open + 0.52), 1.1);
  }
  kit.add(box(2.7, top - high - 0.34, deep * 0.8), dark, 0, (top + high + 0.3) / 2 - 0.04);
  kit.add(box(1.7, 0.08, deep * 0.8 + 0.08), lamp, 0, high + 0.46);
  // the slot the doors come up from
  kit.add(box(open * 2, 0.08, 0.5), dark, 0, 0);
  return kit.finish();
}

/** One door: it meets the other along a slanting edge. */
function gateLeaf(side) {
  const kit = new Kit(),
    { open, high } = GATE;
  const meet = (y) => -side * 0.25 + (side * 0.5 * y) / high; // the right door leans over the left one
  const door = [
    [meet(0), 0],
    [open, 0],
    [open, high - 0.25],
    [open - 0.5, high + 0.3],
    [meet(high + 0.3), high + 0.3],
  ];
  const panel = [
    [0.62, 0.4],
    [open - 0.25, 0.4],
    [open - 0.25, 2.2],
    [0.85, 2.7],
  ];
  kit.add(cutOut(mirrored(door, side), 0.24), dark);
  kit.add(cutOut(mirrored(panel, side), 0.34), armour);
  kit.add(box(0.5, 0.09, 0.38), orange, side * 1.15, 1.1);
  return kit.finish();
}

/** Takes the place of the stone wall and the gate that came with it. */
export function addRamparts() {
  models.Wall1 = wallSection({ top: 1.72, half: 0.4, foot: 0.7, isArmoured: false });
  models.Wall2 = wallSection({ top: 3, half: 0.62, foot: 0.8, isArmoured: true });
  models.GateFrame = gateFrame();
  models.GateLeft = gateLeaf(-1);
  models.GateRight = gateLeaf(1);
}

/** How far down a door goes to be out of the way. */
export const DOOR_DROP = GATE.high + 0.4;
