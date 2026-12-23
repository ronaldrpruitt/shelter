// Columns of light, so a place can be seen from the far side of a hill.
import * as THREE from 'three';

let foundLight = null;

/** Thin and orange: something has been found here. */
export function foundBeacon(x, y, z) {
  foundLight ??= {
    geometry: new THREE.CylinderGeometry(0.09, 0.09, 60, 6, 1, true).translate(0, 30, 0),
    material: new THREE.MeshBasicMaterial({
      color: new THREE.Color(2.6, 0.8, 0.15),
      transparent: true,
      opacity: 0.28,
      depthWrite: false,
    }),
  };
  const beacon = new THREE.Mesh(foundLight.geometry, foundLight.material);
  beacon.position.set(x, y + 7, z);
  return beacon;
}

/** Wide and blue: this is where the drone was sent. */
export function targetBeacon(x, y, z) {
  const beacon = new THREE.Mesh(
    new THREE.CylinderGeometry(0.7, 0.7, 90, 12, 1, true).translate(0, 45, 0),
    new THREE.MeshBasicMaterial({
      color: new THREE.Color(0.3, 1.5, 2.6),
      transparent: true,
      opacity: 0.3,
      depthWrite: false,
      side: THREE.DoubleSide,
    }),
  );
  beacon.position.set(x, y, z);
  return beacon;
}
