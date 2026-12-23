// The ground a gun covers. `at` is (fraction of the range, 1 where the view is blocked).
export const COVER_VERTEX = /* glsl */ `
  attribute vec2 at;
  varying vec2 v;
  void main() {
    v = at;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.);
  }
`;

export const COVER_FRAGMENT = /* glsl */ `
  uniform vec3 c;
  varying vec2 v;
  void main() {
    float e = smoothstep(.972, .985, v.x);
    gl_FragColor = vec4(c, mix(.3, .2, smoothstep(.2, .8, v.y)) + e * .5);
  }
`;
