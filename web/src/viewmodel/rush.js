// Paying extra to have something finished in two sols.
import { amountOf } from './colony.js';

const RUSHED_SOLS = 2;

/** The offer for something under way, or nothing when it is rushed already or as good as done. */
export function rushOffer(state, project) {
  const isNearlyDone = project.sols != null && project.sols <= RUSHED_SOLS;
  if (project.rushed || project.rushCost == null || isNearlyDone) return null;
  return {
    go: `rush|${project.id}`,
    cost: project.rushCost,
    disabled: amountOf(state, 'Materials') < project.rushCost,
  };
}
