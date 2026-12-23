// Soft round sprites. Colours brighter than 1.5 are hot and ignore the daylight.
import { AIR } from './air.glsl.js';

export const PUFFS_VERTEX = /* glsl */ `
  attribute vec4 look;
  attribute float sz;
  varying vec4 vL;
  varying vec3 vW;
  uniform float uH;
  void main() {
    vL = look;
    vW = position;
    vec4 m = viewMatrix * vec4(position, 1.);
    gl_PointSize = min(sz * uH / -m.z, 420.);
    gl_Position = projectionMatrix * m;
  }
`;

export const PUFFS_FRAGMENT = /* glsl */ `${AIR}
  varying vec4 vL;
  varying vec3 vW;
  uniform float uLit;
  void main() {
    vec2 q = gl_PointCoord - .5;
    float d = length(q) * 2., a = smoothstep(1., .1, d) * vL.a;
    if (a < .004) discard;
    float hot = step(1.5, vL.r);
    gl_FragColor = vec4(haze(vL.rgb * mix(uLit * (1.15 - q.y), 1., hot), vW), a);
  }
`;
