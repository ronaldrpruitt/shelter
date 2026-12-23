// Where our people go when a raid starts. Nobody has to be told: whoever is not already behind something
// on the side the raiders come from goes to the nearest cover there, or out to meet them.

const CROWDING = 12; // metres further somebody will go for each person already behind a piece of cover

/** Barricades and sections of wall between the base and the raiders. */
function coverTowards(world, lead) {
  const distance = Math.hypot(lead.x, lead.z);
  return [
    ...[...world.items.values()].filter((item) => /Barricade/.test(item.kind) && item.ok && !item.build),
    ...world.rampart.pieces().map((section) => ({ ...section, size: 1.2 })),
  ].filter((cover) => (cover.x * lead.x + cover.z * lead.z) / distance > Math.hypot(cover.x, cover.z) * 0.8);
}

function nearestCover(covers, users, person) {
  let nearest = null,
    least = Infinity;
  for (const cover of covers) {
    const cost = (users.get(cover) || 0) * CROWDING + Math.hypot(cover.x - person.x, cover.z - person.z);
    if (cost >= least) continue;
    least = cost;
    nearest = cover;
  }
  return nearest;
}

/** A place on the inside of a piece of cover, beside whoever is there already. */
export function placeBehind(nav, cover, number) {
  const distance = Math.hypot(cover.x, cover.z) || 1,
    inside = 1 - (cover.size + 0.4) / distance,
    aside = number - 1.5;
  return nav.open(
    cover.x * inside - (cover.z / distance) * aside,
    cover.z * inside + (cover.x / distance) * aside,
    2.5,
  );
}

/** Somewhere they were already told to be, if it is any use now. */
function ownPost(crew, person, lead) {
  if (person.hold) return person.hold;
  const stand = person.c && crew.planner.standOf(person);
  return stand && stand[0] * lead.x + stand[1] * lead.z > 0 ? stand : null;
}

/** Gives everybody in `defenders` an order. lead: where the first raider is. */
export function takePosts(world, defenders, lead) {
  const { crew } = world,
    covers = coverTowards(world, lead),
    users = new Map();
  for (const person of defenders) {
    const own = ownPost(crew, person, lead);
    if (own) {
      person.order = { at: own, isAuto: true };
      continue;
    }
    const cover = nearestCover(covers, users, person);
    if (!cover) continue;
    const number = (users.get(cover) || 0) + 1,
      at = placeBehind(crew.nav, cover, number);
    users.set(cover, number);
    if (at) person.order = { at, isAuto: true };
  }
}
