// Fingers and the mouse on the picture. MapControls does the panning and zooming; this decides what is a tap,
// and lets whatever is being placed be dragged.

const GRAB_RADIUS = 74, // pixels
  TAP_SLIP = 9,
  DRAG_SLIP = 6;

const distanceFrom = (event, [x, y]) => Math.hypot(event.clientX - x, event.clientY - y);

export class Gestures {
  constructor(world, canvas) {
    this.world = world;
    this.canvas = canvas;
    /** Where the finger went down, as [x, y], while it could still be a tap. */
    this.down = null;
    /** From the finger to the thing being dragged, as [x, y]. */
    this.grab = null;
    /** Where on the screen it was dragged to since the last frame. */
    this.aimAt = null;
    this.listen(canvas);
  }

  listen(canvas) {
    canvas.addEventListener('pointerdown', (e) => this.takeOver(e), true);
    canvas.addEventListener('pointerdown', (e) => this.grabGhost(e), true);
    canvas.addEventListener('pointermove', (e) => this.dragGhost(e));
    for (const end of ['pointerup', 'pointercancel'])
      canvas.addEventListener(end, (e) => this.dropGhost(e), true);
    canvas.addEventListener('pointermove', (e) => {
      if (e.buttons && this.down && distanceFrom(e, this.down) > DRAG_SLIP) this.stopGlide();
    });
    canvas.addEventListener('wheel', () => this.stopGlide(), { passive: true });
    canvas.addEventListener('pointerdown', (e) => {
      this.down = e.isPrimary ? [e.clientX, e.clientY] : null;
    });
    canvas.addEventListener('pointerup', (e) => this.lift(e));
  }

  /** Hands the view back to the player, whatever was holding it. */
  release() {
    const { controls, flight } = this.world;
    controls._pointers.length = 0;
    controls._pointerPositions = {};
    controls.state = -1;
    if (!flight) controls.enabled = true;
    this.grab = null;
  }

  /** Lets go of whatever is being dragged. */
  letGo() {
    this.grab = null;
    this.aimAt = null;
    this.world.controls.enabled = true;
  }

  /**
   * A first finger means nothing else is touching: forget any finger whose end was never reported,
   * or the next one counts as a pinch.
   */
  takeOver(event) {
    if (event.isPrimary) this.release();
    else this.world.goal = null;
  }

  /** A finger on the ground always wins over a camera move that is still going on. */
  stopGlide() {
    if (!this.world.flight) this.world.goal = null;
  }

  /** Whatever is being placed can be dragged by the finger that lands near it. */
  grabGhost(event) {
    const { ghost, controls } = this.world;
    if (!ghost || !event.isPrimary) return;
    const { x, y } = this.world.screen(ghost, 1);
    if (distanceFrom(event, [x, y]) > GRAB_RADIUS) return;
    controls.enabled = false;
    this.grab = [x - event.clientX, y - event.clientY];
    try {
      this.canvas.setPointerCapture(event.pointerId);
    } catch {
      // a made-up pointer, as tests send, cannot be captured
    }
  }

  dragGhost(event) {
    if (this.grab && event.isPrimary)
      this.aimAt = [event.clientX + this.grab[0], event.clientY + this.grab[1]];
  }

  dropGhost(event) {
    if (!this.grab || !event.isPrimary) return;
    this.grab = null;
    this.world.controls.enabled = true;
    if (this.aimAt) this.down = null; // it was a drag, not a tap
  }

  lift(event) {
    const { world, down } = this,
      { clientX: x, clientY: y } = event;
    this.down = null;
    if (!down || distanceFrom(event, down) >= TAP_SLIP) return;
    // nothing at home can be reached from the city or a flight
    if (world.flight) world.flight.on?.beside?.();
    else if (world.map.on) world.onMapTap?.(x, y);
    else world.onTap?.(world.pick(x, y), world.crew.pick(x, y), x, y);
  }

  /** Reports where the thing being placed was dragged to, once a frame at most. */
  step() {
    if (!this.aimAt) return;
    const spot = this.world.floor(...this.aimAt);
    this.aimAt = null;
    if (spot && this.world.ghost) this.world.onAim?.(...spot);
  }
}
