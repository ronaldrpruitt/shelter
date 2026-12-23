import { beforeContact } from './colony.js';
import { supplyCard } from './humanoids.js';

const GOAL_NAMES = {
  power: 'Build solar panels',
  water: 'Build a water recycler',
  food: 'Grow food',
  site: 'Go to the ridge',
  comms: 'Build the antenna',
  ice: 'Find more water',
  bay: 'Build a vehicle bay',
  hopper: 'Build a hopper',
  robots: 'Build a second robot',
  twelve: 'Reach 12 people and robots',
  signal: 'Find who is sending the radio signal',
};

/** What a name leaves out, for the goals still to be met. */
const GOAL_NOTES = {
  twelve: ({ crew }) => `${crew.length} of 12`,
  signal: () => 'Far out on the map. Fly there in the hopper',
};

export function goalsScreen(state) {
  const next = state.objectives.find((goal) => !goal.met);
  const progress = (goal) => {
    if (goal.met) return 'met';
    return goal === next ? 'now' : '';
  };
  return {
    title: beforeContact(state) ? 'Call Earth' : 'Grow your colony',
    goals: state.objectives.map((goal) => ({
      name: GOAL_NAMES[goal.id] || goal.title,
      note: goal.met ? '' : GOAL_NOTES[goal.id]?.(state) || '',
      progress: progress(goal),
    })),
    supplies: supplyCard(state),
  };
}
