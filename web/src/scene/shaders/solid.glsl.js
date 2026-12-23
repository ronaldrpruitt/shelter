// Painted metal, foil, stone, soil, leaves and lamps, chosen per vertex by the `look` attribute.
// Patches for three.js' standard material: chunk to replace -> what to put there.
import { PAINT } from '../shared.js';
import { SIREN_LIGHT, SIREN_UNIFORM } from './siren.glsl.js';

export const SOLID_VERTEX_PATCHES = {
  '#include <common>': /* glsl */ `#include <common>
      attribute vec4 tint; attribute vec4 look; attribute vec4 cell;
      varying vec4 vTint; varying vec4 vLook; varying vec2 vCell; varying vec3 vW; varying vec3 vWN; varying vec3 vP, vPN, vAX, vAY, vAZ;`,
  '#include <begin_vertex>': /* glsl */ `#include <begin_vertex>
      vTint = tint; vLook = vec4(look.xyz / 255., look.w); vCell = cell.xy;
      vec4 wp = vec4(transformed, 1.);
      #ifdef USE_SKINNING
        wp = bindMatrixInverse * (boneMatX * skinWeight.x + boneMatY * skinWeight.y + boneMatZ * skinWeight.z + boneMatW * skinWeight.w) * bindMatrix * wp;
      #endif
      vec3 wn = objectNormal; mat3 ax = mat3(modelMatrix);
      #ifdef USE_INSTANCING
        wp = instanceMatrix * wp; wn = mat3(instanceMatrix) * wn; ax = ax * mat3(instanceMatrix);
      #endif
      vW = (modelMatrix * wp).xyz; vWN = normalize(mat3(modelMatrix) * wn);
      vP = position * vec3(length(ax[0]), length(ax[1]), length(ax[2])); vPN = objectNormal;      // texture rides on the object, at true scale
      vAX = mat3(viewMatrix) * normalize(ax[0]); vAY = mat3(viewMatrix) * normalize(ax[1]); vAZ = mat3(viewMatrix) * normalize(ax[2]);`,
};

export const SOLID_FRAGMENT_PATCHES = {
  '#include <common>': /* glsl */ `#include <common>
      varying vec4 vTint; varying vec4 vLook; varying vec2 vCell; varying vec3 vW; varying vec3 vWN; varying vec3 vP, vPN, vAX, vAY, vAZ;
      uniform sampler2D uDetail, uPaint, uRock, uHull, uGravelC; uniform float uNightLamps, uGlow, uOn, uBuild, uDust, uClock; ${SIREN_UNIFORM}`,
  '#include <color_fragment>': /* glsl */ `
      if (uBuild >= 0. && vW.y > uBuild) discard;
      vec3 an = abs(vPN), bw = pow(an, vec3(6.)); bw /= bw.x + bw.y + bw.z;
      float stone = step(.93, vLook.y) * step(vLook.w, .5) * step(vLook.z, .01), lamp = step(.01, vLook.z), leaf = step(1.5, vLook.w) * step(vLook.w, 2.5), cells = step(.5, vLook.w) * step(vLook.w, 1.5), mineral = step(2.5, vLook.w) * step(vLook.w, 3.5), smoothed = step(3.5, vLook.w) * step(vLook.w, 4.5), fabric = step(4.5, vLook.w);
      vec3 tx, ty, tz, tex; float k = stone > .5 ? .34 : .29; bool natural = stone > .5 || mineral > .5;
      if (natural) { tx = texture2D(uRock, vP.zy * k).rgb; ty = texture2D(uRock, vP.xz * k + .4).rgb; tz = texture2D(uRock, vP.xy * k + .7).rgb; }
      else { tx = texture2D(uHull, vP.zy * k).rgb; ty = texture2D(uHull, vP.xz * k).rgb; tz = texture2D(uHull, vP.xy * k).rgb; }
      tex = tx * bw.x + ty * bw.y + tz * bw.z;
      vec2 bx = tx.xy - .5, by = ty.xy - .5, bz = tz.xy - .5;
      vec3 bump = (vAZ * bx.x + vAY * bx.y) * bw.x + (vAX * by.x + vAZ * by.y) * bw.y + (vAX * bz.x + vAY * bz.y) * bw.z;
      vec4 det = texture2D(uDetail, vW.xz * .23 + vW.y * .11);
      vec3 base = pow(vTint.rgb, vec3(2.2)), dirt = vec3(.40, .215, .115);
      float grime = 0., rough = vLook.y;
      if (stone > .5) {
        base = mix(vec3(.105, .062, .042), vec3(.36, .2, .125), tex.b) * (.75 + .5 * det.b);
        grime = smoothstep(.35, .85, vWN.y + (det.a - .5) * .5) * .8;                      // dust settles on ledges
        rough = .97; bump *= 1.5;
      } else if (cells > .5) {
        vec2 q = vCell * vec2(12., 7.), g = abs(fract(q) - .5); float line = smoothstep(.45, .485, max(g.x, g.y)), id = fract(sin(dot(floor(q), vec2(12.9, 78.2))) * 43758.5);
        base = mix(vec3(.006, .012, .034) * (.7 + id * .7), vec3(.2, .22, .24), line * .6); rough = .12; bump *= 0.; grime = .02 + uDust * .8 + det.b * .1;
      } else if (mineral > .5) {
        float dirty = smoothstep(.42, .7, det.b * .6 + tex.b * .5 - vWN.y * .08);                   // rock flour frozen in, bands and stains
        base = mix(base * (.55 + .7 * tex.b), dirt * .7, dirty * .7); rough = clamp(rough + dirty * .5 + (1. - tex.b) * .2, .12, 1.); bump *= .9;
        grime = smoothstep(.55, .95, vWN.y + (det.a - .5) * .6) * .65;
      } else if (smoothed > .5) { bump *= 0.; float foot = vP.y; grime = clamp((.22 - foot * .3) + (det.b - .5) * .3, 0., .5) * (1. - vLook.x);
      } else if (fabric > .5) {                                                                    // woven outer layer: dust works up from the boots
        vec2 weave = sin(vec2(vP.x + vP.z, vP.y) * 900.) * .5 + .5; bump *= .0;
        base *= .86 + .16 * weave.x * weave.y; float foot = smoothstep(.52, .02, vP.y);
        grime = clamp(foot * foot * .85 + (det.b - .5) * .35 * (.4 + foot), .04, .82); rough = .95;
      } else if (lamp > .5) {
        base = vLook.z > .7 ? vec3(.6) : vec3(.012, .016, .02); rough = .08; bump *= 0.;                 // unlit windows are dark glass
      } else if (leaf > .5) { bump *= 0.; base *= .55 + .3 * det.b; }
      else {
        float wear = tex.b; base *= mix(vec3(.42, .36, .32), vec3(1.04), smoothstep(.12, .86, wear));
        rough = clamp(rough + (1. - wear) * .45 - .06, .14, 1.); bump *= .8;
        grime = clamp((1.15 - vW.y) * .3 + (det.b - .5) * .55 + (.8 - wear) * .34 + smoothstep(.5, 1., vWN.y) * (.1 + uDust * .75), 0., .88);
      }
      grime = clamp(grime, 0., .9);
      diffuseColor.rgb = mix(base, dirt * (.8 + .4 * det.a), grime);`,
  '#include <normal_fragment_maps>': /* glsl */ `normal = normalize(normal + bump * 1.5);`,
  '#include <roughnessmap_fragment>': /* glsl */ `float roughnessFactor = mix(rough, .95, grime);`,
  '#include <metalnessmap_fragment>': /* glsl */ `float metalnessFactor = vLook.x * (1. - grime) * (1. - cells);`,
  '#include <emissivemap_fragment>': /* glsl */ `
      float blink = vTint.r > .9 && vTint.g < .3 ? .15 + 2.2 * smoothstep(.8, 1., sin(uClock * 2.6 + vW.x * 1.7 + vW.z)) : 1.;
      float inside = .55 + .7 * smoothstep(.25, .75, texture2D(uDetail, vP.xy * .8 + vP.zz * .8).b);           // rooms are not evenly lit
      totalEmissiveRadiance += pow(vTint.rgb, vec3(2.2)) * vLook.z * uGlow * uOn * blink * (vLook.z > .7 ? 1. : inside);
      vec2 pu = (vW.xz + vWN.xz * 1.7) / ${PAINT.toFixed(1)} + .5; pu.y = 1. - pu.y;            // walls catch the lamps around them
      if (pu.x > 0. && pu.x < 1. && pu.y > 0. && pu.y < 1.)
        totalEmissiveRadiance += diffuseColor.rgb * vec3(1., .64, .34) * texture2D(uPaint, pu).g * uGlow * .34 * exp(-max(vW.y - .4, 0.) * .5) * (1.2 - abs(vWN.y));
      if (leaf > .5) totalEmissiveRadiance += diffuseColor.rgb * uGlow * uOn * .3;          // leaves under grow lamps
      if (uBuild >= 0.) totalEmissiveRadiance += vec3(1., .36, .08) * 5. * smoothstep(.16, 0., uBuild - vW.y);${SIREN_LIGHT}`,
  '#include <aomap_fragment>': /* glsl */ `
      float ao = vTint.a; reflectedLight.indirectDiffuse *= ao; reflectedLight.indirectSpecular *= ao * ao;
      reflectedLight.directDiffuse *= mix(.55, 1., ao);`,
};
