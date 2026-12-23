import { AIR } from './air.glsl.js';

export const SKY_VERTEX = /* glsl */ `
  varying vec3 vD;
  void main() {
    vD = position;
    vec4 p = projectionMatrix * mat4(mat3(viewMatrix)) * vec4(position, 1.);
    gl_Position = p.xyww;
  }
`;

export const SKY_FRAGMENT = /* glsl */ `${AIR}
      varying vec3 vD; uniform sampler2D uDetail; uniform float uT;
      float h3(vec3 p) { p = fract(p * .3183099 + .1); p *= 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
      void moon(inout vec3 c, vec3 d, vec3 at, float r) {
        vec3 q = d - at; float l = length(q); if (l > r) return;
        vec3 n = normalize(q / r - at * sqrt(max(0., 1. - l * l / (r * r)))); float lit = max(0., dot(n, normalize(uSunDir + vec3(.4, .5, .6))));
        c = mix(c, vec3(.62, .55, .5) * (.12 + lit) * (.7 + .6 * texture2D(uDetail, q.xy / r * .4).b), smoothstep(r, r * .93, l) * (.35 + .65 * uNight));
      }
      void main() {
        vec3 d = normalize(vD), c = skyCol(d);
        float up = smoothstep(.0, .22, d.y);
        // high thin dust streaks catch the light
        vec2 q = d.xz / (d.y + .22); float cl = texture2D(uDetail, q * vec2(.05, .16) + uT * .0006).b * texture2D(uDetail, q * vec2(.021, .07) - uT * .0004).b;
        c += (uHor * .5 + uHalo * .25) * smoothstep(.22, .75, cl) * smoothstep(.02, .2, d.y) * (1. - uNight * .85) * .55;
        if (uNight > .01) {
          vec3 p = d * 210., i = floor(p); float r = h3(i), s = smoothstep(.42, .0, length(fract(p) - .5)) * step(.9955, r);
          vec3 p2 = d * 90., i2 = floor(p2); float r2 = h3(i2 + 7.), s2 = smoothstep(.2, .0, length(fract(p2) - .5)) * step(.9965, r2);
          float band = exp(-pow(dot(d, normalize(vec3(.5, .35, .8))) * 3.6, 2.)), dust = texture2D(uDetail, d.xy * 1.3).b;
          c += (vec3(.85, .9, 1.) * (s * fract(r * 971.) * 1.5 + s2 * 2.6) + vec3(.16, .15, .22) * band * dust * dust * 1.3) * uNight * up;
        }
        moon(c, d, normalize(vec3(-.42, .44, -.8)), .042); moon(c, d, normalize(vec3(.38, .62, -.7)), .016);
        float s = dot(d, uSunDir); c += (uHalo * 2. + 1.) * 9. * smoothstep(.99955, .9998, s) * uDay;
        gl_FragColor = vec4(c, 1.);
      }`;
