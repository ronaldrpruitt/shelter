// Carries out what people have planned, one step at a time. The steps are described in person.js.
import { GUARD_ORDER } from './planner.js';
import { drawWork } from './sparks.js';
import { NO_WAY } from './walker.js';

const INSIDE = 0.75; // metres behind a door before somebody is out of sight
/** The answer of a step that ends this frame's work: they went inside, or have something new to do. */
const DONE = null;

/** What their body is doing. */
function actionOf(person, job) {
  if (person.hello > 0) return 'wave';
  return job?.do ?? (job?.carry ? 'carry' : '');
}

export class Routine {
  constructor(crew) {
    this.crew = crew;
  }

  step(person, dt) {
    if (person.chat) {
      const { speed, action } = this.crew.chats.act(person, dt);
      if (speed === 0) this.turnToFace(person);
      this.crew.walker.settle(person, speed, action, dt);
      return;
    }
    const job = person.todo[0],
      action = actionOf(person, job),
      speed = this.advance(person, job, dt);
    if (speed === DONE) return;
    if (speed === 0) this.turnToFace(person);
    this.crew.walker.settle(person, speed, action, dt, this.doorInUse(job));
  }

  turnToFace(person) {
    const { face, x, z } = person;
    if (face) person.heading = Math.atan2(-(face[1] - z), face[0] - x);
  }

  doorInUse(job) {
    return job?.leave || (job?.near && this.crew.doors.get(job.enter));
  }

  /** Each kind of step returns the speed they are moving at, or DONE. */
  advance(person, job, dt) {
    if (person.hello > 0) {
      person.hello -= dt;
      return 0;
    }
    if (!job) return this.chooseNext(person);
    if (job.leave) return this.leave(person, job.leave, dt);
    if (job.go) return this.go(person, job, dt);
    if (job.do) return this.work(person, job, dt);
    return this.enter(person, job, dt);
  }

  /** Guards stay out and carry on, and a damaged robot stays in the shelter; everybody else goes in. */
  chooseNext(person) {
    const { crew } = this;
    const { order, infirm, humanoid } = person.c,
      staysOut = infirm ? humanoid : order === GUARD_ORDER;
    if (staysOut && !crew.busy.has(person.id)) {
      const plan = crew.plan(person);
      if (plan) {
        person.todo = plan;
        return DONE;
      }
    }
    const home = crew.home(person);
    if (person.c.infirm || home == null) return this.goInside(person);
    person.todo = [{ enter: home }];
    return 0;
  }

  goInside(person) {
    this.crew.vanish(person);
    return DONE;
  }

  /** Waits for the door, then steps out through it. */
  leave(person, door, dt) {
    door.want = 1;
    person.pause -= dt;
    if (person.pause >= 0) return 0;
    const speed = this.crew.walker.toward(person, door.out[0], door.out[1], dt);
    if (speed === 0) person.todo.shift();
    return speed;
  }

  go(person, job, dt) {
    const speed = this.crew.walker.follow(person, job.go, dt);
    if (speed > 0) return speed;
    person.todo.shift();
    // no way there, so no use pretending to do the job
    if (speed === NO_WAY && person.todo[0]?.do) person.todo.shift();
    return 0;
  }

  work(person, job, dt) {
    person.face = job.face;
    job.t -= dt;
    if (job.t < 0) {
      person.todo.shift();
      person.target = null;
    }
    drawWork(this.crew.world, person, job.do);
    return 0;
  }

  enter(person, job, dt) {
    const door = this.crew.doors.get(job.enter);
    if (!door) {
      person.todo.shift();
      return DONE;
    }
    if (job.near) return this.passThrough(person, door, dt);
    const speed = this.crew.walker.follow(person, door.out, dt);
    if (speed === NO_WAY) return this.goInside(person);
    if (speed === 0) {
      job.near = true;
      person.pause = 0.6;
    }
    return speed;
  }

  passThrough(person, door, dt) {
    const { at, dir } = door;
    door.want = 1;
    person.face = at;
    person.pause -= dt;
    if (person.pause >= 0) return 0;
    const speed = this.crew.walker.toward(person, at[0] - dir[0] * INSIDE, at[1] - dir[1] * INSIDE, dt);
    return speed === 0 ? this.goInside(person) : speed;
  }

  /** Brings somebody out of their door, if they have something to do. True when they came. */
  comeOut(person) {
    const { crew } = this,
      door = crew.doors.get(crew.home(person));
    if (!door) {
      person.wait = 9;
      return false;
    }
    const plan = crew.plan(person);
    if (!plan) {
      person.wait = 6 + Math.random() * 14;
      return false;
    }
    crew.appear(person, door.at[0] - door.dir[0] * INSIDE, door.at[1] - door.dir[1] * INSIDE);
    person.heading = Math.atan2(-door.dir[1], door.dir[0]);
    person.figure.rotation.y = person.heading;
    person.todo = [{ leave: door }, ...plan];
    person.pause = 0.7;
    return true;
  }
}
