// Mars itself: terrain, scattered rock, and a painted layer for tracks and pools of light.
import * as THREE from 'three';
import { GroundPainter } from './ground/painter.js';
import { Relief } from './ground/relief.js';
import { obstacles, placeCrags, scatterRocks } from './ground/rocks.js';
import { LOOKS } from './ground/sites.js';
import { terrainGeometry, terrainMaterial } from './ground/terrain.js';
import { instanced } from './models.js';
import { rng } from './noise.js';
import { shared } from './shared.js';

export { PAINT } from './shared.js';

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
    this.height = (x, z) => relief.height(x, z);
    this.uTint.value.set(...look.tint);
    this.addTerrain();
    this.addRocks(relief, look.rocks, random);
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
