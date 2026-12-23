// The dashed line to a chosen place. `at` is (metres along, side of the line).
export const ROUTE_VERTEX = /* glsl */ `
  attribute vec2 at;
  varying vec2 v;
  void main() {
    v = at;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.);
  }
`;

export const ROUTE_FRAGMENT = /* glsl */ `
  uniform float t, k;
  varying vec2 v;
  void main() {
    if (v.x > k) discard;
    float d = smoothstep(.1, .0, abs(fract(v.x / 7. - t * .8) - .5) - .28), e = smoothstep(1., .6, abs(v.y));
    gl_FragColor = vec4(vec3(2.6, .62, .06), d * e);
  }
`;
