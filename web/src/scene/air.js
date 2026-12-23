// The state of the air, read by every shader that draws haze. Daylight sets it once a frame.
import * as THREE from 'three';

export const air = {
  uSunDir: { value: new THREE.Vector3(0, 1, 0) },
  uZen: { value: new THREE.Color() },
  uHor: { value: new THREE.Color() },
  uHalo: { value: new THREE.Color() },
  uFog: { value: 0.0024 },
  uNight: { value: 0 },
  uDay: { value: 1 },
};
