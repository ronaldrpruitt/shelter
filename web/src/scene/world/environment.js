// A hazy Martian sky for metal and glass to reflect.
import * as THREE from 'three';

const OVERHEAD = new THREE.Color('#8d8296'),
  HORIZON = new THREE.Color('#ffd9ae'),
  UNDERFOOT = new THREE.Color('#6b3a24');

function skyBall() {
  const geometry = new THREE.SphereGeometry(10, 32, 16),
    { position } = geometry.attributes,
    direction = new THREE.Vector3(),
    colour = new THREE.Color(),
    colours = [];
  for (let i = 0; i < position.count; i++) {
    const { y } = direction.fromBufferAttribute(position, i).normalize();
    if (y > 0) colour.lerpColors(HORIZON, OVERHEAD, Math.sqrt(y));
    else colour.lerpColors(HORIZON, UNDERFOOT, Math.min(1, -y * 5));
    colours.push(colour.r, colour.g, colour.b);
  }
  geometry.setAttribute('color', new THREE.Float32BufferAttribute(colours, 3));
  return new THREE.Mesh(geometry, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide }));
}

export function makeEnvironment(renderer) {
  const sky = new THREE.Scene(),
    sun = new THREE.Mesh(
      new THREE.SphereGeometry(1.1),
      new THREE.MeshBasicMaterial({ color: new THREE.Color(14, 10, 7) }),
    ),
    generator = new THREE.PMREMGenerator(renderer);
  sun.position.set(-6, 5, 4);
  sky.add(skyBall(), sun);
  const { texture } = generator.fromScene(sky, 0.03);
  generator.dispose();
  return texture;
}
