// The jobs nobody should have to ask for.
import { ORDER } from '../../content/people.js';
import { amountOf } from '../colony.js';
import { isRunningThin, nobodyBuilds } from './context.js';
import { couldFarmMore } from './farmers.js';
import { isFlareNear, minersAreKeptIn } from './needs.js';

function mineNeedsPeople(state) {
  const isSafeOutside = !isFlareNear(state) && !state.weather.storm;
  const isEmpty = state.outposts.some((o) => !o.staff.length && o.slots && !o.silent);
  return isSafeOutside && isEmpty && !minersAreKeptIn(state);
}

const panelsAreDirty = (state) => state.dust > 0.3 && !state.crew.some((c) => c.order === ORDER.repairs);

const canRunWorkshop = (state) => amountOf(state, 'Power') > 20 && !isRunningThin(state, 'Food', 25);

/** The order somebody would obviously be given now, or nothing. */
export function choreFor(state) {
  const available = state.crew.filter((c) => c.free && !c.infirm && c.order === ORDER.auto).length;
  if (!available) return null;
  if (isRunningThin(state, 'Food', 90) && couldFarmMore(state)) return ORDER.auto;
  if (panelsAreDirty(state)) return ORDER.repairs;
  if (available > 2 && mineNeedsPeople(state)) return ORDER.outpost;
  return nobodyBuilds(state) && available > 1 && canRunWorkshop(state) ? ORDER.workshop : null;
}
