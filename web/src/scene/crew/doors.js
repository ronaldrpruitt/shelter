// The doors of the buildings: lit from inside, and open only while somebody is going through.
import * as THREE from 'three';
import { DOORWAYS } from './doorways.js';

const SHUT = 0.001; // a scale of exactly 0 cannot be drawn
let leafGeometry = null,
  leafMaterial = null;

function makeLeaf(x, z, facing, { width, step }) {
  leafGeometry ??= new THREE.PlaneGeometry(1, 1).translate(0, 0.5, 0);
  leafMaterial ??= new THREE.MeshBasicMaterial({
    color: new THREE.Color(1.15, 0.72, 0.36),
    side: THREE.DoubleSide,
    fog: false,
  });
  const leaf = new THREE.Mesh(leafGeometry, leafMaterial);
  leaf.position.set(x, step, z);
  leaf.rotation.y = facing;
  leaf.scale.set(width, SHUT, 1);
  leaf.visible = false;
  return leaf;
}

/**
 * The door of a building, or null when it has none or nobody could get to it.
 * at: its middle. dir: the way out. out: where somebody stands who has just come out.
 */
export function makeDoor(item, nav) {
  const doorway = DOORWAYS[item.model];
  if (!doorway || item.build) return null;
  const place = item.group.matrixWorld,
    at = new THREE.Vector3(doorway.x, 0, doorway.z).applyMatrix4(place),
    dir = new THREE.Vector3(doorway.outX, 0, doorway.outZ).transformDirection(place),
    out = nav.open(at.x + dir.x * 1.35, at.z + dir.z * 1.35, 1.2);
  if (!out) return null;
  return {
    at: [at.x, at.z],
    dir: [dir.x, dir.z],
    out,
    leaf: makeLeaf(at.x, at.z, Math.atan2(dir.x, dir.z), doorway),
    height: doorway.height,
    step: doorway.step,
    open: 0,
    want: 0, // set to 1 every frame by whoever needs it open
  };
}

export function swingDoors(doors, dt) {
  for (const door of doors.values()) {
    door.open += (door.want - door.open) * Math.min(1, dt * 5);
    door.leaf.visible = door.open > 0.02;
    door.leaf.scale.y = Math.max(SHUT, door.open * door.height);
  }
}
