// A hint nobody follows gives way for a while, so the next best thing gets its turn.
const SHOWN_SOLS = 12;
const REST_SOLS = 40;

/** Writes down when a hint was first shown, and starts again once it has rested. */
export function rememberHint(meta, hint, sol) {
  if (!hint?.opt) return;
  const hinted = (meta.hinted ||= {});
  const first = hinted[hint.opt];
  if (first === undefined || sol - first >= SHOWN_SOLS + REST_SOLS) hinted[hint.opt] = sol;
}

export function isResting({ hinted = {}, sol }, topic) {
  const age = sol - hinted[topic];
  return age >= SHOWN_SOLS && age < SHOWN_SOLS + REST_SOLS;
}
