// How every gun to collect looks, who made it and its story. The rules know what it is called and how rare it is.
import { HEAVY_GUNS } from './guns/heavy.js';
import { LIGHT_GUNS } from './guns/light.js';

/** What each family is like to shoot. */
export const FAMILIES = {
  pistol: { name: 'Pistol', about: 'Quick to draw and reload' },
  rifle: { name: 'Rifle', about: 'Good at everything' },
  long: { name: 'Long rifle', about: 'One slow shot that counts' },
  scatter: { name: 'Scatter gun', about: 'Close up only' },
  energy: { name: 'Energy gun', about: 'No reload, but it runs hot' },
};

/** By id. `parts`: the sight, the magazine and whatever else is on it. */
export const GUNS = { ...LIGHT_GUNS, ...HEAVY_GUNS };
