// Lines of sight: what a gun can see from where it stands.
import { models, modelNameOf } from '../models/registry.js';

/** How many directions are looked in. */
export const DIRS = 72;
const CIRCLE = 6.2832,
  STEP = 0.75, // metres between looks along a line
  NEAREST = 1.5,
  TARGET_HEIGHT = 0.9, // somebody stooping
  MOST_BLIND = 2; // steps in a row that may be hidden before the view counts as blocked

export const directionAngle = (i) => (i / DIRS) * CIRCLE;

const heights = {};
/** How tall a model stands, in metres. */
function heightOf(name) {
  if (heights[name] != null) return heights[name];
  const model = models[name],
    position = model.solid.attributes.position;
  let top = 0;
  for (let i = 0; i < position.count; i++) top = Math.max(top, position.getY(i));
  return (heights[name] = top * model.scale);
}

function buildingsNear(world, x, z, range, self) {
  return [...world.items.values()]
    .filter((item) => {
      const away = Math.hypot(item.x - x, item.z - z);
      return item.id !== self && !item.build && away < range + item.size && away > 0.5;
    })
    .map((item) => ({
      x: item.x,
      z: item.z,
      r: item.size * 0.8,
      h: heightOf(item.model || modelNameOf(item)),
    }));
}

/** Boulders are given as {x, z, r}, outcrops as a model and its matrix. */
export function footprintOf(block) {
  if (!block.matrix) return block;
  const { elements } = block.matrix;
  return {
    x: elements[12],
    z: elements[14],
    r: models[block.model].scale * Math.hypot(elements[0], elements[2]) * 0.75,
  };
}

function rocksNear(world, x, z, range) {
  return world.ground.blocks
    .map(footprintOf)
    .filter((rock) => {
      const away = Math.hypot(rock.x - x, rock.z - z);
      return rock.r > 0.7 && away < range + rock.r && away > rock.r;
    })
    .map((rock) => ({ x: rock.x, z: rock.z, r: rock.r, h: rock.r * 1.1 }));
}

/** The top of whatever stands at a point, or the ground itself. */
function topAt(height, x, z, ground, obstacles) {
  let top = ground;
  for (const o of obstacles)
    if (Math.hypot(x - o.x, z - o.z) < o.r) top = Math.max(top, height(o.x, o.z) + o.h);
  return top;
}

/** Walks outward along one line until something hides the ground for good. */
function viewAlong(height, eye, cos, sin, range, obstacles) {
  let steepest = -9,
    blind = 0;
  for (let away = NEAREST; away <= range; away += STEP) {
    const x = eye.x + cos * away,
      z = eye.z + sin * away,
      ground = height(x, z),
      top = topAt(height, x, z, ground, obstacles),
      hidden = top > ground + 0.5 || (ground + TARGET_HEIGHT - eye.y) / away < steepest;
    blind = hidden ? blind + 1 : 0;
    if (blind > MOST_BLIND) return Math.max(NEAREST, away - STEP * 2);
    steepest = Math.max(steepest, (top - eye.y) / away);
  }
  return range;
}

/** How far something can see each way, from +x round towards +z: ridges, rocks and buildings end it. */
export function sight(world, x, z, range, eyeHeight = 1.6, self = null) {
  const height = world.ground.height,
    eye = { x, y: height(x, z) + eyeHeight, z },
    obstacles = [...buildingsNear(world, x, z, range, self), ...rocksNear(world, x, z, range)];
  return Array.from({ length: DIRS }, (_, i) => {
    const cos = Math.cos(directionAngle(i)),
      sin = Math.sin(directionAngle(i)),
      inLine = obstacles.filter(
        (o) => (o.x - x) * cos + (o.z - z) * sin > 0 && Math.abs((o.x - x) * sin - (o.z - z) * cos) < o.r,
      );
    return viewAlong(height, eye, cos, sin, range, inLine);
  });
}
