// The sweep of the red light on the main dome, over the ground and everything that stands on it.
// uSiren: x and z of the lamp, the angle it has turned to, and how strong it is.
export const SIREN_UNIFORM = 'uniform vec4 uSiren;';

export const SIREN_LIGHT = /* glsl */ `
      if (uSiren.w > 0.) {
        vec2 fromLamp = vW.xz - uSiren.xy; float away = length(fromLamp);
        float facing = abs(dot(fromLamp / max(away, .01), vec2(cos(uSiren.z), sin(uSiren.z))));
        totalEmissiveRadiance += (diffuseColor.rgb + .06) * vec3(1., .025, .015) * uSiren.w * (4.5 * pow(facing, 18.) + .25) * exp(-away * .035);
      }`;
