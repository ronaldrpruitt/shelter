// The keyboard for a drone. The thumb stick on the screen writes to `flight.stick` instead.

const KEYS = {
  KeyW: 'up',
  ArrowUp: 'up',
  KeyS: 'down',
  ArrowDown: 'down',
  KeyA: 'left',
  ArrowLeft: 'left',
  KeyD: 'right',
  ArrowRight: 'right',
  ShiftLeft: 'fast',
  ShiftRight: 'fast',
  Space: 'fast',
  KeyH: 'home',
  KeyT: 'tag',
  KeyV: 'view',
  KeyF: 'fire',
};

export class FlightKeys {
  /** commands: what to call for the keys that do something once, by name. The rest are held down. */
  constructor(commands) {
    this.commands = commands;
    this.held = new Set();
    this.onDown = (event) => this.press(event);
    this.onUp = (event) => this.held.delete(KEYS[event.code]);
    addEventListener('keydown', this.onDown);
    addEventListener('keyup', this.onUp);
  }

  press(event) {
    const key = KEYS[event.code];
    if (!key) return;
    event.preventDefault();
    if (event.repeat) return;
    if (this.commands[key]) this.commands[key]();
    else this.held.add(key);
  }

  /** 1 while a key is down, otherwise 0. */
  has(key) {
    return this.held.has(key) ? 1 : 0;
  }

  release() {
    removeEventListener('keydown', this.onDown);
    removeEventListener('keyup', this.onUp);
  }
}
