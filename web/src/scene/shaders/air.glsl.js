// One sky function colours the dome AND the haze, so distant hills dissolve into exactly the sky behind them.
export const AIR = /* glsl */ `
  uniform vec3 uSunDir, uZen, uHor, uHalo; uniform float uFog, uNight, uDay;
  vec3 skyCol(vec3 d) {
    float h = clamp(d.y, 0., 1.), s = max(dot(d, uSunDir), 0.);
    vec3 c = mix(uHor, uZen, pow(min(1., h * 1.9), .6));
    return c + uHalo * (pow(s, 5.) * .16 + pow(s, 40.) * .4) * (1. - h * .6);
  }
  vec3 haze(vec3 col, vec3 w) {
    vec3 v = w - cameraPosition; float d = length(v); v /= d;
    float f = 1. - exp(-pow(d * uFog, 1.5) * mix(1., .55, smoothstep(0., 55., w.y)));
    return mix(col, skyCol(normalize(vec3(v.x, max(v.y, 0.) + .015, v.z))), f);
  }`;
