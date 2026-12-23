// The line the wall is built along. It moves out with the colony, so nobody has to pull it down for more room.
import { clamp, lerp } from '../maths.js';

const NORTH = -43.4,
  SOUTH = 35,
  CORNER = 13, // radius of the rounded corners
  GATE = [-21.9, 33.7],
  HALF_WIDTHS = [29.2, 36, 43]; // how far out the sides stand at each stage
/** Length of one section as modelled, in metres. */
export const SECTION = 5.2;
export const STAGES = HALF_WIDTHS.length;

/** Metres from the middle to the wall on either side, at the present stage. */
export let halfWidth = HALF_WIDTHS[0];
/** Where every section stands: centre, which way is out, and its two ends. The gate is number 0. */
export let RING;

/** Points all the way round the wall, corners included. The first is repeated at the end. */
function outline() {
  const points = [],
    corner = (centreX, centreZ, start) => {
      for (let i = 0; i <= 60; i++) {
        const angle = start + ((i / 60) * Math.PI) / 2;
        points.push([centreX + Math.cos(angle) * CORNER, centreZ + Math.sin(angle) * CORNER]);
      }
    };
  corner(halfWidth - CORNER, SOUTH - CORNER, 0);
  corner(CORNER - halfWidth, SOUTH - CORNER, Math.PI / 2);
  corner(CORNER - halfWidth, NORTH + CORNER, Math.PI);
  corner(halfWidth - CORNER, NORTH + CORNER, -Math.PI / 2);
  points.push(points[0]);
  return points;
}

/** Turns a closed line into { length, at(metres along it) }. */
function measure(points) {
  const along = [0];
  for (let i = 1; i < points.length; i++)
    along.push(along[i - 1] + Math.hypot(points[i][0] - points[i - 1][0], points[i][1] - points[i - 1][1]));
  const length = along.at(-1);
  const at = (distance) => {
    distance = ((distance % length) + length) % length;
    let i = 1;
    while (along[i] < distance) i++;
    const part = (distance - along[i - 1]) / (along[i] - along[i - 1] || 1);
    return [lerp(points[i - 1][0], points[i][0], part), lerp(points[i - 1][1], points[i][1], part)];
  };
  return { length, at };
}

/** How far along the line comes closest to a point. */
function nearestAlong(line, [x, z]) {
  let nearest = 0,
    least = 1e9;
  for (let distance = 0; distance < line.length; distance += 0.1) {
    const point = line.at(distance),
      away = Math.hypot(point[0] - x, point[1] - z);
    if (away < least) {
      least = away;
      nearest = distance;
    }
  }
  return nearest;
}

function layRing() {
  const line = measure(outline()),
    gateAt = nearestAlong(line, GATE),
    count = Math.round(line.length / SECTION),
    step = line.length / count;
  return Array.from({ length: count }, (_, k) => {
    const start = gateAt + (k - 0.5) * step,
      a = line.at(start + step),
      b = line.at(start),
      centre = line.at(start + step / 2),
      length = Math.hypot(b[0] - a[0], b[1] - a[1]);
    return {
      k,
      x: centre[0],
      z: centre[1],
      a,
      b,
      out: [-(b[1] - a[1]) / length, (b[0] - a[0]) / length],
      size: 2.6,
    };
  });
}

/** Moves the line to one of its stages. True when it moved. */
export function widen(stage) {
  if (halfWidth === HALF_WIDTHS[stage] && RING) return false;
  halfWidth = HALF_WIDTHS[stage];
  RING = layRing();
  return true;
}
widen(0);

/** How far north or south of the straight part of the sides. */
function pastStraight(z) {
  if (z > SOUTH - CORNER) return z - (SOUTH - CORNER);
  return z < NORTH + CORNER ? NORTH + CORNER - z : 0;
}

/** Inside the line of the wall, with room to spare. Without a stage, the line as it is now. */
export function within(x, z, room = 0, stage = -1) {
  const side = stage < 0 ? halfWidth : HALF_WIDTHS[stage];
  if (Math.abs(x) > side - room || z < NORTH + room || z > SOUTH - room) return false;
  const pastX = Math.abs(x) - (side - CORNER),
    pastZ = pastStraight(z);
  return pastX <= 0 || pastZ <= 0 || Math.hypot(pastX, pastZ) < CORNER - room;
}

const MARGIN = { side: 31.6, north: -45.2, south: 37.8 };
/** The nearest point just outside the wall as first built, where raiders come and go. */
export const atTheEdge = (x, z) => [
  clamp(x, -MARGIN.side, MARGIN.side),
  clamp(z, MARGIN.north, MARGIN.south),
];
