// The last pass over the picture: contrast, tint, vignette and a little grain.
export const GRADE_VERTEX = /* glsl */ `
  varying vec2 u;
  void main() {
    u = uv;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.);
  }
`;

export const GRADE_FRAGMENT = /* glsl */ `varying vec2 u; uniform sampler2D tDiffuse; uniform float t; void main() {
        vec3 c = texture2D(tDiffuse, u).rgb; float l = dot(c, vec3(.3, .59, .11));
        c = mix(c, c * c * (3. - 2. * c), .62);                                              // contrast
        c += vec3(-.012, .004, .03) * (1. - smoothstep(0., .45, l)) + vec3(.03, .008, -.022) * smoothstep(.45, 1., l);   // cool shadows, warm light
        c = mix(vec3(l), c, 1.14); vec2 q = u - .5; c *= 1. - dot(q, q) * .62;
        c += (fract(sin(dot(gl_FragCoord.xy + t * 61., vec2(12.9898, 78.233))) * 43758.5453) - .5) * .022;
        gl_FragColor = vec4(c, 1.); }`;
