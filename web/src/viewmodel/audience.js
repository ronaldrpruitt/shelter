// Talking to the leader of another colony, face to face.
import {
  answersAbout,
  LEADER_NAMES,
  OPENINGS,
  outcomeAbout,
  REPLIES,
  THANKS,
  WAR_REPLY,
} from '../content/leaders.js';

const REPLY_ICONS = ['heart', 'crew', 'aim'];

const numberFrom = (text) => [...text].reduce((sum, letter) => sum + letter.charCodeAt(0), 0);

/** The next leader of the same colony is somebody else. */
export const leaderName = ({ id, leader }) =>
  LEADER_NAMES[(numberFrom(id) + leader.number * 7) % LEADER_NAMES.length];

export const openingLine = ({ leader }) => OPENINGS[leader.subject][leader.character];

/** What came of it, for the log. */
export const outcomeText = (name, { subject, reaction, materials }) =>
  outcomeAbout(subject, reaction)(name, materials);

export const thanksFrom = (rival) => `${leaderName(rival)}: “${THANKS[rival.leader.character]}”`;

function replies({ id, leader }) {
  const list = REPLIES[leader.subject].map((title, index) => ({
    go: `speak|${id}|${index}`,
    icon: REPLY_ICONS[index],
    title,
  }));
  if (leader.subject === 'TheyThreaten')
    list.push({ go: `takeAtWord|${id}`, icon: 'shield', title: WAR_REPLY });
  return list;
}

/** `said` is what was said last and how they took it, or nothing yet. */
export function audienceScreen(rival, said) {
  const { id, name, leader } = rival;
  const base = { id, colony: name, leader: leaderName(rival) };
  if (!said) return { ...base, line: openingLine(rival), replies: replies(rival) };
  return {
    ...base,
    yours: REPLIES[said.subject][said.approach],
    line: answersAbout(said.subject, said.reaction)[said.character],
    outcome: outcomeText(name, said),
    changes: said.changes,
    canSendDiplomat: !rival.noTalks && leader.listens,
    replies: [],
  };
}

const SPEAK_TITLES = {
  TheyRobbedYou: 'Confront their leader',
  TheyOweAFavour: 'Ask for something back',
};

/** The button that starts it. */
export function speakChoice(rival, speak) {
  const { id, leader } = rival;
  const why = leader.why;
  return {
    go: `work|${speak}`,
    icon: 'crew',
    title: SPEAK_TITLES[leader.subject] || 'Talk to their leader',
    note: why || leaderName({ id, leader }),
    disabled: Boolean(why),
  };
}
