// A cone of dusty light under a lamp.
export const BEAM_VERTEX = /* glsl */ `varying float vY; varying vec3 vN, vV; void main() { vY = -position.y; mat4 m = modelViewMatrix;
      #ifdef USE_INSTANCING
        m = m * instanceMatrix;
      #endif
      vec4 p = m * vec4(position, 1.); vN = normalize(mat3(m) * normal); vV = normalize(-p.xyz); gl_Position = projectionMatrix * p; }`;

export const BEAM_FRAGMENT = /* glsl */ `
  varying float vY;
  varying vec3 vN, vV;
  uniform float uNight, uFog, uGlow;
  void main() {
    float e = pow(abs(dot(normalize(vN), normalize(vV))), 2.2), f = pow(max(0., 1. - vY), 1.6) + .06;
    gl_FragColor = vec4(vec3(1., .72, .42) * e * f * (.05 + uNight * .3 + uFog * 14.) * smoothstep(1., .85, vY), 1.);
  }
`;
