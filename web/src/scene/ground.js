// Mars itself: terrain, scattered rock, and a painted layer for tracks and pools of light.
import * as THREE from 'three';
import { GroundPainter } from './ground/painter.js';
import { clearRocks, isOnSite, LevelledSites, reshape } from './ground/levelled.js';
import { Relief, wildness } from './ground/relief.js';
import { obstacles, placeCrags, scatterRocks } from './ground/rocks.js';
import { LOOKS } from './ground/sites.js';
import { terrainGeometry, terrainMaterial } from './ground/terrain.js';
import { instanced, models } from './models.js';
import { rng } from './noise.js';
import { shared } from './shared.js';

export { PAINT } from './shared.js';

/** Where a rock from `obstacles` lies and how big it is, as [x, z, size]. */
function placeOf({ x, z, r, model, matrix }) {
  if (!model) return [x, z, r];
  const { elements } = matrix;
  return [elements[12], elements[14], models[model].scale * Math.hypot(elements[0], elements[2])];
}

export class Ground {
  constructor(scene) {
    this.group = new THREE.Group();
    scene.add(this.group);
    this.painter = new GroundPainter();
    /** Metres to the edge of the charted ground while the map is open, otherwise 0. */
    this.uReach = { value: 0 };
    /** Texture of the ground somebody has seen. */
    this.uSeen = { value: null };
    this.uTint = { value: new THREE.Vector3() };
  }

  build(siteId, seed) {
    this.clear();
    const look = LOOKS[siteId] || LOOKS.utopia,
      random = rng(seed),
      relief = new Relief(siteId, look, random);
    this.levelled = new LevelledSites((x, z) => relief.height(x, z), wildness);
    this.height = (x, z) => this.levelled.height(x, z);
    this.uTint.value.set(...look.tint);
    this.addTerrain();
    this.addRocks(relief, look.rocks, random);
  }

  /**
   * Makes the ground level for building on: [{ x, z, radius, h, isAtHome }] in metres. What is level already
   * costs nothing. Without `h` it is the average of what is there; `isAtHome` is for plots at the main base.
   */
  level(sites) {
    const { levelled } = this,
      old = new LevelledSites(levelled.natural, levelled.wildness);
    old.sites = [...levelled.sites];
    const added = levelled.add(sites);
    if (!added.length) return;
    reshape(this.mesh.geometry, this.height, added);
    this.blocks = this.blocks.filter((block) => !isOnSite(added, ...placeOf(block)));
    const before = (x, z) => old.height(x, z);
    for (const child of this.group.children)
      if (child.isInstancedMesh) clearRocks(child, before, this.height, added);
  }

  clear() {
    for (const child of this.group.children) {
      if (child.isInstancedMesh) child.dispose();
      else child.geometry.dispose();
    }
    this.group.clear();
  }

  addTerrain() {
    shared.uPaint.value = this.painter.texture;
    this.material ??= terrainMaterial({ uTint: this.uTint, uReach: this.uReach, uSeen: this.uSeen });
    this.mesh = new THREE.Mesh(terrainGeometry(this.height), this.material);
    this.mesh.receiveShadow = true;
    this.group.add(this.mesh);
  }

  addRocks(relief, density, random) {
    const { rocks, pebbles } = scatterRocks(relief, density, random),
      crags = placeCrags(relief, random);
    this.blocks = obstacles(rocks, crags);
    crags.forEach((matrices, i) => this.addInstances('Crag' + i, matrices));
    this.addInstances('Pebble', pebbles);
    rocks.forEach((matrices, i) => this.addInstances('Rock' + i, matrices));
  }

  addInstances(name, matrices) {
    if (matrices.length) this.group.add(instanced(name, matrices));
  }

  /** See GroundPainter.paint. */
  paint(plan) {
    this.painter.paint(plan);
  }
}
