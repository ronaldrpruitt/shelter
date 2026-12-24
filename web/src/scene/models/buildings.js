// The buildings of a colony. They share one look: see hull.js.
import { cities } from './buildings/cities.js';
import { greenhouses } from './buildings/greenhouses.js';
import { homes } from './buildings/homes.js';
import { plants } from './buildings/plants.js';
import { shelters } from './buildings/shelters.js';
import { works } from './buildings/works.js';
import { Hull } from './hull.js';
import { models } from './registry.js';

const BIGGER = 1.18;

function drawn(draw) {
  const hull = new Hull();
  draw(hull);
  return hull.finish();
}

/** Makes a model the first time somebody asks for it: a phone would take a second to draw them all. */
function whenNeeded(name, make) {
  Object.defineProperty(models, name, {
    configurable: true,
    enumerable: true,
    get() {
      const value = make();
      Object.defineProperty(models, name, { value });
      return value;
    },
  });
}

export function addBuildings() {
  const all = { ...homes, ...greenhouses, ...works, ...plants, ...shelters, ...cities };
  for (const name in all) whenNeeded(name, () => drawn(all[name]));
  // the biggest storage is the warehouse again, a size up
  whenNeeded('StorageDepot3', () => {
    const { StorageDepot2: warehouse } = models;
    return { ...warehouse, scale: warehouse.scale * BIGGER };
  });
}
