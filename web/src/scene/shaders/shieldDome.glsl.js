// The shield over the base: hard to see straight through, bright at the edge.
export const SHIELD_DOME_VERTEX = /* glsl */ `
  varying vec3 vP, vN, vV;
  void main() {
    vP = position;
    vec4 w = modelMatrix * vec4(position, 1.);
    vN = normalize(mat3(modelMatrix) * (normal / vec3(1., .34, 1.)));
    vV = normalize(cameraPosition - w.xyz);
    gl_Position = projectionMatrix * viewMatrix * w;
  }
`;

export const SHIELD_DOME_FRAGMENT = /* glsl */ `
  uniform float uClock;
  varying vec3 vP, vN, vV;
  void main() {
    float rim = pow(1. - abs(dot(normalize(vN), normalize(vV))), 4.), a = atan(vP.z, vP.x);
    float wave = pow(.5 + .5 * sin(vP.y * 26. - uClock * .9 + sin(a * 6. + uClock * .3) * 1.4), 10.);
    float foot = smoothstep(.16, 0., vP.y);
    gl_FragColor = vec4(vec3(.32, .78, 1.) * (rim * .3 + wave * .035 + foot * .16), 1.);
  }
`;
