// What your people think of you.
const HAPPY = 75,
  UNHAPPY = 35;

const MOODS = {
  good: { word: 'Your people love you', line: 'They work faster, and others hear about it.' },
  fine: { word: 'Your people are content', line: 'Share a luxury to cheer them up.' },
  bad: { word: 'Your people are unhappy', line: 'They work slower, and somebody may leave.' },
};

function moodOf(approval) {
  if (approval >= HAPPY) return 'good';
  return approval <= UNHAPPY ? 'bad' : 'fine';
}

export function approvalCard({ approval, complaints }) {
  const mood = moodOf(approval);
  const { word, line } = MOODS[mood];
  return { mood, word, line: complaints.length ? `${complaints[0]}.` : line, share: approval / 100 };
}
