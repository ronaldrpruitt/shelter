// Taps and keys, turned into named commands.

const PRESS_MS = 170;
/** A double tap must not press whatever just appeared under the finger. */
const SWAP_GUARD_MS = 350;

const barOf = (button) => {
  if (button.closest('.dock')) return 'dock';
  return button.closest('.mapdock') ? 'mapdock' : '';
};

/**
 * Every button names what it does in data-do: "command|argument|argument".
 * `swappedAt` answers when one bottom bar last replaced the other.
 */
export function listenForCommands(root, run, swappedAt) {
  let lastBar = 'dock';
  root.addEventListener('click', (event) => {
    const button = event.target.closest('[data-do]');
    if (!button || button.disabled) return;
    const bar = barOf(button);
    if (bar && bar !== lastBar && performance.now() - swappedAt() < SWAP_GUARD_MS) return;
    if (bar) lastBar = bar;
    const [name, ...args] = button.dataset.do.split('|');
    run(name, args);
  });
}

/** Every button answers the finger, for long enough to see. */
export function animatePresses() {
  addEventListener('pointerdown', (event) => {
    const button = event.target.closest?.('button');
    if (!button || button.disabled) return;
    button.classList.add('press');
    const pressedAt = performance.now();
    const release = () => {
      removeEventListener('pointerup', release);
      removeEventListener('pointercancel', release);
      const rest = Math.max(0, PRESS_MS - (performance.now() - pressedAt));
      setTimeout(() => button.classList.remove('press'), rest);
    };
    addEventListener('pointerup', release);
    addEventListener('pointercancel', release);
  });
}

/** The game does its own zooming: two fingers on a button must not blow up the whole page. */
export function preventPageZoom() {
  const options = { passive: false };
  const block = (event) => event.preventDefault();
  addEventListener('touchmove', (event) => event.touches.length > 1 && block(event), options);
  for (const type of ['gesturestart', 'gesturechange']) addEventListener(type, block, options);
}

export function listenForKeys({ onEscape, onSpace }) {
  addEventListener('keydown', (event) => {
    if (event.key === 'Escape') onEscape();
    if (event.key !== ' ' || event.target !== document.body) return;
    event.preventDefault();
    onSpace();
  });
}
