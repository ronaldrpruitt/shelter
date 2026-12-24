// Ground made level for building on. Out in the hills a colony would otherwise stand half inside a slope.
import * as THREE from 'three';
import { smoothstep } from '../maths.js';

const LEFT_ROUGH = 0.05, // share of the hills that stays, so it does not look like a car park
  SOFT_EDGE = 0.6, // of the radius: how far out it runs into the hills again
  SAMPLES = 16,
  REACHES = 0.7; // rocks are not round

/** How level this point is made, 0 to 1. */
const shareAt = (site, x, z) =>
  1 - smoothstep(site.radius, site.radius * (1 + SOFT_EDGE), Math.hypot(x - site.x, z - site.z));

/** The height it is made level at: the average of what is there. */
function meanHeight(height, { x, z, radius }) {
  let sum = height(x, z);
  for (let i = 0; i < SAMPLES; i++) {
    const angle = (i / SAMPLES) * Math.PI * 2,
      distance = radius * (i % 2 ? 0.9 : 0.45);
    sum += height(x + Math.cos(angle) * distance, z + Math.sin(angle) * distance);
  }
  return sum / (SAMPLES + 1);
}

export class LevelledSites {
  /** natural(x, z): the ground nobody has touched. wildness(x, z): 0 at the main base, which is level already. */
  constructor(natural, wildness) {
    this.natural = natural;
    this.wildness = wildness;
    this.sites = [];
  }

  height(x, z) {
    const natural = this.natural(x, z);
    let most = 0,
      sum = 0,
      weights = 0;
    for (const site of this.sites) {
      let share = shareAt(site, x, z);
      if (!share) continue;
      if (!site.isAtHome) share *= this.wildness(x, z);
      // where two run into each other, whichever the point is well inside of decides
      const weight = share ** 4;
      most = Math.max(most, share);
      sum += site.h * weight;
      weights += weight;
    }
    return weights ? natural + (sum / weights - natural) * (1 - LEFT_ROUGH) * most : natural;
  }

  /** Adds the ones that are new, or bigger than before. Answers those. */
  add(wanted) {
    const isKnown = ({ x, z, radius }) =>
      this.sites.some((site) => site.x === x && site.z === z && site.radius >= radius);
    const added = wanted.filter((site) => !isKnown(site));
    for (const site of added) {
      const smaller = this.sites.findIndex(({ x, z }) => x === site.x && z === site.z);
      if (smaller >= 0) this.sites.splice(smaller, 1);
      const h = site.h ?? meanHeight((x, z) => this.height(x, z), site);
      this.sites.push({ ...site, h });
    }
    return added;
  }
}

/** Whether something `size` metres to its edge reaches onto one of the sites. */
export const isOnSite = (sites, x, z, size = 0) =>
  sites.some((site) => Math.hypot(x - site.x, z - site.z) <= site.radius + size * REACHES);

const isNear = (sites, x, z) => sites.some((site) => shareAt(site, x, z) > 0);

/** Moves the corners of the land that lie on those sites. */
export function reshape(geometry, height, sites) {
  const { position } = geometry.attributes;
  for (let i = 0; i < position.count; i++) {
    const x = position.getX(i),
      z = position.getZ(i);
    if (isNear(sites, x, z)) position.setY(i, height(x, z));
  }
  position.needsUpdate = true;
  geometry.computeVertexNormals();
}

/** Loose rock is cleared off the sites, and sits on the new ground round them. */
export function clearRocks(rocks, before, height, sites) {
  const matrix = new THREE.Matrix4();
  for (let i = 0; i < rocks.count; i++) {
    rocks.getMatrixAt(i, matrix);
    const x = matrix.elements[12],
      z = matrix.elements[14];
    const size = Math.hypot(matrix.elements[0], matrix.elements[2]),
      isInTheWay = isOnSite(sites, x, z, size);
    if (!isInTheWay && !isNear(sites, x, z)) continue;
    if (isInTheWay) matrix.makeScale(0, 0, 0);
    else matrix.elements[13] += height(x, z) - before(x, z);
    rocks.setMatrixAt(i, matrix);
  }
  rocks.instanceMatrix.needsUpdate = true;
}
