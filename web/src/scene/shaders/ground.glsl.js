// What the terrain adds to three.js' standard material: chunk to replace -> what to put there.
import { PAINT } from '../shared.js';
import { SIREN_LIGHT, SIREN_UNIFORM } from './siren.glsl.js';

export const GROUND_VERTEX_PATCHES = {
  '#include <common>': /* glsl */ `#include <common>
varying vec3 vW, vWN;`,
  '#include <begin_vertex>': /* glsl */ `#include <begin_vertex>
vW = position; vWN = normal;`,
};

export const GROUND_FRAGMENT_PATCHES = {
  '#include <common>': /* glsl */ `#include <common>
        varying vec3 vW, vWN; uniform sampler2D uDetail, uPaint, uGravel, uGravelC, uSand, uRock; uniform vec3 uTint; uniform float uGlow, uReach, uFrost; uniform sampler2D uSeen; ${SIREN_UNIFORM}`,
  '#include <color_fragment>': /* glsl */ `
        vec4 ta = texture2D(uDetail, vW.xz * .011), tb = texture2D(uDetail, mat2(.8, .6, -.6, .8) * vW.xz * .05 + .3);
        vec2 pu = vW.xz / ${PAINT.toFixed(1)} + .5; pu.y = 1. - pu.y;
        vec4 paint = any(greaterThan(abs(pu - .5), vec2(.499))) ? vec4(0.) : texture2D(uPaint, pu);
        float far = length(vW - cameraPosition), macro = ta.b * .55 + tb.b * .45;
        // the same ground at two turns, swapped by broad noise so no repeat shows
        mat2 T = mat2(.755, .656, -.656, .755); vec2 u1 = vW.xz * .235, u2 = T * vW.xz * .171 + .37; float sw = smoothstep(.4, .6, tb.a * .5 + ta.a * .5);
        vec3 g1 = texture2D(uGravel, u1).rgb, g2 = texture2D(uGravel, u2).rgb, s1 = texture2D(uSand, vW.xz * .12).rgb;
        vec3 c1 = texture2D(uGravelC, u1).rgb, c2 = texture2D(uGravelC, u2).rgb, big = texture2D(uGravelC, T * vW.xz * .031).rgb;
        g2.xy = (g2.xy - .5) * T + .5;
        vec3 gn = mix(g1, g2, sw), gc = mix(c1, c2, sw);
        float stony = smoothstep(.34, .6, macro + (gn.b - .6) * .25) * (1. - paint.r * .55), cliff = smoothstep(.95, .83, vWN.y + (tb.b - .5) * .1);
        vec3 sand = vec3(.375, .195, .102) * (.62 + .76 * s1.b);
        vec3 col = mix(sand, gc, stony); vec2 slope = mix((s1.xy - .5) * 1.1, (gn.xy - .5) * 1.5, stony);
        col *= mix(1., dot(big, vec3(1.9)), .4) * mix(vec3(.70, .62, .58), vec3(1.16, 1.12, 1.06), smoothstep(.28, .74, macro));
        float bed = texture2D(uDetail, vec2(vW.y * .16 + ta.b * .22, .37)).b * .6 + texture2D(uDetail, vec2(vW.y * .047, .71)).b * .4;
        vec3 an = abs(vWN); vec3 r1 = an.x > an.z ? texture2D(uRock, vW.zy * vec2(.06, .1)).rgb : texture2D(uRock, vW.xy * vec2(.06, .1)).rgb;
        col = mix(col, mix(vec3(.12, .062, .04), vec3(.40, .225, .135), clamp(r1.b * .75 + bed * .5 - .1, 0., 1.)), cliff);
        slope = mix(slope, (r1.xy - .5) * 1.5, cliff);
        float wheel = paint.r * (.75 + .5 * s1.b); col = mix(col, vec3(.15, .078, .046), wheel * .6);
        col *= 1. - paint.b * .66;
        slope *= 1. - smoothstep(60., 190., far) * .6;
        float rime = uFrost * smoothstep(.62 - uFrost * .2, .74, macro * .75 + s1.b * .3) * smoothstep(.8, .96, vWN.y) * (1. - paint.r * .8) * (1. - paint.b * .5);
        col = mix(col, vec3(.62, .60, .62) * (.75 + .4 * s1.b), rime * .8);
        diffuseColor.rgb = col * uTint;
        float edge = 0., seen = 1.;
        if (uReach > 0.) {                                                                  // from the air: outcrops, dust in the hollows, dark sand on the lee side
          vec3 a1 = texture2D(uRock, vW.xz * .021 + ta.a * .15).rgb, a2 = texture2D(uRock, T * vW.xz * .058).rgb, a3 = texture2D(uGravelC, vW.xz * .043).rgb, dn = texture2D(uDetail, vW.xz * .0043 + .2).rgb;
          float up = vWN.y, steep = smoothstep(.985, .86, up + (a2.b - .5) * .05), dark = smoothstep(.46, .62, dn.b * .7 + ta.b * .3), rocky = max(steep, smoothstep(.55, .8, tb.b * .5 + a1.b * .5));
          vec3 dust = mix(vec3(.50, .235, .105), vec3(.62, .36, .19), smoothstep(.35, .7, ta.b)), rock = mix(vec3(.20, .085, .045), vec3(.46, .24, .13), clamp(a1.b * .6 + a2.b * .5, 0., 1.));
          vec3 c = mix(dust * (.72 + .5 * a2.b), rock, rocky); c = mix(c, vec3(.115, .07, .06) * (.7 + .7 * a2.b), dark * .62 * (1. - steep)); c *= mix(.8, 1.2, dot(a3, vec3(1.2)));
          diffuseColor.rgb = c * mix(vec3(1.), uTint, .8); slope = (a1.xy - .5) * 2.2 + (a2.xy - .5) * 1.7;
          float q = length(vW.xz) - uReach, past = smoothstep(-1., 14., q); edge = smoothstep(1., .3, abs(q) / max(1.1, fwidth(q) * 1.6));
          diffuseColor.rgb = mix(diffuseColor.rgb * 1.12, mix(diffuseColor.rgb, vec3(dot(diffuseColor.rgb, vec3(.33))), .2) * vec3(.7, .66, .68), past);
          float lit = smoothstep(.3, .62, texture2D(uSeen, vW.xz / 600. + .5).r + (ta.b - .5) * .3 + (tb.b - .5) * .16);        // nobody has been there: only the shape of the land
          diffuseColor.rgb = mix(vec3(dot(diffuseColor.rgb, vec3(.33))) * vec3(.115, .10, .125), diffuseColor.rgb, lit); seen = mix(.34, 1., lit);
        }`,
  '#include <normal_fragment_maps>': /* glsl */ `normal = normalize(normal + (viewMatrix * vec4(slope.x, 0., slope.y, 0.)).xyz * 1.5);`,
  '#include <dithering_fragment>': /* glsl */ `gl_FragColor.rgb *= seen; gl_FragColor.rgb += vec3(.9, .5, .2) * edge * (1. - seen);
#include <dithering_fragment>`,
  '#include <emissivemap_fragment>': /* glsl */ `totalEmissiveRadiance += diffuseColor.rgb * vec3(1., .62, .32) * paint.g * uGlow * .56 + vec3(1.9, .95, .3) * edge;${SIREN_LIGHT}`,
};
