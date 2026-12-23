// Motes that wrap round the camera target, so a few hundred of them fill the whole view.
export const DUST_VERTEX = /* glsl */ `
  uniform float t, s;
  uniform vec3 c;
  varying float a;
  void main() {
    vec3 b = vec3(60., 13., 60.);
    vec3 p = mod(position * b + vec3(t * (1.6 + s * 26.) * (.6 + position.y), sin(t * .6 + position.x * 40.) * .6, t * (.5 + s * 5.)) - c, b) - b * vec3(.5, 0., .5) + vec3(c.x, 0., c.z);
    vec4 m = modelViewMatrix * vec4(p, 1.);
    a = (.16 + s * .5) * smoothstep(0., 2., p.y) * fract(position.x * 91.);
    gl_PointSize = (2.4 + s * 16. * fract(position.z * 37.)) * 90. / -m.z;
    gl_Position = projectionMatrix * m;
  }
`;

export const DUST_FRAGMENT = /* glsl */ `
  uniform vec3 col;
  varying float a;
  void main() {
    float d = length(gl_PointCoord - .5) * 2.;
    gl_FragColor = vec4(col, a * smoothstep(1., 0., d));
  }
`;
