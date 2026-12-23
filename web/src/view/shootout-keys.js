// The keyboard in a shootout: W, A, S and D or the arrows move, the other keys do what the buttons do.

/** Which way each key goes: ahead, right. */
const WALK = {
  KeyW: [1, 0],
  KeyA: [0, -1],
  KeyS: [-1, 0],
  KeyD: [0, 1],
  ArrowUp: [1, 0],
  ArrowLeft: [0, -1],
  ArrowDown: [-1, 0],
  ArrowRight: [0, 1],
};
const KEYS = { KeyC: 'duck', ShiftLeft: 'duck', Space: 'fire', KeyR: 'reload' };

/** Answers a function that stops listening. */
export function listenToKeys(fight) {
  const held = new Set();
  const walk = (code, isDown) => {
    if (isDown) held.add(code);
    else held.delete(code);
    const sum = [0, 0];
    for (const key of held) WALK[key].forEach((amount, i) => (sum[i] += amount));
    fight.feet.ask(...sum);
  };
  const press = (key, isDown, isRepeat) => {
    if (key === 'fire') fight.isFiring = isDown;
    else if (key === 'reload') fight.reload();
    else if (!isRepeat) fight.duck(isDown);
  };
  const listen = (event) => {
    const { code, type, repeat } = event;
    if (!WALK[code] && !KEYS[code]) return;
    event.preventDefault();
    const isDown = type === 'keydown';
    if (WALK[code]) walk(code, isDown);
    else press(KEYS[code], isDown, repeat);
  };
  addEventListener('keydown', listen);
  addEventListener('keyup', listen);
  return () => {
    removeEventListener('keydown', listen);
    removeEventListener('keyup', listen);
  };
}
