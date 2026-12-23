// Rings under whoever is taking orders.
import * as THREE from 'three';

export class Marks {
  constructor(group) {
    this.group = group;
    this.rings = [];
  }

  /** Draws one under each of these people. */
  show(ids, people) {
    let used = 0;
    for (const id of ids) {
      const person = people.get(id);
      if (!person?.out) continue;
      const ring = (this.rings[used++] ??= this.makeRing());
      ring.visible = true;
      ring.position.set(person.x, person.y + 0.07, person.z);
    }
    for (; used < this.rings.length; used++) this.rings[used].visible = false;
  }

  makeRing() {
    const ring = new THREE.Mesh(
      new THREE.RingGeometry(0.36, 0.47, 28).rotateX(-Math.PI / 2),
      new THREE.MeshBasicMaterial({
        color: new THREE.Color(0.5, 3, 0.7),
        transparent: true,
        depthWrite: false,
      }),
    );
    this.group.add(ring);
    return ring;
  }
}
