// The robots: how many there are, what the next one needs, and when Earth sends more parts.
import { beforeContact, hasBuilding } from './colony.js';
import { sols } from './format.js';

export const BUILD_ROBOT_LABEL = 'Build a robot';

function podLine(state) {
  if (beforeContact(state)) return 'Finish the antenna. Then Earth sends parts.';
  return `Earth's next supply pod lands in ${sols(state.humanoids.nextPod)}, with parts for one.`;
}

/** What stands between you and one more robot: a line of text, and a button if there is something to press. */
function nextRobot(state) {
  const { why, cost, building } = state.humanoids;
  if (!hasBuilding(state, 'RobotBay')) {
    const isComing = state.projects.some((p) => p.kind === 'RobotBay');
    return isComing
      ? { line: 'The robot bay is being built.' }
      : {
          line: 'A robot bay builds more and charges them.',
          action: { label: 'Robot bay', go: 'open|build|RobotBay1' },
        };
  }
  if (!why) return { action: { label: `${BUILD_ROBOT_LABEL}, ${cost} materials`, go: 'buildHumanoid' } };
  if (/robot parts/.test(why)) return { line: podLine(state) };
  if (/charger/.test(why)) return { line: building ? 'One is being built.' : 'Every charger is taken.' };
  return { line: why };
}

/** The same card wherever somebody might look for it. */
export function humanoidCard(state) {
  const { count, chargers } = state.humanoids;
  const { line = '', action = null } = nextRobot(state);
  return { title: `Robots ${count} of ${chargers}`, line, action };
}

export function supplyCard(state) {
  if (beforeContact(state))
    return { title: 'Earth cannot hear you yet', line: 'Finish the antenna, then it sends supplies.' };
  return {
    title: `Supply pod in ${sols(state.humanoids.nextPod)}`,
    line: 'Materials, food, and parts for a robot. Go and get it when it lands.',
  };
}
