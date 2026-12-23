// Puts models into the scene, one at a time or by the hundred.
import * as THREE from 'three';
import { mats } from './materials.js';
import { models } from './registry.js';

/** One copy of a model. `solid` on the result is the mesh whose material can be swapped. */
export function spawn(name, material = mats.live) {
  const model = models[name],
    group = new THREE.Group(),
    inner = new THREE.Group();
  inner.scale.setScalar(model.scale);
  group.add(inner);
  const solid = new THREE.Mesh(model.solid, material);
  solid.castShadow = solid.receiveShadow = true;
  inner.add(solid);
  group.solid = solid;
  if (model.glass) {
    const glass = new THREE.Mesh(model.glass, mats.glass);
    glass.renderOrder = 2;
    inner.add(glass);
  }
  return group;
}

/** Many copies of a model in one draw call. */
export function instanced(name, matrices, material = mats.live) {
  const model = models[name],
    mesh = new THREE.InstancedMesh(model.solid, material, matrices.length),
    scale = new THREE.Matrix4().makeScale(model.scale, model.scale, model.scale),
    scaled = new THREE.Matrix4();
  matrices.forEach((matrix, i) => mesh.setMatrixAt(i, scaled.multiplyMatrices(matrix, scale)));
  mesh.castShadow = mesh.receiveShadow = true;
  mesh.frustumCulled = false;
  return mesh;
}

/** Instanced meshes own a buffer on the graphics card that has to be given back. */
export const disposeInstances = (root) => root.traverse((o) => o.isInstancedMesh && o.dispose());

/** Where a thing stands upright, turned about its own axis. For `instanced`. */
export function standing(x, y, z, turn, size) {
  return new THREE.Matrix4().compose(
    new THREE.Vector3(x, y, z),
    new THREE.Quaternion().setFromEuler(new THREE.Euler(0, turn, 0)),
    new THREE.Vector3(size, size, size),
  );
}
