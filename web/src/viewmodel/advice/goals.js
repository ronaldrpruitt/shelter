// The next step towards the goal you are on.
import { hasBuilding } from '../colony.js';
import { BUILD_ROBOT_LABEL } from '../humanoids.js';
import { nearestPlace } from './context.js';
import { moreWater, pressingNeed, staffGreenhouse } from './needs.js';
import { afford, buildStep, driveTo, upgradeStep, waitFor } from './steps.js';

const buildOrWait = (state, kind, text, waiting) =>
  hasBuilding(state, kind) ? waitFor(waiting) : buildStep(state, kind, text);

function buildHopper(state) {
  const project = state.projects.find((p) => p.job === 'Vehicle');
  if (project) return waitFor(`Building: ${project.name}`, project.sols);
  const bay = state.modules.find((m) => m.kind === 'VehicleBay');
  const step = { icon: 'build', text: 'Build the hopper', do: `open|module|${bay?.id}` };
  return afford(state, state.vehicle.nextCost, 'the hopper', step);
}

/** One more robot: a bay to build it in, parts to build it from, and a charger to put it on. */
function anotherRobot(state) {
  const { why, nextPod, building, cost } = state.humanoids;
  if (!hasBuilding(state, 'RobotBay')) return buildStep(state, 'RobotBay', 'Build a robot bay');
  if (building) return waitFor('Building a robot', state.projects.find((p) => p.job === 'Humanoid')?.sols);
  const step = { icon: 'robot', text: BUILD_ROBOT_LABEL, do: 'open|crew|everybody' };
  if (!why) return step;
  if (/charger/.test(why))
    return upgradeStep(state, 'RobotBay', 'Make room for more robots') || waitFor('Every charger is taken');
  if (/materials/.test(why)) return afford(state, cost, 'a robot', step);
  if (!/robot parts/.test(why)) return waitFor(why);
  const pod = nearestPlace(state, 'SupplyDrop');
  return driveTo(state, pod, 'Fetch the supply pod') || waitFor('Earth is sending robot parts', nextPod);
}

function answerSignal(state) {
  const signal = state.map.find((m) => m.kind === 'Signal');
  if (signal?.reachable) return driveTo(state, signal, 'Answer the signal');
  return upgradeStep(state, 'CommsArray', 'Upgrade the antenna') || waitFor('Listening for the signal');
}

const GOAL_STEPS = {
  power: (state) => buildStep(state, 'Generator', 'Build solar panels'),
  water: (state) =>
    buildOrWait(state, 'LifeSupport', 'Build a water recycler', 'Repairing the water recycler'),
  food: (state) =>
    hasBuilding(state, 'Greenhouse')
      ? staffGreenhouse(state)
      : buildStep(state, 'Greenhouse', 'Build a greenhouse'),
  site: (state) =>
    driveTo(state, nearestPlace(state, 'HighGround'), 'Go to the ridge') ||
    waitFor('Scanning for high ground'),
  comms: (state) => buildOrWait(state, 'CommsArray', 'Build the antenna', 'Repairing the antenna'),
  ice: moreWater,
  bay: (state) => buildStep(state, 'VehicleBay', 'Build a vehicle bay'),
  hopper: buildHopper,
  robots: anotherRobot,
  twelve: anotherRobot,
  signal: answerSignal,
};

const allGoalsMet = ({ settled }) => ({
  icon: 'map',
  text: settled ? 'Mars is yours' : 'Keep exploring',
  sub: settled ? 'Keep building' : '',
  do: 'open|map',
  wait: true,
});

/** What the colony itself needs next. The goals come after staying alive. */
export function basicStep(state) {
  const need = pressingNeed(state);
  if (need) return need;
  const goal = state.objectives.find((g) => !g.met);
  if (!goal) return allGoalsMet(state);
  const step = GOAL_STEPS[goal.id];
  return step ? step(state) : { icon: 'map', text: goal.title, do: `open|${goal.screen || 'goals'}` };
}
