// Who runs another colony.
import { LEADER_NAMES, THANKS } from '../content/leaders.js';

const numberFrom = (text) => [...text].reduce((sum, letter) => sum + letter.charCodeAt(0), 0);

/** The next leader of the same colony is somebody else. */
export const leaderName = ({ id, leader }) =>
  LEADER_NAMES[(numberFrom(id) + leader.number * 7) % LEADER_NAMES.length];

export const thanksFrom = (rival) => `${leaderName(rival)}: “${THANKS[rival.leader.character]}”`;
