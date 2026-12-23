/** Every loaded model by name: { scale, solid, glass }. Geometry is normalised to +-1, `scale` is metres. */
export const models = {};

/** The model of a building at its level, or the plain one where that level has no model of its own. */
export const modelNameOf = (building) =>
  models[building.kind + building.tier] ? building.kind + building.tier : building.kind + '1';
