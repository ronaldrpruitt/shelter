// What your people think of you.
const HAPPY = 75,
  UNHAPPY = 35;

const MOODS = {
  good: { short: 'happy', word: 'Your people love you', line: 'They work faster, and others hear about it.' },
  fine: { short: 'content', word: 'Your people are content', line: 'Share a luxury to cheer them up.' },
  bad: {
    short: 'unhappy',
    word: 'Your people are unhappy',
    line: 'They work slower, and somebody may leave.',
  },
};

function moodOf(approval) {
  if (approval >= HAPPY) return 'good';
  return approval <= UNHAPPY ? 'bad' : 'fine';
}

export function approvalCard({ approval, complaints }) {
  const mood = moodOf(approval);
  const { short, word, line } = MOODS[mood];
  return { mood, short, word, line: complaints.length ? `${complaints[0]}.` : line, share: approval / 100 };
}
