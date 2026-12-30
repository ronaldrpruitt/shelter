# Shelter — Game Plan

> **Status:** Planning. Nothing built yet.
> **Goal:** Ship a complete, published survival/base-building game to iOS + Android.
> **Success is defined as shipping.** Every decision below is
> weighted toward "can one person actually finish this."

---

## 1. Concept

You run a small colony on **Mars**. **Keep it alive, push outward, and find
out what is on the rest of the map.**

You start with a handful of crew, a few modules, and a tiny circle of explored
ground. Everything you need to grow is somewhere out there. Better vehicles let
you reach farther; farther means better resources and stranger discoveries.

The long arc is to build and launch an interplanetary probe — and then keep
going, while it reports back on worlds you will never reach.

**References:** *Surviving Mars* (colony systems), *Fallout Shelter* (mobile
session shape, and its documented mistakes), *Civilization* (fog-of-war
exploration as the engine of play).

### The setting: Mars

Chosen over the Moon 2026-09-09. Mars means **nobody is coming** — the isolation
is the point, and it justifies why everything must be built or found locally.

What Mars specifically gives the design:

| Fact | Design consequence |
|---|---|
| **Global dust storms** | The signature threat. Slow-onset and iconic, and it attacks **power** by blanketing solar. Ideal threat shape: visible in advance, so preparation matters and it is never random punishment. |
| **Sol ≈ 24.6 hours** | No long-night problem (that was the Moon's constraint). Solar works *except* during storms — so power crises have a readable, non-arbitrary cause. |
| **Thin CO₂ atmosphere** | In-situ resource utilisation is real technology, not invention: **CO₂ → oxygen** (MOXIE-style), **CO₂ + H₂ → methane fuel** (Sabatier). Grounded efficiency unlocks. |
| **Subsurface water ice** | Justifies ice deposits and mining outposts. |
| **Regolith** | Sinter into building material locally — but it carries **perchlorates**, which are toxic. A hazard with real teeth. |
| **No magnetosphere** | Radiation shielding matters, which is why **lava tubes** are a genuine proposed Mars habitat strategy — the discovery is scientifically credible, not a game-ism. |
| **0.38 g** | Flavour; not simulated. |

**Correction to an earlier draft:** a *thermal vent* was listed as a discovery.
Mars is geologically quiet — no volcanism to tap. Replaced with a **buried
reactor from an earlier mission**: same effect (power independent of sun and
storms), grounded, and it feeds the abandoned-expedition thread.

### CRAFT STANDARD: get the small things right

A standing instruction, not a one-off. Where a detail is *free to get right*, get
it right — the audience for this game is people who notice, and accuracy is
usually more distinctive than the generic version anyway.

Worked examples already in the build:

| Generic version | What we did instead |
|---|---|
| Orange rocket flame | **Methalox burns blue-white and nearly transparent.** Orange is kerosene or solids. |
| Tight columnar exhaust | **Thin air makes the plume flare wide** — Mars is 0.6% of Earth's pressure. |
| Engine on for the whole flight | **Ballistic hop: burn, coast, burn.** The engine is off through the middle, which is accurate AND makes the plume mean something. |
| Ice scattered at random | **Ice sits in crater floors and glaciers**, where radar actually found it. |
| Wrecks scattered at random | **Wrecks are on low flat plains** — the only terrain a lander survives. |
| Life support "produces" water | **It recycles it.** Nothing makes water on Mars. |
| A crew member per module | **Chemical plant is automated**; biological and craft work needs hands. |

None of these cost more than the generic version. Several cost less.

#### And verify visually — write, render, LOOK, fix

The Blender pipeline and the Unity FX both render headlessly to a PNG that gets
inspected. This is not optional politeness: the first thruster capture showed the
plume as **a scatter of grey boxes**, because particles without a soft texture
render as hard quads. That was invisible in the source and obvious in the image.

`Shelter/Capture Thruster FX` (or `-executeMethod Shelter.EditorTools.FxCapture.Capture`)
renders the effect deterministically via `ParticleSystem.Simulate`, so the capture
is reproducible rather than dependent on which frame happened to land.

### PLAUSIBLE, NOT DOCUMENTARY — the three tiers

The target audience is people who care whether the chemistry is right, and this
is the project's **clearest differentiator** — there is no rigorous Mars colony
sim on mobile, and that audience writes long reviews and evangelises, which is
the only real answer to the discovery problem.

But accuracy is a *constraint on the simulation*, not a ban on invention.
Credibility comes from the everyday things being right, not from refusing to
speculate. *The Expanse* invents both the Epstein drive and the protomolecule,
yet its ships must still flip and burn — which is exactly why it reads as smart.

| Tier | Covers | Rule |
|---|---|---|
| **1 — Rigorous** | power budgets, life support, radiation dose, ISRU chemistry, dust behaviour, crop light demand, salvaged hardware | **Must be honest.** The player touches it every session. |
| **2 — Plausible extrapolation** | near-future technology that does not exist but breaks no physics | **Invent freely.** |
| **3 — Fenced speculation** | the artifacts, and whatever left them | **One premise. Never explained.** |

**Be generous in tier 2, disciplined in tier 1.**

Tier 2 explicitly includes: larger fission reactors (Kilopower is real; bigger is
extrapolation), regolith-composite fabrication, autonomous construction drones,
closed-loop recycling beyond current efficiency, engineered crops, orbital relay
and fuel-depot infrastructure, long-duration EVA suits.

> **Time compression is always fine** and expected. Production rates, build
> times, map scale and crew numbers are tuned for play. Nobody objects to
> compressed time; they object to a reaction that works wrong.

#### Accuracy that generates gameplay for free

**Radiation dose as a per-crew accumulating stat.** Mars surface radiation runs
roughly 0.7 mSv/day (Curiosity's RAD instrument) versus ~6.2 mSv/*year* on
Earth. Each crew member carries a lifetime dose, so repeatedly sending your best
technician out is genuinely dangerous. It forces rotation, makes shielding
matter, and gives lava tubes a hard mechanical justification.

An entire meaningful constraint, free, from getting the science right.

Others in the same vein: perchlorates (~0.5–1% of regolith) make soil handling
hazardous; dust continuously degrades solar output and must be cleared; global
dust storms recur roughly every three Mars years and can last weeks.

> **Figures above are from memory and MUST be sourced before they are baked into
> balance.** Primary references: NASA technical reports, Curiosity RAD results,
> Perseverance MOXIE results, Zubrin's *Mars Direct*, MOLA topography.

#### Consequence: the mystery is HUMAN, not alien

A hard-SF Mars sim with an alien signal is a genre collision, and the audience
being courted will reject it. **Revised 2026-09-09:** the mystery thread is a
**classified earlier mission** — a programme the colony was never briefed on.

Everything mechanical survives: the unexplained blueprint (better than yours,
because it came from a bigger budget with no oversight), unrepairable with your
materials (the supply chain that made it no longer exists for you), the logs,
the foreshadowing, and the never-see-them constraint. Only the fiction changes,
and it now sits inside hard SF.

### Why you are on Mars

**A science mission that becomes something else.**

The stated purpose is twofold: determine whether Mars ever hosted life, and
prove a colony can be self-sufficient. The engineering half *is* the colony sim.
The science half is the artifacts. What you find is an answer far larger than
the question you were sent to ask.

This premise makes every system necessary rather than arbitrary — self-
sufficiency is the mission, not a score; exploration is the assignment, not
looting; the artifacts are the thing you were sent to look for, answered wrong.

#### What is actually worth competing over

**Nothing on Mars is worth the launch cost to export.** Any real competition is
over the resources needed to *establish and hold a colony* — scarce, localised,
and finite:

| Resource | Why it decides everything |
|---|---|
| **Water ice** | Life support, agriculture, and — via electrolysis + Sabatier — fuel |
| **Lava tubes** | Pre-made radiation shelter; cannot be manufactured |
| **Prime landing sites** | Flat, low-elevation (thicker air for aerobraking), close to ice |
| **Perchlorates** | Toxic, but a source of oxygen and rocket oxidiser |
| **Iron oxide** | Abundant — it is why the planet is red — and usable for steel |

> Note for accuracy: **Helium-3 is the Moon, not Mars.** A common mix-up the
> target audience will catch instantly.

Real-world texture: the Outer Space Treaty forbids sovereignty claims but says
almost nothing clear about resource extraction. That ambiguity is genuine and
unresolved.

#### The rivals — SUPERSEDED 2026-12-22

The game now has combat, spies, prisoners, trade and alliances, at the owner's request:
a colony builder with the feel of Command & Conquer, Warcraft and Civilization. Two invented
rivals, Vostok and Tianlong, raid, sabotage, trade, ask for help and can become allies. The
rules are in `sim/Shelter.Logic/Conflict` and `MarsColony.Conflict/Diplomacy/Watch.cs`.
What follows in this section is the original decision, kept for the reasoning.

#### The rival — presence, not simulation (original)

A second agency is establishing its own colony. It is **not** a simulated
opponent, and there is **no combat and no espionage**:

- Their claimed sites appear on your map, marked and **permanently unavailable**
- They claim sites **on a schedule** — reach the ice cave first or lose it
- You never see their colony, never fight them, never manage a relationship
- Contact is occasional, terse, formal transmissions

**A race against a timer with a face.** Implementation is a claim schedule on
map tiles — pacing content, not a system. But it turns exploration from
leisurely into urgent, and makes the map *shrink* as the game goes on, which is
a far better late-game pressure than escalating storms.

**Sabotage is rejected**: it requires enemy agency inside your base (an
espionage system, cut by name) and collides with "death must trace to a
decision" (§3). The cheap substitute is **ambiguous incidents** — a component
fails in a way that does not quite make sense, and you never find out whether it
was sabotage, dust, or luck.

### Design pillars

Three. Every feature must serve one, or it is cut.

1. **Allocation is the game.** Never enough people for everything that needs
   doing. The interesting moment is always choosing what to neglect.
2. **The map pulls you forward.** Fog clearing, new terrain, new finds. Range is
   progression, and every upgrade visibly grows your world.
3. **Crew are people, not stats.** Names and skills. A death should cost the
   player something, not just a headcount.

### THE GOVERNING RULE

> **Length comes from map and content. Never from new systems.**

This project's design repeatedly grew by adding systems — espionage, politics,
empire, an information economy — and each time it moved further from something
one person could finish. Test every future idea against this rule.

*"Another region with a new resource"* → content. Yes.
*"A diplomacy layer"* → a system. No.

Systems stay flat. The map grows.

---

## 2. Scope

### v1 — what ships

| System | v1 scope | NOT in v1 |
|---|---|---|
| Resources | **Power · Life Support (water) · Food · Materials · Fuel** | medicine, currency, research points |
| Modules | **7** types × 3 tiers (incl. Greenhouse, Lab) | module merging, partial damage states |
| Crew | up to ~12, named, one skill rating, **cumulative dose**, **optional cover identity** | relationships, aging, children, traits |
| Jobs | drag a crew member into a module or outpost | priority matrices, scheduling, shifts |
| Failures | acute, one module at a time | per-module decay bars, chronic upkeep |
| **Map** | fog-of-war regions; deposits, wrecks, hazards, **capability discoveries**, **artifacts** | procedural infinite map, biome simulation |
| **Vehicles** | 3 tiers, each unlocking a range ring | vehicle customisation, fuel logistics, convoys |
| **Outposts** | ice mine + ore mine, crewed, off-base; **each lifts a growth cap** | outpost defense, outpost-to-outpost logistics |
| Deployments | pick crew, pick a site, 3 choices, return | real-time timers, tactical combat |
| Threats | environmental — breach, storm, impact, failure, **solar particle events** | combat, espionage, simulated rival colony |
| **Rival** | claim-race on map tiles; ~6 state values; transmissions | a simulated rival colony, combat |
| **Espionage** | 2 specialists, ranks 1–5, missions both ways, Security assignment, **prisoners + exchange + extraction** | agent rosters beyond crew, assassination, politics |
| Goal | build and launch an **interplanetary probe** | actually visiting other planets |
| Save | local, single slot | cloud save, multiple slots |

**Target length: 15–25 hours to launch, then open-ended.** The colony persists
after the goal; probe reports keep arriving.

### Explicitly deferred

Designed in detail during planning, deliberately postponed. Each is a second
game's worth of work. Listed by name so re-adding one is a *visible decision*,
not drift.

- **Other colonies** — rivals, conquest, empire management, delegation
- **Colony politics** — mayors, judges, elections, blackmail, coups
  *(espionage was deferred here five times, then moved INTO v1 on 2026-09-09 —
  see §3. Politics stays deferred.)*
- **Information as a resource** — the two-layer reality/record model where the
  administrator controls what the population believes. The most genuinely novel
  idea we found; cut because it pulled against the game's centre of gravity.
  A strong candidate for a sequel.
- **Probe→expedition two-stage funnel** — merged into single deployments
- **Power priority / brownouts**, **research as a separate system**,
  **surface-vs-subsurface building**

### HARD CONSTRAINT: you never meet them

The mystery is a **classified earlier human mission** (see §1 — hard SF, no
aliens). You find its traces: caches, wreckage, logs, and technology built to a
standard you cannot match or repair. **Nobody from it is ever depicted, voiced,
or named**, and it is never fully explained what happened to them.

A quality decision as much as a scope one — the unexplained is always stronger
than the explained, and it saves an entire character-art and dialogue pipeline.

### The vertical slice comes first

Before any content work: **one module, one crew member, one resource, one
failure event, one deployment that reveals one map tile — running on a real
phone.** If that is not compelling, more content will not save it. Go/no-go gate.

### Pre-decided cut list

If the schedule slips, cut in this order — decided now, while calm:

1. Vehicle tier 3 (map ends at the middle ring)
2. Modules 4 and 5
3. Module tier 3
4. The signal thread (goal becomes pure self-sufficiency)

---

## 3. Core loop

```
   ASSIGN crew — modules at home, outposts on the map
        │
        ▼
   SYSTEMS produce, and occasionally FAIL
        │
        ▼
   DEPLOY a team — reveal map, harvest, salvage
        │
        ▼
   FIND deposits, wrecks, blueprints, hazards
        │
        ▼
   BUILD outposts · UPGRADE modules · UPGRADE VEHICLE
        │                                     │
        └──── farther range → more map ───────┘
```

### The allocation puzzle

The permanent tension. Every crew member is in exactly one place:

| Assignment | Gives | Costs |
|---|---|---|
| **Module** | power, life support, food, research, repairs | not available for anything else |
| **Outpost** | remote resource income | exposed, and far from help |
| **Deployment** | map, materials, blueprints, survivors | gone, and may not come back |
| **Security** | catches infiltrators; tells you *why* things failed | produces nothing at all |
| **Training** | a higher skill rating later | produces nothing at all now |

Assignment is **direct and physical** — drag a person into a module. No priority
matrices, no scheduling. Set it and it holds.

### Standing orders, not micromanagement — IMPLEMENTED

**You never puppet a colonist.** You tell them what they are *for*, and every sol the
autopilot works out what that means given the weather, the hour, the dose they have
taken, and which post is short-handed. The player sets a standing order and then leaves
it alone; they re-decide only when somebody's purpose changes.

Three layers, and they are deliberately different in kind:

| Layer | Granularity | Who decides |
|---|---|---|
| **Standing order** | per crew member | player sets it once; autopilot resolves it every sol |
| **Build queue** | per project, not per person | player queues the job; fabricators pull from it |
| **Deployment** | per expedition | player hand-picks the team — the only manual lever |

**The standing orders** (`StandingOrder`): `Operations` (take whatever post most needs a
hand — the default), `Maintenance`, `Fabrication`, `OutpostDuty`, `Training`, `Rest`, and
`Manual` (hands off, the player is driving).

#### THE AUTOPILOT IS A COWARD, ON PURPOSE

This is the load-bearing design decision, not an implementation detail. On `Cautious` and
`Standard` risk postures the autopilot **will not get anybody killed — and it will not
find anything either.** It will not walk into a dust storm, will not start outside work
with the light going, will not spend somebody's remaining lifetime dose.

So **every real gain in the game comes from a moment the player overrode it.** That is
what keeps THE GOVERNING RULE true: a death is always traceable to a decision somebody
made. It also makes the idle layer honest — you can close the app, come back, and find a
colony that is *alive and has not advanced*. It does not reward absence; it just does not
punish it.

#### Risk posture — one lever instead of eight decisions

`RiskPosture` is colony-wide, so "we are pushing this week" is a single action:

- **Cautious** — inside at the first hint. Nobody is outside at dusk or under a forecast.
- **Standard** — work through a forecast, come in before dark and before the storm lands.
- **Press** — stay out after dark when shelter is in reach, and work a *mild* storm.

No posture walks into a whiteout. Above 0.5 storm intensity everyone comes in regardless,
because there is no risk appetite that makes working blind sensible.

#### Rules that make the autopilot trustworthy

1. **An explicit posting is never quietly undone.** Any hand assignment — a module, an
   outpost, a deployment — flips that person to `Manual`. If the autopilot can reverse a
   player decision, the player stops making decisions.
2. **Air and power before anything that compounds.** `ModuleStaffingPriority` fills life
   support, then power, then food, then the infirmary, then comms — and leaves fuel,
   research and fabrication to starve. This is *why* autopilot survives but does not grow.
3. **Maintainers are always reserved** (`1 + crew/6`). Nobody would ever manually assign
   "stand around cleaning things", and no real crew would ever *not* do it.
4. **A refusal always says why.** `HeldBackReason` carries "dust storm", "radiation dose",
   "nightfall, no shelter in reach". An unexplained idle colonist reads as a bug; an
   explained one reads as judgement.
5. **Held-back crew still work indoors.** Refusing to go outside is not an excuse to do
   nothing.
6. **Specific orders outrank generalists for a post.** A fabricator will evict an
   `Operations` hand from the bench, because the generalist would have taken any post and
   the fabricator has exactly one that satisfies their order.
7. **`RecallAll()`** — everybody home in one action, for the moment a storm warning lands
   and you do not want to think about who is where.
8. **`AutopilotEnabled = false`** leaves full manual control available.

#### Three bugs this found that reading the code did not

Validated by running a colony for a full Martian year (668 sols) unattended. It died
twice first, and both causes were invisible in the source:

1. **Staffing read the wrong field** — `CrewCapacity` (habitat occupancy) instead of
   `CrewSlots` (job posts). Every module reported zero posts, so the autopilot sent all
   six crew to maintenance and nothing was ever operated.
2. **Nobody swept the arrays.** The first autopilot filled every module post and left
   zero maintainers. Dust silted the panels to the solar floor and every colony starved
   by about sol 100 *with full water tanks*. Hence rule 3.
3. **`TryRepair` was never called inside the tick.** It existed and worked, but only the
   diagnostic harness ever called it — from outside. So every unattended colony rotted:
   five modules down by sol 167 beside a full materials store and two idle technicians.
   Repairs now run in-tick, one per maintainer per sol, worst-first, until the materials
   run out — which is how an ore outpost stops being a nice-to-have and becomes life
   support.

**Balance finding, recorded because it is counter-intuitive:** break-even is death.
A colony producing exactly what it consumes drifts negative under dust and failures and
has no buffer to recover, dying around sol 113. And *adding greenhouses can kill you* —
their power draw cuts power satisfaction, which scales down what every module makes. Food
surplus is a power problem.

### The map is the game's length

A region map around the colony, mostly dark. Deployments reveal it.

| Found on the map | Yields |
|---|---|
| **Deposits** — ice, ore, rare metals | build an outpost, assign crew — **lifts a population or range cap** |
| **Wrecks and anomalies** | blueprints — capability, not quantity |
| **Hazards** | impassable, or dangerous to cross |
| **The classified site** | the long thread; resolves at the goal |

**Vehicle tier gates range**, and range is the pacing spine:

| Tier | Reach | Unlocks |
|---|---|---|
| EVA on foot | near colony | the first ring |
| Pressurised rover | medium | the middle region |
| Lander / hopper | long | distant terrain and the signal |

Every vehicle upgrade **visibly expands the world**. It is a range check to
implement and one of the most reliable pleasures in games.

### Discoveries — what is actually out there

Discoveries are **content on existing systems** — deployments reveal them,
blueprints unlock from them, outposts harvest them. No new system. This is the
governing rule working as intended: the map grows, the machinery does not.

**The design bar: a discovery changes how you PLAY, not a number.**

> ❌ *"Titanium deposit: +15% material yield"*
> ✅ *"Lava tube: build inside at half cost, no radiation shielding required"*

If a find can be expressed as a percentage, it is not a discovery — it is a
deposit. Both should exist, but the memorable ones change a decision.

#### Gated by vehicle range, so the map stays the pacing spine

| Ring | Vehicle | Finds |
|---|---|---|
| **Near** | EVA on foot | crashed supply lander · ice deposit · regolith sinter site · **dead solar rover** |
| **Middle** | pressurised rover | **lava tube** · **MMRTG salvage** · **Ingenuity** · abandoned outpost · rare metal vein |
| **Far** | lander / hopper | deep aquifer · **Kilopower unit** · the classified site · **the unexplained blueprint** |

#### World generation — terrain decides what is in it

The map is not a list of sites with distances. It is regions of Martian terrain,
generated in two passes, and **the order is the whole point**:

1. lay down **REGIONS** of terrain in rings around the colony
2. scatter sites **INSIDE** each region, weighted by what that terrain holds

| Terrain | Real name | Holds |
|---|---|---|
| Plain | *Planitia* | **wrecks** (the only terrain a lander survives), ore |
| Highland | *Terra* | ore, rare metals — ancient exposed rock |
| Volcanic | *Fossae* | **lava tubes**, basalt, anomalies |
| Canyon | *Chasma* | **rare metals** from strata cut kilometres deep |
| Impact basin | *Cavi* | **ice** in crater floors, rare metals in central peaks |
| Ice margin | *Mensae* | **ice**, dominant — debris-covered glaciers |

Every weighting is grounded: ice sits where MARSIS/SHARAD radar and Phoenix
actually found it, lava tubes exist only where lava flowed, canyon walls and
crater central peaks expose deep rock, and **wrecks cluster on low flat plains
because that is where hardware could land**.

Uniform random scatter would produce the same site counts and none of the
meaning. This way, *"the canyons have the rare metals"* becomes knowledge the
player accumulates — which is a kind of progression that costs nothing to build.

Regions carry real Martian naming convention — a proper name plus a descriptor:
**Acidalia Planitia**, **Tharsis Fossae**, **Utopia Cavi**. A region becomes
"known" as soon as anything in it is detected, so the map fills in as *places*
rather than scattered dots. Sites carry (x, y) coordinates, so a real map view
can be drawn.

A seed produces ~22 regions and ~69 sites across 6 rings, with yield climbing
from ~0.95 near the colony to ~2.5 at the edge.

#### The four that carry the game

- **Lava tube** — build underground at reduced cost, immune to impacts and
  radiation. *Changes where you build.*
- **Salvaged power** — an MMRTG first (a survival floor through dust storms),
  then a Kilopower fission unit (true independence). The concrete form of
  "engineer your way out of a constraint": a whole category of crisis solved
  because you went and found the answer. Both are real hardware — see Salvage
  below.
- **Abandoned outpost** — reclaim intact modules for free, plus logs explaining
  what happened to the people who built them.
- **The unexplained blueprint** — technology from the classified mission.
  Better than anything you can build, and **unrepairable with your materials**,
  because the supply chain that produced it no longer exists for you. Pays off
  the mystery thread (§2) without ever depicting anyone, and the repair
  constraint keeps it from being a flat upgrade.

#### Discoveries raise CAPS, not income

The sharpest form of the design bar above. A find should lift a ceiling, not add
a trickle:

> ❌ *"Ice mine: +10 water/min"*
> ✅ *"Ice mine: the colony was capped at 8 crew by water. Now it is not."*

**Growth is gated by discovered infrastructure, never by grinding.** Each major
find unlocks the next tier of colony size or reach, which makes exploration
mandatory rather than optional and paces the entire game without a single timer.

**The ice chain — why ice is the linchpin, and it is real chemistry:**

```
ice mine → water ─┬─→ life support + crops        (POPULATION cap)
                  │
                  └─→ electrolysis → H₂
                           ↓
                  + atmospheric CO₂ → Sabatier → CH₄ fuel
                           ↓
                     rover & lander range          (RANGE cap)
```

One discovery lifts two different ceilings. This is not invented — it is the
core of Zubrin's *Mars Direct* and the basis of real ISRU mission planning.
Subsurface water ice on Mars is confirmed (MARSIS/SHARAD radar, Phoenix,
mid-latitude debris-covered glaciers).

Ice caves and ice-bearing lava tubes are therefore the highest-value find in the
game, and the player should feel the colony stop being cramped the moment one
comes online.

#### Real Mars — you pick a place, and the geology follows

**Valles Marineris and the volcanoes are in, but not as scenery.** The obstacle
is scale: the map covers ~250 km, Valles Marineris is **4,000 km long**, and
Olympus Mons is 600 km across and some **1,600 km** from the canyon. No colony
reaches all of them, so scattering landmarks across one local map would be a lie.

Instead the player **chooses a real landing region** and the local terrain is
generated from its actual geology. Four starts, four genuinely different games —
replayability out of a data table rather than a system.

**NO SITE IS THE RIGHT ANSWER.** Each is a different bet, and each takes
something real:

| | **Hellas Planitia** | **Utopia Planitia** | **Melas Chasma** | **Pavonis flank** |
|---|---|---|---|---|
| Elevation | −7.2 km | −4.5 km | −3.0 km | **+6.5 km** |
| Descent risk | lowest | low | 17% | **48%** |
| Solar | 0.90 | **0.82** | **0.78** | **1.22** |
| Dust | **1.55** | 1.05 | 0.85 | **0.75** |
| Storms | **1.70** | 0.90 | 0.85 | **0.70** |
| Ore richness | 1.00 | **0.85** | **1.35** | 1.10 |
| Supply pods land | on your doorstep | on your doorstep | **+1 ring out** | **+2 rings out** |
| Surface pressure | **1155 Pa** *(highest on Mars)* | 700 Pa | 800 Pa | **300 Pa** |
| Crew dose rate | **lowest** | mid | mid | **highest** |
| Fuel production | **+26%** | +15% | +31% | **−51%** |
| Dust devils clean panels | rare | **often** | almost never | sometimes |
| Storm warning | +15% | normal | **−55%** | +25% |

**Hellas** — the safest landings on Mars and ice in the basin floor. *But a basin
collects what the whole hemisphere throws up, and the great storms start there.
Your panels will never be clean.*

**Utopia** — salvage everywhere, gentle landings, flat ground, pods almost on the
doorstep. *But the sun is low this far north and the minerals are buried under
kilometres of fill. Salvage carries you early, then stops.*

**Melas Chasma** — the richest rock on the planet, every seam paying a third more.
*But canyon walls shadow the panels, almost nothing is reachable by wheel, and
broken ground pushes Earth's pods a ring further out. You will live on the
hopper, and the hopper lives on fuel.*

**Pavonis flank** — the best sunlight on Mars, panels that stay clean, and lava
tubes: radiation shielding you do not have to build. *But there is no ice up here
at all, and so little air to brake against that landings are dangerous and pods
come down two rings out.*

#### The site-selection screen

The first real decision in the game, so it has to be legible **and honest**. A
comparison only means something if the costs are as visible as the advantages.

`SiteBriefing` lives in the **logic layer**, not the UI — it is pure derivation,
so the same briefing drives a Unity screen or a console table. It converts raw
multipliers into ratings, because nobody chooses a colony site by reading
`solarMultiplier: 0.82`:

```
  VALLES MARINERIS — MELAS CHASMA
  A canyon four thousand kilometres long and seven deep, with three billion
  years of stratigraphy cut open along its walls. Getting anywhere is the problem.
  horizon: the north wall, five kilometres of it, straight up

    Landing safety    ###.  manageable
    Sunlight          #...  poor
    Clean air         ####  clear
    Calm skies        ####  calm
    Ore richness      ####  exceptional
    Water nearby      ##..  scarce
    Fuel production   ####  plentiful
    Radiation cover   ####  sheltered
    Resupply          ##..  distant

    + The richest rock on the planet, cut open and waiting.
    - Walls shadow the panels, almost nothing is reachable by wheel, and broken
      ground pushes Earth's pods a ring further out.
```

**Ratings are always oriented for the player** — a full bar is always good news,
even where the underlying number runs the other way (dust, storms, radiation are
inverted).

Two tests keep the selection meaningful, and they are mirrors of each other:

- `EverySiteShowsARealWeakness` — if a site ever reads well on every line it has
  stopped being an option and become the right answer.
- `EverySiteIsBestAtSomething` — a site nobody would ever pick is as bad for the
  design as one everybody picks.

`dotnet run -- sites` prints the full comparison.

#### One number, three consequences: atmospheric pressure

Hellas sits 7 km below datum and has the **highest surface pressure on Mars** —
about 1155 Pa against a planetary average of 610, the one place liquid water is
briefly stable. Pavonis, 6.5 km up, sees roughly a third of that. That single
fact drives three separate mechanics:

1. **Air overhead is shielding.** Twice the atmospheric column is measurably less
   radiation reaching the ground, so **crew in Hellas age slower and crew on
   Tharsis burn through careers.** A serious hidden advantage for the dust trap.
2. **The Sabatier reactor needs CO₂**, and more pressure means more CO₂ per unit
   volume — less compression for the same methane. Fuel is cheap in the basin and
   **half price is not available up the mountain.**
3. **Aerobraking**, which is already the descent-risk number.

#### Two more, both real

**Dust devils clean your panels — for free.** Spirit and Opportunity both
received unexpected "cleaning events" from passing dust devils, extending those
missions by *years*. Utopia gets them often; the canyon almost never. Occasionally
your solar output simply recovers and nobody did anything.

**You cannot see the sky from the bottom of a canyon.** Melas gets roughly half
the storm warning everyone else does — and a warning you barely get is one you
may not act on in time. It turns the canyon's isolation into real tension.

A test enforces the balance: `NoSiteWinsOnEveryAxis` fails if any site is unbeaten
on solar, dust, storms and descent risk simultaneously — because then it stops
being a choice.

Elevation is not flavour — **low is good**, because more atmosphere overhead
means better aerobraking, which is exactly why real missions favour the northern
lowlands and Hellas.

Each site nudges its near rings toward its own character, because a colony sits
*in* a place; the exotic country lies further out.

#### Salvage: Mars is already littered with real hardware

The strongest expression of the accuracy constraint. Every item below **actually
exists on Mars**, which means the most evocative content in the game costs
research rather than invention — and lands hardest with exactly the audience
being courted.

| Find | Real basis | Gives you |
|---|---|---|
| **Ingenuity** (helicopter) | 72 flights, grounded Jan 2024 with rotor damage | Repair it → **aerial survey**: reveal map tiles with no crewed risk |
| **Dead solar rover** (Spirit, Opportunity) | ~180 kg, solar, ~5 cm/s | Salvage solar arrays, drive motors, and **science instruments** — permanently better surveying |
| **MMRTG** from a nuclear rover | Curiosity / Perseverance, ~110 W electrical, Pu-238 | A **storm-proof survival floor**: not enough to run the colony, but enough to hold critical life support through a blackout |
| **Kilopower fission unit** | NASA's real KRUSTY programme, 1–10 kW class | Genuine power independence — the late-game unlock |
| **Viking / Phoenix lander** | 1976 / 2008, solar, dust-killed | Older materials, and historical logs |

**The drone reveals; the rover reaches.** Aerial scouting and ground range are
deliberately *separate* progressions, so recovering Ingenuity is not a shortcut
to the vehicle tiers — it is a different capability.

**Rovers are salvaged, not driven.** At ~5 cm/s and unpressurised, none of them
is transport. What they carry is worth far more than what they are — and saying
so is *more* accurate, not less.

**The MMRTG being insufficient is the point.** It does not trivialise the power
economy; it guarantees survival through a dust storm. A better mechanic than
"solves power forever", and true to the hardware.

> **The free emotional beat:** finding **Opportunity**, which died in the 2018
> global dust storm, is a moment the target audience already has feelings about.
> That payload costs one log entry.

#### Logs are the cheapest depth available

Wrecks and abandoned sites carry **text logs** from earlier expeditions. Costs
nothing but writing, and does two jobs at once: world-building, and
**foreshadowing as a mechanic** — learning how the last colony died teaches the
player what to prepare for.

### Agriculture — food, and why it is also life support

**A greenhouse produces oxygen as well as food.** Plants consume CO₂ and emit
O₂, so the garden feeds directly into life support rather than running as a
parallel track. That link is what earns agriculture its place as a system.

| Fact | Design consequence |
|---|---|
| Mars receives **~43% of Earth's solar flux**, further cut by dust | Grow lights draw real power. **During a dust storm you choose between lighting the crops and heating the people.** |
| Atmosphere is **~95% CO₂** | The plants' main input is free and unlimited — a genuine Martian advantage |
| Regolith carries **perchlorates** (toxic) | Soil must be remediated before use, or go hydroponic. A real problem, so it makes good research content. |
| Low pressure, low light | Crop varieties must be bred for it — live science (NASA's Veggie programme) |

**Loop:** greenhouse consumes power + water → produces food + oxygen. Crop
research unlocks varieties with higher yield, lower light demand, or regolith
tolerance. Food shortfall degrades crew performance before it kills anyone.

**Resources go from 3 to 4:** Power · Life Support · **Food** · Materials.
Water stays folded into Life Support to hold the count down.

### Artifacts and research

Artifacts are found on deployments, carried home, and **researched in a Lab**
over time. Each yields a fragment of a larger story, and sometimes a capability.

The assemble-a-mystery-from-fragments structure is proven and beloved —
Subnautica's databoxes, *Outer Wilds*, *Return of the Obra Dinn*. It provides
long-term pull, and the pull is **curiosity**, which is already pillar 2.

**The Lab is deliberately small:** one module, a queue, crew assigned to it, time
passes. Not a tech tree. Research also serves crop improvement (see Agriculture)
and salvaged-hardware analysis, so one module covers three content streams.

> **Governing-rule note:** research is a **system**, not content, and it was cut
> once already during the simplification pass. Re-added deliberately on
> 2026-09-09, because artifacts without research are merely collectibles. Logged
> here so the decision stays visible.

#### DECIDED: something was here before

**Chosen 2026-09-09.** Artifacts are the remains of a vanished presence on Mars
— inscribed surfaces, worked objects, remains, and materials with properties we
cannot reproduce.

This is *not* scientifically plausible, and that is an accepted, deliberate
trade. The accuracy constraint in §1 therefore **narrows rather than
disappears**:

> **Rigorous engineering. One fenced speculative premise.**

Hard-SF audiences do not reject speculation — *The Expanse* is loved by exactly
that audience despite the protomolecule, because its orbital mechanics are
respected. What they punish is sloppy everyday engineering.

| Must stay rigorous | May be speculative |
|---|---|
| ISRU chemistry, power budgets, perchlorates, radiation dose, crop light demand, life-support balance, dust-storm behaviour, salvaged hardware | **The artifacts, and whatever left them.** One premise. Nothing else. |

Everything the player touches every session is honest. The mystery is fenced,
and the fence is never crossed twice.

#### Craft rules for the artifacts

1. **Never explain it.** No civilisation is depicted, no language fully
   translated, no remains assembled. Fragments only, forever. This is what the
   §2 "you never meet them" constraint is for.
2. **Strangeness beats familiarity.** Tablets-with-writing is a *familiar*
   mystery, which makes it feel smaller. Objects whose **purpose** cannot be
   determined are stranger than objects whose language cannot be read.
3. **Materials are the mechanical payoff.** An alloy that should not exist gives
   the unexplained blueprint (§3) a physical basis — buildable, superior, and
   unrepairable, because you cannot make more of the material.
4. **Ambiguity is preserved deliberately.** Some finds should stay arguable —
   concretion or bone, formation or inscription. Real Martian geology produces
   genuinely misleading structures, so the doubt is itself accurate.

### Espionage — the covert layer

**Added to v1 on 2026-09-09**, after being deferred five times. It earns its
place for one structural reason: **counter-espionage consumes crew**, which
makes it a new claimant on the allocation puzzle (pillar 1) rather than a system
sitting beside the game.

#### The Outer Space Treaty gray zone — why any of this is possible

Article IV forbids military bases, fortifications, weapons testing and
manoeuvres on celestial bodies — but **explicitly permits** "the use of military
personnel for scientific research or for any other peaceful purposes."
Historically most astronauts *have been* military officers.

> **Nobody on Mars is officially military. Almost everybody is.**

Four things fall out of that, and they resolve several open design threads at
once:

1. **Cover identities are mechanical, not flavour.** Every specialist holds a
   civilian job title — that is *why* they can move freely, and why blowing
   cover is catastrophic rather than merely inconvenient.
2. **Deniability is a resource.** Nothing can be done openly. Everything must
   look like an accident, because the moment it does not, two governments have
   to respond to an incident neither wants.
3. **THIS is why there is no combat** (superseded 2026-12-22, see "The rivals" in §1). Not a budget decision — a *setting*
   decision. Nobody can shoot anyone, because a shooting is an act of war
   between nations with far larger problems. The conflict stays covert because
   it must.
4. **There is no law.** No jail, no court, no extradition, no police.

**Use a fictional agency, not a real nation.** The Cold-War-in-space texture
survives entirely; real-nation villains date the game, read as propaganda, and
cost nothing to avoid.

#### The rival needs ~6 numbers, not a colony sim

This is what makes the layer affordable. The player never sees their base, so it
does not need to exist:

`progress toward self-sufficiency` · `security level` · `targetable assets`
(reactor, greenhouse, outposts) · `agent strength` · `aggression state` ·
`current need`

The **illusion** of a rival colony is cheap. Simulating one is not.

#### Agents are trained from crew

Not a separate roster — you convert existing crew, which makes the choice hurt:
your best technician becomes your infiltrator and stops fixing things.

| Specialist | Role |
|---|---|
| **Infiltrator** | sabotage, theft |
| **Analyst** | intel gathering abroad; counter-espionage at home |

**Rank 1–5**, earned from successful missions. Missions display **visible odds**
— your agent's rank against their security. A caught agent is captured or
killed: permanent loss of your most-invested people.

#### Missions, both directions

**You → them:** disable their reactor (slows their progress) · contaminate their
greenhouse · corrupt survey data so they claim a worthless site · steal a
blueprint · gather intel on their timeline

**Them → you:** a module fails "mysteriously" · crops contaminated · a
researched blueprint stolen · a crew member compromised and feeding them data

#### Security is protection AND knowledge

A generator fails. **Was it dust, or was it them?**

With Security staffed you find out. Without it you never know. That makes
Security *informational*, not merely defensive — and it quietly recovers a trace
of the information-uncertainty theme cut earlier in planning.

It also preserves the death rule (§3): sabotage rarely kills directly, it
destroys capability and spares. A death that follows traces back to *"I never
staffed Security"* — which is a decision.

#### Caught agents are shipped to Earth as prisoners — eventually

**Decided 2026-09-09.** And the key fact that makes it work:

> **Earth–Mars transfer windows open roughly every 26 months.**

So "sent back to Earth" does not mean *gone*. It means **held in your colony for
up to two years**, then a 6–9 month transit. A caught agent is not a decision
that resolves; it is an ongoing problem:

- They consume life support and food, and produce nothing
- They occupy a room you needed for something else
- They require a **guard** — another crew member off production, for months
- And they live among people who know exactly what they did

A single caught agent quietly taxes the colony for two years. That is the
allocation puzzle (pillar 1) approached from an entirely new direction, at the
cost of one crew flag and a consumption rule.

#### The inversion — when YOUR agent is caught

The strongest emotional hook in the design. Your 5-star infiltrator — the
technician you trained, forty hours invested — is now held in the rival colony.
**You can see it on your map.** And you know they ship to Earth at the next
window to face charges.

Do you mount an **extraction**, with terrible odds against a fully alerted
colony? Or leave them?

This gives agents stakes far beyond "lost on a failed roll."

#### Prisoner exchange

Both sides holding each other's people is pure Cold War, and it costs **one
transmission event**:

> *"We propose an exchange. Your specialist for ours. Next window."*

Accept and both sides recover their people while publicly admitting nothing.
Decline and yours goes to Earth. One yes/no decision, enormous flavour, and it
makes the rival read as a counterpart rather than a hazard.

#### Dual-purpose crew

A crew member has a stated role and possibly a real one. Some of yours may have
been placed by your own agency without telling you. **A hidden flag on a crew
record** — nearly free — and the roster becomes quietly paranoid with no new
system.

### Water: a closed loop, not a supply — VALIDATED IN CODE

**The single most important economic rule, and it came out of implementation.**

You cannot make water on Mars. Life-support modules do not *produce* water — they
**recycle** it. Real closed-loop systems (ISS ECLSS) recover ~93%; the rest is
lost to leaks, airlock cycling, and chemistry that consumes it.

So water is a **STOCK you hold**, not a flow you burn:

| Concept | Meaning |
|---|---|
| **Water footprint** | Water a module or person locks into circulation while it stands. A module does not drink water — it **claims** it. |
| **Recovery rate** | Fraction recycled each sol. Set by the best reclaimer standing. |
| **Loss per sol** | `footprint × (1 − recovery)`. Scales with what you have built. |
| **Water satisfaction** | `held ÷ footprint`. Below 0.5 the loop cannot be kept full and life support starts to fail. |

#### WATER GATES GROWTH, NOT SURVIVAL

The tuning target, and it took several passes to find. An early build made water a
hard ~110-sol timer that killed every colony regardless of play — it drowned out
every other system and read as a guillotine. The correct shape:

- The landed reserve lasts a **long** time at the starting footprint
- **Every module you build claims more water forever**, accelerating the leak
- So water does not punish you for existing; it punishes you for **expanding
  without securing a source**

That is a constraint you play against, rather than a timer you race.

#### Recovery is the best upgrade in the game

| Reclaimer | Recovery | Effect |
|---|---|---|
| none | 70% | bleeding out |
| Tier 1 | 92% | slow net drain the landed reserve absorbs |
| Tier 2 | 96% | **break-even with no ice at all** |

Going 92% → 96% *halves* the loss rate, which halves how much ice you must haul.
Worth more than any production increase in the game — the concrete form of
"engineer your way out of a constraint" (§3).

#### The death spiral, and why it is fair

Observed in the headless harness and now asserted by test:

```
materials exhausted → repairs stop → the reclaimer breaks and stays broken
   → recovery collapses 92% → 70% → the leak TRIPLES → life support fails
```

Every step is visible and every step is preventable. That satisfies the rule in
§3 that death must always trace to a decision.

#### Food is different: it IS consumed

You cannot recycle a calorie. Food produces a hard **carrying capacity** — add
crew beyond what the greenhouses feed and people starve until population matches
supply. Growth must be *fed before it is hired*.

### Automated plant vs. crewed work

**Not every module needs a human standing in it**, and pretending otherwise both
misrepresented the engineering and broke the economy.

| Automated (0 crew) | Needs hands |
|---|---|
| Solar arrays | Greenhouses — planting, harvesting |
| Water reclaimers | Workshop — fabrication |
| Sabatier reactors | Laboratory — research |

Chemical and physical processes run themselves. Biological and craft work does
not. That is the line, and it is a real one.

**Why it mattered:** an earlier build required a body in all seven starting
modules — nine crew slots against eight people — so the fuel plant was
permanently last in line and never ran. The colony stranded itself around sol 120
and died of what looked like a fuel shortage but was really a STAFFING shortage.
Automating the plant that should have been automated fixed the economy outright
and sharpened the choices that remain.

### Dust — the tax that grows with you

Mars's defining nuisance, and the reason two rovers are dead. Dust settles on the
arrays every sol and is cleared only by technicians, so **Maintenance has a second
job beyond repairs** and solar output becomes something you TEND rather than
install and forget.

Accumulation is **per array**, because cleaning is per-panel work:

| Solar farm | Accumulation | Technicians needed |
|---|---|---|
| 3 arrays | 0.024/sol | 1 holds it clean |
| 5 arrays | 0.040/sol | needs a 2nd |

Same shape as the water footprint, and the same lesson: **expansion is never
free.** Neglect craters output but never fully buries an array — there is a floor,
so inattention cripples a run rather than instantly ending it.

### Crew growth — you cannot make more people

On Mars, headcount is genuinely, physically scarce. Transfer windows open every
~26 months; a child takes ~18 years to become useful. So **the colony's real
growth is automation and efficiency, not headcount** — which is exactly the
progression spine already in §3, and it is what makes radiation dose and a death
land as hard as they do.

Three ways to gain people, and none of them are a faucet:

| Source | Cadence |
|---|---|
| **Found survivors** | occasional exploration reward |
| **Earth transit** | rare, scheduled, prepared-for |
| **Rival collapse** | late-game, one-off |

#### Habitats HOUSE; other modules EMPLOY

Two different numbers. A habitat employs nobody and houses six; a greenhouse is
the reverse. Housing is the hard ceiling — you cannot accept crew you have
nowhere to put.

#### You have to EARN the right to ask

Requesting crew is not a button, it is an achievement. Earth will not ship four
people to a colony that cannot sustain them, and specifically checks:

- **housing** — free bunks for everyone aboard
- **food surplus** — production already exceeding consumption, with room per head
- **water reserve** — 1.5× committed footprint, not living hand-to-mouth
- **safety record** — 60 sols without a death

That last one bites hardest, and it is the point: **a colony that has been losing
people does not get reinforcements.** A death now costs more than a headcount —
it costs your next shipment.

Denials return readable reasons, so the UI shows what to fix. *"Denied:
insufficient food surplus"* is a goal; a greyed-out button is a mystery.

#### Transit windows are compressed, and flagged

The real synodic cadence is **780 sols**. At that rate a 300-sol run sees zero
windows and the mechanic is invisible, so the game uses **220**. Time compression
is always permitted under the accuracy tiers (§1); wrong physics never is. The
real number stays in the code for the UI to cite.

### Supply drops — Earth's cheap, frequent help

Distinct from a transit window. A window is rare, carries people or bulk cargo,
and arrives **at** the colony. A drop is unmanned, comes every ~55 sols, and
**lands on the map** — because Mars landing ellipses are tens of kilometres wide,
so "near the base" means somewhere out there.

- Earth tells you where they aimed, so the pod arrives **already detected**
- It is **unsurveyed**, so collecting it still costs a real deployment: fuel,
  crew time, risk
- **The rival can take a pod you left sitting** — which makes the claim race
  personal. Not a site you lost; your supplies in someone else's cargo bay.

All of it rides on existing machinery — a map site, a deployment, a rival claim.
Content, not systems.

### Construction — machines build, crew supervise

**You do not build Mars by hand.** Eight people cannot erect habitats and
assemble solar farms in their spare time while also running a greenhouse, and no
serious mission study assumes they would. Construction is robotic: autonomous
rigs, sintered regolith, prefabricated sections landed and mated. Crew
*supervise*; they do not carry.

#### What can be built

| | |
|---|---|
| **New modules** | anything in the catalog — arrays, reclaimers, greenhouses, habitats, Sabatier reactors, workshops, laboratories |
| **Upgrades** | rebuild an existing module to a higher tier, in place |
| **Outposts** | ice and ore mines, at any **surveyed** deposit |

#### How long, and what it costs

The **Workshop is the build engine** — it fabricates 6.0 units per sol fully
staffed. Without one the colony can repair but **never grow**; nothing erects
itself.

| Module | Materials | Work | Sols | Power while running |
|---|---|---|---|---|
| Solar Array T1 | 30 | 24 | **4** | — |
| Water Reclaimer T1 | 35 | 28 | **5** | 7 |
| Workshop T1 | 35 | 28 | **5** | 4 |
| Hydroponics Bay T1 | 40 | 32 | **6** | 9 |
| Habitat Ring T1 | 45 | 36 | **6** | 3 |
| Sabatier Reactor T1 | 55 | 44 | **8** | 12 |
| Laboratory T1 | 60 | 48 | **8** | 6 |
| Solar Array II T2 | 70 | 56 | **10** | — |
| Water Reclaimer II T2 | 80 | 64 | **11** | 10 |
| Agricultural Dome T2 | 95 | 76 | **13** | 14 |

#### How resources are allocated

- **Materials are spent UP FRONT**, in full, the moment you queue it. The rigs
  need the stock before they start.
- **Materials are the only build cost** — and the colony cannot make them (§3),
  which is what keeps exploration mandatory.
- **Construction draws POWER while it runs** — 1.6 per unit of fabrication, so a
  running workshop pulls ~9.6 kW. **Building competes with life support**, which
  means you cannot expand through a dust storm without browning out the colony.
- **An upgrade costs only the difference** in materials. You are rebuilding it,
  not buying a second one.

#### The queue is a queue

Fabrication goes entirely to the **first** project, not spread across all of them.
Two queued builds finish one after the other, not both at half speed.

#### Upgrading takes the module OFFLINE

The sharp part. You are taking it apart, so it produces nothing until the work is
done — **upgrading your only water reclaimer means eleven sols without one.**
*When* is as hard a decision as *whether*.

Crew assignments survive an upgrade. It is the same room, rebuilt.

#### Build rate is fabrication capacity, NOT headcount

Adding ten idle colonists changes nothing. Adding a **workshop** doubles your
build rate. An unstaffed workshop still builds, just slower — the machines are
the ones doing the work.

#### ⚠ NOT BUILT: the construction animation

No visual exists yet. What it should be, when the map view lands:

- A **build site** marker appears the moment the project is queued — the pad is
  cleared before anything rises.
- The structure **assembles in stages** tied to `Progress`, not a generic
  progress bar: foundation → frame → shell → pressurised. The player reads
  completion from the *silhouette*.
- **Rig activity** — a small autonomous vehicle working the site, and dust kicked
  up around it, since that is what actually happens.
- On completion: a **pressurisation puff** and the module's lights come on.
- **If power browns out, the rigs visibly stop.** The animation should show the
  colony's constraint rather than hiding it.

The data is already exposed: `ConstructionProject.Progress`, `SolsRemainingAt`,
`Kind`, and `TickReport.ConstructionCompleted`.

### The prologue — MAKE CONTACT

**You land cut off.** Nobody on Earth knows the landing was survived, so nothing
is coming, because nobody knows to send it. The first act of the game has one
goal: get a signal home.

Four objectives, and they are ordered by **dependency, not difficulty**:

| | Objective | Why it comes here |
|---|---|---|
| 1 | **Raise the array** | Nothing else runs without it. |
| 2 | **Close the water loop** | Every drop you brought is every drop you have. The reclaimer does not make water — it stops you losing it. |
| 3 | **Get something growing** | Rations are finite. And somebody has to be *in* the bay. |
| 4 | **Find high ground** | The antenna cannot go next to the hab. It needs elevation and clear sky, so somebody has to walk out and survey a ridge. |
| 5 | **Get a signal home** | It needs the other four before you can spare the power and the hands. |

**Nobody is told this order.** It is simply the only one that works — which makes
it a tutorial that never announces itself.

#### The blackout is mechanically real

Not narrative dressing. While dark: **no supply pods, no crew requests, no help of
any kind.** You cannot even *ask* — `EvaluateCrewRequest` blocks with "no contact
with Earth". Whatever came down with you is all there is.

Contact flips everything at once: pods begin arriving, transit windows open, and
the colony stops being an expedition and becomes a settlement. `ContactEstablished`
fires on that sol — the single biggest beat in the opening.

#### Objectives are PREDICATES, not flags

The game never remembers that you did something; it looks at whether the lights
are on. **A generator that fails un-completes the power objective**, which is
correct: it was never "build a generator", it was "have power".

#### You cannot put the antenna next to the hab

**Objective four is the first one that requires leaving.** A dish needs elevation
and an unobstructed horizon, so a transmission site has to be found and surveyed
before one can be built — and how hard that is depends entirely on where you
landed:

- **Northern plains** — a ridge is on the horizon, ring 1. A walk.
- **Canyon floor** — the nearest rim is ring 2 or 3. You have to climb out, which
  is the same isolation that already costs Melas half its storm warning.

High ground is **visible from the start** (you can see a ridge), but visible is
not surveyed. Somebody still has to go.

#### Two things are already out there when you land

**Pre-deployed cargo.** This is how Mars missions are actually planned — cargo
goes on an *earlier* transfer window, often years ahead, so the consumables are
on the ground before people are. Mars Direct and NASA's reference architecture
both work this way, and *The Martian*'s ascent vehicle was landed years early for
the same reason.

Three cargo landers sit within ring 2, **already detected** because mission
control gave you the coordinates. But landing is hard: each one's condition
varies, and a lander that came down badly is still worth walking to — it is just
worth less. **They are the prologue's reason to go outside while still cut off.**

#### The runway — a buffer you can watch draining

What you landed with is a *buffer*, and a buffer only means something if the
player can see the bottom of it. `SolsOfFoodRemaining` and `SolsOfWaterRemaining`
report the actual runway at the current headcount.

**"Rations: 34 sols" is a countdown you can act on. A food bar is decoration.**

Once production covers consumption the number goes to infinity and the clock
simply stops — which is what finishing an objective should feel like.

#### What you land with

An **Inflatable Shelter** — canvas over a frame, pressurised, and thin enough that
the radiation comes straight through. Real mission plans and *The Martian*'s Hab
both start here, because you cannot land a building.

It houses four instead of six, tears roughly three times as often, and shields
almost nothing. It is shelter, not a home — and the first thing worth replacing.
Being habitat **tier 1**, it upgrades in place into a rigid regolith-shielded
Habitat Ring, which is the colony's first real "we live here now" moment.

### Colonising — a base runs, a NETWORK spreads

Seven module types in one cluster is running a base. Colonising means **reaching
outward**, and the mechanic for that is installations that extend what you can do.

#### Twelve modules now, doing different jobs

| Production | Reach & survivability |
|---|---|
| Solar Array · Water Reclaimer · Hydroponics · Sabatier Reactor | **Comms Array** — sets how far a sweep can see |
| Habitat · Workshop · Laboratory | **Vehicle Bay** — required to operate anything above EVA |
| | **Infirmary** — injuries heal faster; a medical emergency becomes survivable |
| | **Shielded Quarters** — cuts the dose crew take inside, buying back *careers* |
| | **Storage Depot** — unglamorous, and what stops a good haul being thrown away |

#### Five kinds of remote installation — and some CHAIN

| | Role | Links? |
|---|---|---|
| **Ice Mine / Ore Mine** | extraction | self-contained |
| **Fuel Depot** | **+2 rings of reach** | **must be supplied** |
| **Relay Station** | **+2 rings of detection** | **must be supplied** |
| **Waystation** | shelter during a solar event | self-contained |

**THE COLONISATION MECHANIC:** a fuel depot at ring 3 means a rover no longer has
to carry a round trip's worth of methane — it tops up out there. **Reach stops
being a property of the vehicle and becomes a property of the network you have
built.** That is the difference between running a base and settling a region.

**Some things chain and some do not.** A mine is self-contained: it digs, crew
live there, a rover collects. A depot or a relay is a *link* — and a link in a
broken chain is worth nothing, which makes *where* you place it a real decision
rather than a formality. `IsLinked` walks the network outward: anything a linked
installation can reach is itself linked.

#### Inspiration: *The Martian*

Weir's book was read for ideas and the striking finding was how much the sim had
already arrived at independently — solar dust cleaning, RTG salvage, Sabatier
fuel manufacture, closed-loop water recovery, salvaging dead hardware
(Pathfinder is our "wrecks on plains"), growing food in remediated regolith,
dust storms.

The genuinely new lesson: **Watney's 3,200 km drive is not a driving problem, it
is a supply-caching problem.** He strips solar panels, mounts an RTG for heat,
tows a second rover, and plans around recharge stops. That is exactly the depot
network above, and it says the network should eventually support multi-sol
journeys rather than only round trips.

Two more worth stealing, not yet built:
- **Comms latency** — 4 to 24 minutes each way. You cannot get an immediate
  answer from Earth, which would give the transit-request system real texture.
- **Improvisation** — almost every problem in the book is solved by misusing
  something. Jury-rigged repairs that work but carry a permanent penalty would
  fit the failure model well.

### Night — the second clock

Mars swings roughly **100°C between noon and midnight**, because the air is far
too thin to hold heat. Being caught out is not atmosphere; it is batteries
draining into suit heaters and hands that stop working.

So a deployment runs **two clocks**, and they pull against each other:

| | |
|---|---|
| **Oxygen** | how much you can DO |
| **Daylight** | how long you can STAY |

**The cautious option costs TIME.** Traversing the rim is safer and slower than
descending the slope. So playing it safe all day is its own way of getting caught
out after dark — which is what makes two clocks better than one.

#### After dark, everything is harder

- **Odds drop by 22 points.** Cold stiffens hands.
- **Heaters eat your air** — the packs keeping people warm are the packs keeping
  them breathing.
- **30% chance of a cold injury per action**, whether the task went well or not.

Nightfall is not a threat that *arrives*. It is a **consequence of how you spent
the day**, which is why sites at ring 3 and beyond carry a nightfall encounter —
and it always offers a way home, per the rule that threats must be counterable by
preparation.

#### Anywhere with people in it is somewhere to sleep

A **mine has crew quarters**, so of course a passing team can use them. Any manned
installation within reach removes the cold penalty entirely — night becomes an
inconvenience rather than a crisis.

| Shelters a team | Does not |
|---|---|
| Ice Mine, Ore Mine, Fuel Depot — people live there | **Relay Station** — an antenna on a hill |
| Waystation — purpose-built, for ground where nothing else stands | |

**This is what stops the far map being a series of round trips.** Without shelter
out there, every expedition is a commute: drive out, work, drive home before dark.
With a network of manned installations, a team can work *outward* for sols,
stopping where there is warmth. That is the difference between exploring a region
and commuting to it — and it means every mine you build quietly extends how far
you can operate, not just what you extract.

The waystation keeps its niche: it is the one you place where there is nothing
worth mining but you still need somewhere warm.

### Shelter is a scale, not a switch — IMPLEMENTED

A pressurised rover is a heated box you can shut the door on, so **it shelters.** But
making it *full* shelter would have deleted the night clock: from the first vehicle
upgrade onward, darkness would stop mattering, and darkness is half of the two-clock
press-your-luck loop. So shelter is a three-step scale (`ShelterQuality`):

| Quality | What it is | Cold penalty | Air cost | Cold-injury chance |
|---|---|---|---|---|
| `None` | suits on a cold plain | 0.22 | 6.0 | 30% per action |
| `Vehicle` | pressurised rover or hopper | 0.08 | 2.5 | 9% per action |
| `Installation` | any **manned** outpost | 0 | 0 | 0 |

The rover is real shelter and **it is not enough** — you are working shifts out of a
cramped airlock and the heat is coming out of the same reserves that have to get you home.
`WorkedAfterDark` still fires in the cabin, so the player keeps feeling the second clock;
only a manned installation makes after-dark simply *indoors*.

EVA suits are not pressurised in this sense: the suit **is** the thing failing to keep you
warm. This is also what makes the rover upgrade feel like a real capability jump rather
than a range number, and it preserves the reason to build waystations — they do something
the rover cannot.

### On cannibalism

Asked and declined, on **mechanical** grounds rather than squeamish ones. It is a
real survival phenomenon with real precedent — but a human body is roughly 40 kg
of usable mass, which is about **five sols of food for a crew of eight** against
a 220-sol transit window. It would be a button that barely moves a number, which
is worse design than not having it. It also fights a register built around
competent professionals doing engineering, and would raise the store rating in an
already narrow market.

**The version that fits:** closed-loop recovery. Real life support reclaims water
from everything, and organics go back into the growing medium — Watney fertilises
his potatoes with the crew's waste. So when someone dies, the colony reclaims
their water. Same weight, in the register the game already speaks:

> *Bren Haddad. 340 sols. The reclaimer will recover about forty litres.*

**Built.** A death now reports what the loop recovered, stated plainly and without
ceremony — because that is how the people living there would record it, and
because a closed loop that made an exception would not be closed. It is not
macabre; it is the same recovery that runs on every drop of sweat and condensate
in the colony.

The genuine moral weight already lives in the **bulkhead** decision and in
**triage** — both choices made under pressure, both in keeping.

### Injuries — out of commission, and the Infirmary earns its keep — IMPLEMENTED

An injury is **time**, and time is the one thing the colony cannot manufacture. There is
no replacing a person: the next ship may be two hundred sols out. So an injured colonist
keeps eating, keeps breathing, and does no work.

**Sources.** A failed deployment encounter (6 sols), a lost deployment (12 sols), cold
after dark without proper shelter, and — new — **being caught outside when a dust storm
lands.** Crew posted to an outpost during a storm risk injury scaled by storm intensity.
Crucially the autopilot *recalls* them, so this only happens when the player overrode it
to keep the mine running through the weather. Same governing rule: a decision, not a dice
roll.

**Recovery** is `HealingRate` sols per sol, and fractional progress is carried so the rate
genuinely matters rather than rounding away:

| Situation | Rate | Effect on a 10-sol injury |
|---|---|---|
| Bed rest in a habitat | 1.0 | 10 sols |
| Infirmary, unattended | 1.6 | ~6 sols |
| Infirmary, staffed | 2.2 | ~5 sols |

**This is the Infirmary's whole job — and for a while it did nothing at all.** It was in
the module catalog with a description claiming it halved recovery, and that claim was
simply untrue. It is true now.

**Untreated severe injuries leave something behind.** With no infirmary, an injury of 8+
sols has a 4%/sol chance of permanent damage: a skill point, gone for good. Deliberately
**not fatal** — the colony does not lose a person, it loses some of what that person could
do. Given that crew are irreplaceable, a degraded specialist is a real loss without being
a death spiral. Treatment is what prevents it, which gives the Infirmary a second job:
insurance against permanence, not just speed.

### Entropy: acute, never chronic

Systems run fine, then **fail**. A scrubber dies at 0300 and it is a crisis you
respond to. There are **no decay bars to top up** — fifty small maintenance taps
is a chore; one dramatic breakdown is a game.

Life Support is the sharpest resource precisely because running out is immediate
and lethal, not a slow squeeze.

### Progression is buying back your attention

The reason entropy never becomes a treadmill:

| Stage | Maintenance burden |
|---|---|
| Early | manual repairs; tight and stressful |
| Mid | a maintenance crew handles routine work |
| Late | better tiers and alloys; failures are rare |

Module tiers improve **output** and **reliability** together. A small number of
late blueprints deliver **efficiency** instead — closed-loop water recovery
removes a dependency outright. Engineering your way out of a constraint is the
game's central satisfaction.

### Deployments

**The colony cannot make its own materials.** Modules produce power and life
support; alloys, components and blueprints only come from outside. That is why
anyone ever leaves.

A deployment is a **short sequence of decisions, not a timer**:

> *The rille is deeper than the survey showed. Descend — Okonkwo's suit is at
> 40%. Or map the rim and come back better equipped.*

Resolves in a minute of real play. **This is deliberate**: the single biggest
complaint about Fallout Shelter's expeditions is real-time waiting with zero
agency ("they take hoursssss"). Tension lives in the choosing, never in elapsed
time. Suit oxygen is the pressure — a countdown that *creates decisions*.

### Real-time, and what it implies

The colony economy runs in **real time** and continues while the app is closed.
Two rules fall out of that, and both exist to avoid documented failure modes in
the reference game.

**1. Deployments resolve immediately — never on a clock.**
You launch, you play the three decisions right then, you get the result. The
real-time layer covers the **colony economy only**, never exploration. Putting
deployments on a real-time timer would rebuild the single most-complained-about
thing in Fallout Shelter ("they take hoursssss", "very slow… when you're waiting
it's very boring").

**2. Offline is SAFE MODE.**
Production continues while away, but **crises queue rather than resolve against
you.** A scrubber failing at 0300 must never kill crew while the player is
asleep — that punishes people for having a life. Returning should always feel
like *"here is what needs me"*, never *"here is what I lost."*

### Crew loss — career-ending before life-ending

**Decided 2026-09-09.** The primary mechanic is gradual, not fatal.

Every crew member carries a **cumulative radiation dose** (~0.7 mSv/day on the
surface). It does not kill them — it **retires** them: reduced performance, then
EVA-restricted, then medically grounded. They still live in the colony, still
eat, still work inside. But the explorer you invested forty hours in can never
go outside again.

A real loss without cruelty. It mirrors how actual astronaut career dose limits
work, and it forces crew rotation — which is what makes training and colony
growth matter.

#### THE RULE: death must always be traceable to a decision

Random unpreventable death is the exact failure players name in the reference
game ("radscorpions and random one-hit enemies"). Every fatality must be
something the player could have avoided.

| | Cause | Feel |
|---|---|---|
| **Chronic** | radiation dose · perchlorate and dust exposure · malnutrition | gradual capability loss; forces rotation |
| **Acute, preventable** | **solar particle event** · suit breach · stranding · decompression | you had warning and made a call |
| **Acute, your choice** | sealing a bulkhead | the centrepiece decision |
| **Never** | random unpreventable death | forbidden |

#### Solar particle events

The best acute threat available, because it is real *and* preventable. Mars has
no magnetosphere, so a major flare or CME delivers a dangerous dose within
hours — but **light arrives before the particles**, giving roughly thirty
minutes to a few hours of warning.

Alarm sounds → everyone outside must reach shelter (base, lava tube, or a
shielded rover) → whoever does not make it takes a heavy dose. The outcome is
determined by how far the player chose to send them.

#### Two supporting mechanics

- **Rescue missions.** A team stranded by vehicle failure, storm or injury can
  be rescued, at the cost of resources and risk to more crew. Reuses the
  deployment system, and makes loss *earned* — you tried and failed, rather than
  watching a number reach zero.
- **A memorial.** The names of the dead, somewhere in the base. Costs almost
  nothing and is the entire payoff for pillar 3.

#### Medical emergencies

No hospital, no evacuation. Appendicitis is potentially fatal on Mars and is a
genuine mission-planning concern. Gives the Infirmary a reason to exist and
makes a doctor among the crew genuinely precious.

### What makes it addictive — the compulsion loop

Design intent, stated explicitly so features can be judged against it.

```
   open the app  →  SOMETHING HAPPENED while you were away
        ↓
   a decision you can make in 30 seconds
        ↓
   VISIBLE progress — a bar moved, a tile cleared, a cap rose
        ↓
   a NEXT goal already visible before you close
```

Five properties every feature should serve:

1. **Something always happened.** Returning must never show a static screen. A
   failure, a deployment home, a probe result, a shortage forming.
2. **Slow visible decline beats sudden death.** The water curve drains for ~80
   sols before it is critical. Watching a number you understand fall toward a
   line you can see is *tension*; dying without warning is merely unfair.
3. **The next goal is always visible.** A greyed-out module, an unexplored tile,
   a cap you are pressing against. Never a screen with nothing to want.
4. **Variable reward.** Deployments return materials — or a blueprint, a
   survivor, a wreck, a signal. The unpredictability is the pull.
5. **Progress is spatial, not numerical.** Fog clearing and new structures read
   as progress in a way a rising number never does.

**Anti-goals**, equally explicit: no energy timers gating play, no daily-login
mechanics, no punishing the player for being away, no waiting as a substitute
for difficulty. The Fallout Shelter reviews we pulled name waiting as the single
most common complaint ("they take hoursssss") — the tension must always live in
the *choosing*.

### Threats are environmental

No hostile faction. The environment is the antagonist: **hull breach, radiation
storm, micrometeorite impact, thermal failure, cascade.**

The centrepiece decision:

> A breach is spreading through the east wing. Seal the bulkhead and the core
> holds. There are nine people on the wrong side.

Threats must be **counterable by preparation, never random punishment** — the
specific failure mode players report in the reference game ("random one-hit
enemies").

### The goal, and why the game does not stop

**Build and launch an interplanetary probe.** That is the climax, and it takes
most of the map and most of the tech to reach.

Then the colony keeps running. The probe sends back reports on worlds you will
never visit — ongoing content, and the hook for whatever comes next.

This is the Civilization/Stardew shape: **you win, and you keep playing.** It
gives the player something to pull toward without the "finished it, deleting it"
cliff — and it structurally avoids Fallout Shelter's absorbing state, where a
maxed colony has nothing left to do.

---

### The map screen — IN PROGRESS

The map is the biggest gap between "the simulation works" and "there is a game on
screen". First cut is built and renders; what follows is what it does and what is
still wrong with it.

#### Layering — the rules are not in the renderer

| Layer | File | Rule |
|---|---|---|
| Pure presenter | `Logic/Presentation/MapPresenter.cs` | decides what may be seen, where it sits, whether it can be reached and why not |
| Marker DTO | `Logic/Presentation/MapMarker.cs` | already-resolved: label, normalised position, state, reachability |
| Unity view | `Assets/Scripts/UI/MapView.cs` | places rectangles and colours them, decides nothing |
| Text view | `sim/Shelter.Sim.Diag/PlayerMapRender.cs` | the same presenter rendered as ASCII |

**Fog of war is a RULE, so it does not live in rendering code.** Hidden sites are not
returned at all — not returned-and-flagged-invisible, which would leave the whole map one
view bug away from leaking. Two renderers consume the same presenter, which is what proves
it is the single source of truth.

#### Decisions the screen encodes

- **Unsurveyed contacts do not advertise themselves** — no name, no kind, no yield. But
  they do get a stable call-sign ("Contact 14"), because ten rows reading "Unsurveyed
  contact" cannot be chosen between.
- **Except what Earth told you.** Cargo landers and supply drops keep their names, and so
  does high ground — you can see a ridge from where you stand. Redacting these broke the
  prologue outright: you could not tell a cargo lander from a random ping, nor pick a
  ridge for the comms mast, which is objective one.
- **Two reach circles, and they are different numbers** — the vehicle's own range, and how
  far the depot network extends it. A player who cannot see both cannot understand why a
  depot suddenly opened up the map.
- **Unreachable is shown by size AND brightness.** Colour alone excludes colour-blind
  players. A flight-only site one ring out otherwise reads as nearer than a drivable site
  three rings out — the single worst misread a map of this shape can produce.
- **The map never rescales as you explore.** Normalising against the outermost RING, not
  the furthest known site, so distances stay learnable instead of zooming on every sweep.
- **The near ground is spread** (`RadialSpread = 0.6`). A literal plot puts ring 1 a sixth
  of the way out and collapses the first two rings into an untappable knot around the
  colony — the sites the player touches most. Bearing and ring order are preserved exactly;
  only spacing changes, and the guide circles run through the same transform so a marker
  always sits on its own ring.
- **Tap targets are bigger than the art** — an invisible platform-minimum button per
  marker, not the glyph's own bounds.

#### What rendering it caught that reading it did not

Following WRITE → RENDER → LOOK → FIX, `Shelter/Capture Map Screen` renders the screen
headlessly to a PNG. Four defects, none visible in the source:

1. **A completely blank image.** Unity runs neither `Awake` nor `Start` in edit mode, so
   nothing was ever built — and a `ScreenSpaceOverlay` canvas is invisible to cameras
   anyway. Both now have explicit `Initialise` paths.
2. **The map drew at a fifth of its size**, because a root canvas has no meaningful rect
   until Unity has laid it out and the view measured itself too early.
3. **Every marker was a grey box.** A uGUI `Image` with no sprite draws a hard rectangle;
   the circle is now generated at runtime.
4. **Text at a third of its intended size** — the view was written in pixels while the
   canvas works in a 1080x1920 reference resolution.

#### The marker-collision defect — FIXED, and it was not what it looked like

Reported as map-generation clustering. It was not. `Redraw()` used `Destroy()`, which is
DEFERRED to the end of the frame — and in the editor, or a headless capture, that frame
never arrives. **Every redraw was being rendered on top of every earlier one**, so the
pre-layout pass (a tiny map drawn before the canvas had a rect) sat piled on the colony
underneath the correct map. It read convincingly as clustering. `DestroyImmediate` outside
play mode fixed it.

Three real presentation improvements came out of chasing it, all in the pure presenter:

- **Markers are laid out from EVERY site, then filtered to the known ones.** De-overlap
  depends on which markers share a ring, so laying out the visible subset moved a marker
  every time a sweep revealed a neighbour. A site's screen position is now fixed for the
  whole game. The gaps in the map are the things you have not found.
- **De-overlap along the ring.** Ring is preserved exactly and bearing ORDER is preserved
  exactly; only exact bearing moves, and only as far as it must.
- **Rings are spaced evenly, and a marker's radius comes from its ring, not its literal
  distance.** A true-to-scale plot put ring 1 a sixth of the way out and made the first
  rings an untappable knot; a power-law spread fixed that end and squeezed the outer rings
  until adjacent ones sat 0.103 apart against a 0.115-wide marker. Even spacing gives every
  gap the same comfortable width, and discards the generator's radial jitter — which was
  rendering as ragged banding, precision the map does not have. Ring 1 also starts at 0.25
  rather than at 1/outermost, so it stands clear of the colony mark. What is given up is
  literal distance, which ring NUMBER already carries and which is what fuel and reach are
  computed from anyway. A radar plot and a transit map both do this.

#### Designing the map — THE GROUND CAME FIRST

The map screen worked and still looked like a debug view, because it was drawing about half
of what the simulation knows. **The map had no ground.** `MapPresenter` never mentioned
regions at all, so a map that owns named terrain areas — "Cerberus Fossae", crater fields,
canyon floor — rendered as icons floating in black.

That is not decoration. **Canyon floor is flight-only**, and a rover sent there is refused;
it is what nearly made Valles Marineris look unplayable. A map that cannot show why
somewhere is unreachable is asking the player to memorise it.

So the first design step was data, not art: `MapTerrainPatch`, carrying a region's name,
terrain, position, spread, how many of its sites you have found, and whether a rover can
enter it at all. Two rules it inherits from the marker layer:

- **Ground is only named where something has been found.** Undiscovered regions are absent,
  not drawn as blank patches labelled "unknown" — the gaps ARE the fog.
- **A patch is centred on ITS OWN MARKERS**, not on the region's true coordinates. Sites are
  laid out by ring and then de-overlapped, so a patch drawn where the region really is
  would not contain its own sites, and its label would point at empty ground.

Flight-only ground is marked in every visual direction, unconditionally. It is the one
thing terrain says that changes what the player can do.

#### Three directions, rendered rather than argued about

`Shelter/Capture Map Screen` now renders every direction from ONE colony state, so the
comparison cannot be rigged by one of them quietly showing more.

| Direction | The claim it makes | How it reads |
|---|---|---|
| **Survey chart** | "this is a chart somebody made" — ground as plates with drawn edges, terrain named in small caps, engraved rings | strongest sense of place, muddiest — overlapping translucent plates blur together |
| **Instrument glass** | "this is a live readout, not a document" — no edges, ground is a glow beneath, markers are precise pips | cleanest marker read, but the ground nearly vanishes and takes the terrain information with it |
| **Printed relief** | "this was printed, carried and marked up by hand" — stippled ground, denser where better surveyed | best balance; the map visibly records HOW MUCH you know, not only what |

**DECIDED: Printed Relief.** It is the only direction that makes the map record how much
you KNOW rather than only what you found — stipple density rises with how much of a region
has been surveyed — and it keeps the markers the brightest thing on screen, which the
survey chart could not and the instrument glass achieved only by throwing the terrain away.

**Captions, fixed.** Names collided in all three directions. Three cartographic rules now
govern them, all in the pure presenter and all tested:

- **A chart names fewer things than it shows.** One known site is a contact, not a place
  worth captioning; the name is still on the detail panel when it is tapped. Captioning
  everything produced a wall of names denser than the map beneath it.
- **Markers are obstacles.** A name under a contact is unreadable AND hides the thing the
  player is trying to tap, so a caption that cannot find clear ground is dropped.
- **A caption's footprint depends on the caption.** One fixed width meant "TYRRHENA
  PLANITIA" was checked as though it were as narrow as "HELLAS CAVI", so the long names
  kept landing on markers regardless. Width now scales with character count.

Best-known ground is named first, which also keeps names stable as the map fills in instead
of a caption hopping to a different patch after every sweep.

#### The map is RENDERED now, not drawn

It was stippled dots and dotted rings on a near-black panel — a diagram of a place rather
than the place. Every other screen in the game is made of rendered surfaces under real
light, and the map was the one still built from UI primitives. It showed.

`art/blender/heightfield.py` generates a Mars surface as an actual heightfield, and
`build_plates.py` shades it from a low sun. One plate per landing site, so the ground under
the markers differs the way the sites themselves do: Hellas is a battered impact basin,
Valles is cut by rifts, Tharsis is smooth volcanic flank, Utopia is dusty northern plain.

**Pure Python, not Blender.** A top-down shaded heightfield is exactly what a
normal-and-light dot product produces directly; going through Blender meant a displaced
mesh and a Cycles render taking minutes per plate for a picture the same maths makes in
under a second, with less control. Blender still builds everything made of real geometry;
a lit heightmap is not that.

Four things it took to stop the plates looking wrong, each caught by rendering one:

1. **Blender's procedural textures made tree bark.** A Voronoi displacement makes CELLS,
   and Mars is not cellular. What Mars has is smooth dusty plain punctuated by circular
   craters with raised rims — which no stock noise node produces. Hence drawing the
   heightfield directly.
2. **Craters were quieter than the background.** The fractal base had more amplitude than
   the craters did, so each one rendered as a soft smudge inside a larger swell. The
   background is now a third of its old strength, and craters are a fifth of their
   diameter deep, which is roughly true of real impacts.
3. **A hard albedo branch posterised the whole plate** into two tones and buried the
   craters in speckle. The ramp interpolates continuously through four stops now, and is
   weighted toward the bright end — Mars is a dusty planet, and most of its surface sits at
   the bright end of its own narrow range.
4. **Canyons drew like marker pen** at full albedo strength. A rift reads through its
   SHADOW, not through being painted dark.

**Then it still did not look like Mars**, and the reason was the noise. Plain fractal
noise produces rolling blobs; every reference image shows the opposite — sharp crested
ridgelines and escarpments standing over long quiet plains. Four changes fixed it:

- **Ridged multifractal for the highlands.** Folding each octave about zero turns smooth
  maxima into CRESTS, and weighting each octave by the one above concentrates detail on the
  ridges while leaving valleys smooth. That is how a real landscape is organised.
- **Two kinds of ground on one plate.** Ridged highland and fractal plain, blended by a
  very low-frequency mask, so a plate is mountainous in places and flat in others. A single
  noise function can never do that, and it is what the vista reference is mostly made of.
- **Few octaves, then blur.** Seven octaves of ridged noise gave a uniformly crunchy
  surface — detail at every scale and no landforms, like crumpled paper.
- **Eroded, irregular crater rims.** Perfect circles read as punched holes; every crater in
  the reference has a broken, partial rim.

Two unit bugs cost most of the iterations. `np.gradient` measures slope PER PIXEL, so a
landform spanning hundreds of pixels has almost no per-pixel change — at the original
exaggeration the terrain rendered dead flat and only crater rims, which are locally steep,
showed at all. And crater and canyon depths were expressed in PIXELS while the height field
is normalised to 0..1, making a crater hundreds of times deeper than the whole landscape is
tall: the terrain flattened to nothing and canyons rendered as solid black ribbons.

The marker layer was tuned for a near-black panel and had to be re-pitched against lit
ground: guide rings lifted to pale, region captions inverted to dark ink, and the colony
given a collar of its own so the one place that matters most is not the smallest mark on
the map.

#### The palette is SAMPLED, not invented

Reference images live in `art/inspiration/`: an orbital view of the whole planet, a
Perseverance surface photograph, and a dramatised vista render. The orbital shot is the
directly useful one — it is literally the view a map takes — and sampling it settled two
things no amount of choosing colours by eye would have.

**The map was dark-on-dark.** The first terrain inks ran around `#2c2622`, roughly HALF the
luminance of the darkest tone anywhere on the real planet (`#554331`). Mars from orbit is
bright. The map should be the lit thing inside the dark instrument frame, not another
shadow in it.

**Mars separates ground by ALBEDO, not by hue** — bright wind-blown dust against dark
basalt, inside one narrow warm band. So the terrain inks are five steps along a single
ochre ramp, which is also why they no longer fight the markers the way six distinct hues
would. Frost is the only ground that leaves the ramp, because on the real planet it is the
only ground that does.

| Ground | Ink | Sampled from |
|---|---|---|
| Highland | `#be7c44` | brightest dust, 92nd percentile |
| Plain | `#a66f42` | light dust, 75th |
| Crater field | `#885f3d` | planetary median |
| Volcanic field | `#694f39` | dark albedo region |
| Canyon | `#554331` | darkest ground, 5th percentile |
| Polar margin | `#cbb9b4` | the polar cap |

**And it changed the markers.** A faint disc tinted with the marker's own colour worked
while the map was dark; against real Mars ground it reads as a smudge, or a hole punched in
the ground. A printed chart marks a contact by STAMPING it — solid dark ink, bright glyph,
hard edge — with a bright collar on the reachable ones, because reachability is the single
thing the player scans this screen for.

**Still to do on the look:** markers are letter glyphs and want a real icon set; the
reachable collars read slightly busy at marker size; and the ground could carry more of the
region's character than a stipple field does.

#### Not built yet

Hand-picking the deployment team (the view auto-picks non-critical crew as scaffolding),
pan and zoom, terrain shading under the markers, and the site-briefing panel.

### IS IT WINNABLE? Yes — and finding out fixed the game

The campaign harness went 0/5 at all four landing sites, and a heuristic cannot tell you
whether that means the economy is broken or the operator is bad. So a stateful CLI was
added (`dotnet run -- play …`) that persists between invocations, and the game was played
by hand, one decision at a time.

**Result: the colony survived to sol 302 and grew from 8 crew to 12.** The winning line:

1. **Comms array first.** Everything downstream — supply drops, crew — is gated on contact.
2. Survey a ridge for the mast, then a habitat for bunks.
3. Prospect until ice is found, then an ice mine. Water is the only constraint with no
   substitute, and one mine flips it from a countdown to permanent.
4. **Upgrade, do not expand.** A tier-2 dome yields 4.7 food per pair of hands against a
   tier-1 bay's 3.1. When you have run out of people, that is the ONLY way to raise output.
5. Strip fabrication and maintenance to the bone temporarily to clear the food-surplus gate,
   request crew, then rebuild the slack once they land.

**Mistakes the game correctly punished.** Building a third bay with nobody to staff it was
strictly worse than not building it — it cost materials, raised the water footprint 74 → 90,
and produced nothing, dropping the water runway from 191 sols to 38. Over-building relative
to headcount is the central error this game is about, and it is available at every turn.

**Two bugs were what actually made it unwinnable**, both found by playing:

1. **The autopilot filled vacancies but never REBALANCED.** A newly built greenhouse stood
   empty beside a fully staffed workshop, because the staffing priority applied only to a
   crew member's first placement and never again.
2. **A `Fabrication` order only sent someone to the bench if something was already queued** —
   a deadlock, because `QueueBuild` refuses while the fabrication rate is zero and the rate
   is zero until somebody is standing in the workshop. A fabricator posted elsewhere could
   never start the first build.

With those fixed the heuristic operator's results went from **0/5 at every site** to:

| Site | Survived | Crew at 300 | Deaths | How it kills you |
|---|---|---|---|---|
| Utopia Planitia | **5/5** | 7.8 | 0.2 | nothing, currently — it dominates |
| Tharsis Montes | **4/5** | 6.4 | 1.6 | thirst; ~2 ice sites on the whole map |
| Hellas Planitia | **4/5** | 4.8 | 3.2 | dust (32%) and storms (10 sols/run) |
| Valles Marineris | **0/5** | 0.0 | 8.0 | unreachable — ends with 40 water, 3 materials |

**Valles Marineris was NOT a balance problem — it was a harness bug.** The deployment
target picker filtered candidates by RANGE and forgot terrain, so it happily chose a
canyon-floor site a rover cannot reach. `LaunchDeployment` refused it — silently, returning
null — and the operator picked the same unreachable site again the next sol, and the next.
Valles has the most flight-only ground of any site, so its nearest ice was canyon floor and
**every deployment after that site was detected was refused.** The colony sat at sol 120
with eight crew, 273 water, 200 materials, an ice mine and an ore mine, and then did
nothing whatsoever for 160 sols before dying of thirst. Nothing errored. It simply stopped
playing, and it looked exactly like a map that could not support a colony.

Filtering by reach AND terrain took Valles from **0/5 to 5/5**.

Two real fixes came out of chasing it:

- **Vehicle upgrades now cost materials and need a bay.** They used to be free, instant and
  ungated — one unchecked setter — which made the whole transport progression a
  non-decision and made this site's stated trade ("the good ground needs flying to") a lie:
  the hopper cost nothing, so there was nothing to trade. A hopper is now 140 materials
  plus a vehicle bay, because you can drive a rover off the descent ramp but you cannot
  assemble a suborbital hopper in the open. That also makes `VehicleBayT1` mean something;
  it was referenced nowhere in the simulation at all.
- **The operator mans the bench for a job and sends them back after.** A colony can reach
  the state where four crew are at outposts and two on upkeep, leaving two for the
  greenhouses — so the autopilot, which puts food above fabrication and is right to,
  never staffs the workshop, and a fabrication rate of zero refuses EVERY build. The
  autopilot cannot fix that: trading a food dip for a build is a judgement about
  priorities, which is the player's job. A first attempt manned the bench whenever the
  rate was zero and, because a standing order is sticky, permanently stole a greenhouse
  hand — Hellas fell from 4/5 to 2/5. It is now gated on having food to spare.

**Where the four sites stand, 10 seeds x 300 sols:**

| Site | Survived | Crew at 300 | Deaths | Its actual character |
|---|---|---|---|---|
| Utopia Planitia | 10/10 | 8.0 | 0.0 | forgiving; salvage carries the opening |
| Tharsis Montes | 10/10 | 8.0 | 0.0 | ore-rich and dry — ~2 ice sites on the whole map |
| Valles Marineris | 9/10 | 7.2 | 0.8 | richest ground, and most of it needs a hopper |
| Hellas Planitia | 7/10 | 4.2 | 3.8 | the hard one: 58% dust, 8 storm-sols a run |

No site strictly dominates. The remaining open question is whether Utopia and Tharsis at
10/10 are simply too forgiving — that is tuning, not a defect. **The crew-request gate
scales with headcount** (16.8 food surplus for the first four, 20.8 for the next), so each
expansion is harder than the last; growth still stalls without an ore supply.

#### Save/load was badly broken, and only playing revealed it

Every command in the play CLI round-trips through `ColonySerializer`, which exercised it far
harder than any test had. Five things were silently lost on every load:

| Lost | Consequence |
|---|---|
| Standing orders | Every colonist came back **Manual** — the autopilot switched off for the whole crew, permanently, and nobody took a post again |
| In-progress construction | Queueing spends materials immediately, so a save destroyed the project **and everything it cost** |
| Mission phase | The colony forgot it had ever reached Earth, permanently re-blocking supply drops and crew |
| Dust | A free full panel clean on every load — on a phone, which backgrounds constantly, that removes the dust mechanic entirely |
| Shortfall counters | These are the death clock; reloading one sol from starvation made you safe again |
| Weather in progress | Reloading dodged every storm in the game |

All six are now persisted and regression-tested.

## 4. Tech stack

### Engine: three.js in the browser (since 2026-12-22)

The game runs in the browser, phone first: three.js draws it (`web/`), and the C# rules
(`sim/Shelter.Logic`) run it as WebAssembly. The Unity project was removed on 2026-12-22.
Everything below about Unity, here and in later sections, is history; the project itself is
in git before that date.

### Original choice: Unity (Unity 6 LTS)

Honest note: this was a **closer call than usual**. A base-building sim is
UI-and-simulation heavy, which is exactly where React Native is strong, and the
developer's existing depth is TypeScript. That path was genuinely viable.

Unity wins on three points that matter more for *this* genre:

1. **The Asset Store.** A solo dev with no artist can buy a coherent art pack
   for a survival sim for $20–50. This is the single biggest de-risking factor
   in the whole plan.
2. **Game feel comes free.** Particles, animation state machines, audio mixing,
   tweening — a base-builder needs a lot of small juice, and Unity ships it.
3. **It is a transferable game skill**, which serves the "learn by shipping"
   goal better than deepening existing TS knowledge.

C# is close enough to TypeScript (same language designer) that the language is
days of friction, not months.

### Supporting stack

| Concern | Choice | Notes |
|---|---|---|
| Editor | Unity 6 LTS | one version only — do not accumulate installs |
| Render pipeline | **URP** | the mobile choice; not HDRP |
| IDE | **JetBrains Rider** | free non-commercial, best Unity tooling, native ARM |
| UI | **uGUI** (Canvas) | still the better choice for animated game HUDs |
| Source control | git + **Git LFS** | LFS is mandatory; Unity binary assets bloat history fast |
| Tests | Unity Test Framework | Edit Mode tests over the pure sim layer |

### Local environment

- macOS 15.6, Apple M1, 16 GB RAM — sufficient for this scope
- Disk: ~61 GB free. Install Xcode **without** the iOS Simulator runtime
  (saves ~8 GB; test on a real device, which is better practice anyway)


### Art pipeline — 3D authoring, 2D runtime

**Decision: build modules in 3D, render to 2D sprites offline, ship a 2D game.**
Validated 2026-09-09 with a working prototype (`art/blender/build_room.py`).

> The Unity-era art scripts and sprites named in this plan were removed in December 2026.
> They are in the git history. What the browser game uses is still in `art/`.

Why this shape:
- Depth, shadows and lighting come free from the renderer, with **no runtime
  3D cost** — no camera system, no LODs, no draw-call budget on old Android.
- Modules are hard-surface modular geometry (boxes, cylinders, frames), which is
  exactly what procedural scripting is good at.
- **It is a pipeline, not a pile of images.** Fill levels, damage states and
  occupancy are parameters in the build script, so every module state re-renders
  from one source. Changing the palette is a one-line edit across every asset.

Tooling — all free:

| Need | Tool | Cost |
|---|---|---|
| 3D authoring | **Blender** + **Cycles** (headless, Python `bpy` API) | Free |
| UI icons | Hand-authored **SVG** on a 24px grid | Free |
| PBR textures + HDRIs | **ambientCG**, **Poly Haven** (both CC0) | Free |
| Placeholder / gap-filling | **Kenney.nl** (CC0), game-icons.net (CC-BY) | Free |
| Characters | **Hand-drawn** — see below | Free |

```bash
blender --background --python art/blender/build_room.py
```

### DECIDED: exterior view, with inspection panels

**Chosen 2026-09-09**, resolving the last open art question.

The main screen is an **exterior isometric view** of the colony on Martian
terrain — modules as objects connected by corridors, outposts out on the map,
the way the reference captures (Surviving Mars, Planetbase) present a base.

That was in tension with pillar 3 (*crew are people, not stats*), because you
cannot watch anyone work from outside. **Inspection panels resolve it.** Tapping
anything opens a detail panel, and that is where character lives:

```
  ITO NAKAMURA — Technical 4
  Assigned:  Ice Mine (surface)
  Dose       412 mSv  — 82% to EVA restriction  ⚠
  Injured:   no
  History:   3 deployments · found the Lava Tube
```

That is *more* personal than a sprite walking a corridor, and the simulation
already tracks every field.

#### What each thing exposes when tapped

| Entity | Shows |
|---|---|
| **Crew** | name · skill · assignment · cumulative dose and % to restriction · injury and sols remaining · history |
| **Module** | type · tier · operational state · staffing · output · upkeep · MTBF · **water footprint** |
| **Outpost** | yield · crew stationed · dose rate they are taking · which cap it lifted |
| **Vehicle** | tier · max range · crew capacity · fuel per trip |
| **Map site** | kind · ring · state · yield *(only once surveyed)* |

Everything above already exists in `sim/`. The panels are a view over data the
logic layer holds, which is the architecture (§5) paying off.

#### Consequences for the art pipeline

- Modules are authored as **exterior objects**, not interior cutaways. The
  Blender script's camera and palette carry over; the geometry does not.
- A **modular kit** — dome, pod, corridor tube, greenhouse vault, landing pad —
  is what the reference asset packs use and what procedural generation is best
  at. Better suited than the detailed interior already prototyped.
- **Crew are not rendered in the base view.** They live in panels. That removes
  the hand-drawn character art from the critical path entirely.

### NOT tracked: CO₂

Asked and deliberately rejected. Mars's atmosphere is **95% CO₂** — free,
unlimited, and immediately outside. A resource permanently at maximum is not a
resource; it is a number that costs balancing surface and returns nothing.

Where it matters, it is already abstracted: plants draw it from the free
atmosphere (which is why greenhouses have no CO₂ input cost), and scrubbing what
the crew exhale is what a life-support module *does*, folded into the
LifeSupport pool.

The only version where CO₂ becomes real is modelling habitat atmosphere per
room — O₂ partial pressure, CO₂ buildup. That is *Oxygen Not Included*'s depth
and a different game.

### Art direction — modular space hardware  ✅ SETTLED AND BUILT

**The look: modern modular space hardware.** White and off-white panelled hulls,
faceted geodesic domes, glazed vaults with visible frame ribs, tube corridors with
airlock collars. Form follows function — a thing looks like what it does. Colour
appears ONLY as accent: orange hazard markings, the teal of glazing, the green of
plants under glass.

Reference: `art/reference/` — Surviving Mars, a modular hab asset pack, an
isometric Mars colony. Built in `art/blender/kit.py` (vocabulary) and
`modules.py` (all twelve module types).

> **Superseded twice.** An Art Deco / atompunk direction was designed and
> prototyped (fluting, stepped cornices, brass banding, sunburst motifs) — it
> suited the underground-silo setting and not a space colony, **dropped
> 2026-09-09**. The exterior kit was then built against that dropped vocabulary
> anyway, having inherited it from the old room script's header, and was
> **rebuilt 2026-09-10**: fluting became panel seams, brass banding became airlock
> collars, cream-and-teal became white hull with orange hazard accent.

#### "They look flat, like one colour" — the three causes

Worth recording, because none of them was the one that seemed obvious:

1. **The key light sat next to the camera.** Every face the camera could see was a
   lit face, so nothing fell into shadow. THIS WAS MOST OF IT — no amount of
   surface texture rescues a form with no dark side. The sun now rakes from the
   front-left while the camera sits front-right, giving every module a lit side, a
   shaded side and a terminator between.
2. **Materials were a single Base Color at constant roughness**, which is exactly
   what makes a render look like coloured paper. `hardware_material()` now builds
   dust on upward-facing surfaces (driven by the normal's Z — and dust on the
   arrays is a mechanic the simulation already models), roughness variation, and
   slow tonal drift so a large panel is not one uniform value.
3. **The fill was as strong as the key** and warm, so white hulls rendered beige
   and all twelve sprites sat in one washed tan. The bounce is now much weaker
   than the key, with a cool sky term that keeps white hulls white.

**Resolved: the "less differentiated" worry.** The open question was whether
clean-white would read as every other Mars game. The answer is wear: accumulated
dust, a strong orange accent, and warm ochre ground against cool white hardware
give the idiom personality without leaving it.



#### Rendering target: realistic, NOT stylised

This is a hard requirement and it constrains the pipeline. The game should look
**rendered and physical** — not flat-shaded, not cartoon, not low-poly-cute.
What that requires, in order of impact:

1. **Cycles path tracing**, not EEVEE. Real global illumination, contact
   shadows and accurate reflections. EEVEE approximates all three, and the
   approximation is exactly what reads as cartoon.
2. **An HDRI environment.** Metal is only identifiable as metal because it
   reflects a world. Brass in a flat void looks like painted plastic. The HDRI
   lights and reflects; camera rays still see a flat background, via a
   Light Path node, so sprites stay clean.
3. **Physically-correct metal values.** `metallic` is 1.0 or 0.0 — intermediate
   values are physically meaningless and a classic source of the plastic look.
4. **Surface variation on every material.** Uniform roughness never occurs in
   reality; noise-driven roughness spread plus micro-bump is the minimum.
5. **AgX tone mapping at restrained exposure.** `Standard` clips highlights to
   flat white; AgX rolls off like film. But high exposure under AgX goes pastel,
   which reads *more* toy-like — keep exposure low and contrast high.
6. **Wear and grime.** Clean surfaces read as CG. Edge wear, dirt in crevices
   and staining are what sell age — and the fiction is a colony that has been
lived in hard, far from resupply.

> **Accepted trade-off:** rendered modules no longer match the flat SVG icon
> palette exactly. That is fine and deliberate — flat 2D UI layered over
> realistically rendered modules is a coherent, common combination.

#### The honest limit of procedural realism

Scripted geometry gets us Deco *form* cheaply. It does **not** get us realism on
its own — realism lives in texture detail, wear and material authorship, which
is exactly what scripting is worst at. The path to close that gap without
spending money:

- **CC0 PBR material libraries** — [ambientCG](https://ambientcg.com) and
  [Poly Haven](https://polyhaven.com) publish free albedo/roughness/normal map
  sets (concrete, painted metal, worn brass) that can be wired into the build
  script procedurally. **This is the main realism lever still unused.**
- **CC0 HDRIs** from Poly Haven for lighting and reflection (already in use).
- Hand-authored grime masks only where a specific asset needs it.

If realism plateaus below the bar after those, the fallback is to buy a single
PBR texture pack — the one place spending ~$30 would be justified.

**The known gap: characters.** Procedural generation is good at hard-surface and
bad at organic — faces, hands, cloth, posture. Survivors are therefore
**hand-drawn**, which is also where hand-authored art earns its keep, since
crew carry the emotional weight (pillar 3).

**Palette is shared between 2D and 3D.** The Blender script and the SVG icons
read from the same hex values so UI and modules are one visual system. Renders use
the `Standard` view transform, not AgX/Filmic, so flat colors match the icons
exactly.

---

### The greenhouse is a glass dome — REBUILT

Asked for as "a transparent dome where you can see plants and trees in the glass", and it
replaced a barrel vault that worked as hardware but hid its own contents: a low tube with a
green strip under it reads as a machine with something growing in it, not as a garden. A
dome has HEADROOM, which means trees — and a tree is the clearest signal in the kit that a
place is alive.

Three problems it took to get the glass readable, all invisible in the source:

1. **Every style tints its glass** to sit in its palette, which is right for a windscreen
   and wrong for a garden. The dome now uses the clearest glazing in the kit; its whole job
   is to show what is inside it.
2. **The garden was unlit.** Sunlight arriving at a low Martian angle barely reaches the
   floor of a dome, so the planting rendered as dark shapes in a bowl. Grow-lights inside
   are both the fix and the truth — 43% of Earth's sunlight will not raise a crop.
3. **The lights themselves rendered as a hard white disc** hanging inside the dome, hiding
   the garden they were added to reveal. Area lamps are visible emissive quads and setting
   `visible_camera` did not suppress it; zero-radius point lights have no geometry to see.
   The overhead sky lamp had the same problem for a different reason — a glass dome is a
   mirror, and it reflected the lamp as an object. Sky now comes from the world, which
   lights from every direction at once and leaves nothing to reflect.

### The base view — STARTED

`BasePresenter` lays the colony out as a base: which building stands where, which walkways
connect them, what is broken, what is still being built. Pure, no Unity, tested headlessly.

**A building never moves once placed.** A colony gains modules constantly, and a layout
that reshuffled on every build would mean the player could never learn where anything is —
they would have to re-read the entire base after every construction. Slots derive from a
module's own identity, not from its index in a list or the order it was built.

Rules it enforces, each with a test:

- **Painted back to front.** An isometric scene drawn in any other order puts a building
  that is behind another one on top of it.
- **Walkways run inward.** Every outlying building joins the nearest thing closer to the
  hub, rather than each running its own spoke to the middle and turning the base into a
  wheel. Scattered buildings on sand read as props; corridors are what make the eye read a
  colony.
- **Work in progress stands on its own ground**, so the player sees the colony's future
  shape and not only its present one.
- **Automated modules never read as understaffed.** Solar arrays and reclaimers have no
  crew slots at all, and reporting them at zero would draw the colony's most reliable
  hardware as permanently idle.

**The Unity view is built.** `BaseView` loads the sprite kit from `Resources/Sprites`,
draws walkways then buildings back-to-front, and opens an inspection panel on tap — module
type, tier, operational state, staffing, water footprint, MTBF, and **who is actually
inside it**, by name, with their skill, dose and injury. That last part is why §4 chose an
exterior view in the first place: the panel carries more character than a sprite walking a
corridor could.

State is carried by the drawing itself, so the base's problems are visible without reading
a number: under construction renders as a ghost with a percentage, broken desaturates
toward the fault colour and gets a mark, and an unstaffed building dims.

Four things rendering it caught:

- **A PNG in a 3D Unity project imports as a plain Texture**, and `Resources.Load<Sprite>`
  on a Texture returns null *silently*. The screen would have come up empty with no error.
  An `AssetPostprocessor` now forces the import type, so a fresh clone works without
  anyone clicking through the inspector.
- **Buildings were sized against the field instead of the ring spacing**, so one building
  was wider than the gap between two rings and the colony rendered as a pile with its
  outer ring off the screen.
- **The view fits, the layout does not move.** A colony whose slots reached a third ring
  ran off both edges. Normalising the plots themselves would have been easier and would
  have broken the rule the layout hangs on, so the presenter keeps handing out stable
  coordinates and the view zooms to fit — which is what a player expects a base view to do.
- **Long cast shadows made every sprite uncroppable.** A sprite's shadow is part of its
  image, so a low raking sun pushed every content box out to the frame edge. The key is
  now around 50°, which keeps a lit and a shaded side while the shadow stays near its
  building; sprites are cropped to a SHARED box, because cropping each to its own would
  make a comms mast and a habitat dome fill identical frames and destroy relative scale.

Still to do: pan and zoom, outposts on the surface, and vehicles parked at the bay.

### The asset manifest — what "an actual game" needs

The exterior kit is proven: `art/blender/kit.py` holds the shared deco vocabulary and the
sampled Mars palette, `build_exterior.py` renders a base from it, and both run headlessly.
`art/renders/exterior_base.png` is the first output.

**Nothing here is blocked on a decision.** §4's exterior-view ruling already took character
art off the critical path — crew live in inspection panels, not as sprites — and everything
below is hard-surface geometry, which is what procedural generation is best at.

| # | Asset | Count | State |
|---|---|---|---|
| 1 | Module exteriors — one per `ModuleType` | 12 | **all 12 built** — sprites in `art/sprites/` |
| 2 | Outpost exteriors — ice mine, ore mine, fuel depot, relay, waystation | 5 | none |
| 3 | Vehicles — rover, suborbital hopper | 2 | none |
| 4 | Connectors — corridor tube, landing pad | 2 | both built |
| 5 | Map site icons, replacing the letter glyphs | 10 | none |
| 6 | Resource icons — materials, fuel | 2 | 3 of 5 exist (food, power, water) |
| 7 | Ground treatments — one per `TerrainKind` | 6 | 1 (generic dust) |

#### Sprites, not scenes

`build_modules.py` renders each module as its own transparent isometric sprite at a SHARED
scale, because Unity composites the base view from live colony state — which modules exist
and how many. Render them together instead and you get one picture of one arrangement,
which is a poster, not a kit. `art/sprites/_sheet.png` is the contact sheet; judging
silhouette consistency is only possible side by side.

**One scale for every sprite.** Framing each module to fit its own frame would make a comms
mast and a storage depot the same size on screen, and the base would have no proportion at
all.

**A shadow catcher, not terrain.** The first pass put a displaced ground patch under each
module: it rendered as a lopsided mound with hard diagonal edges in every sprite, and baked
the sky in so nothing could be composited. A sprite needs its contact shadow and nothing
else, over transparency.

#### The arithmetic bug that hit twice

`primitive_cube_add(size=1.0)` makes a cube one unit ACROSS, so a following scale of `s`
gives a half-extent of `s/2`. Anything positioned by treating `s` as the half-extent lands
at double the distance. The infirmary's brass cornice and the storage depot's canopy posts
both rendered floating in space beside their buildings, and both looked like modelling
mistakes rather than arithmetic ones. `kit.box(name, centre, half_extents)` now takes
half-extents so the arithmetic states the caller's intent.

#### Two rules the kit enforces

**One projection, or the kit will not assemble.** Every piece renders through the same
orthographic isometric camera, aimed by a TRACK_TO constraint rather than hand-written Euler
angles — setting the angle and hoping it pointed at the subject put the entire colony in one
corner of the first render with two thirds of the frame empty ground.

**Two palettes, deliberately.** The planet is the sampled ochre ramp; the colony is deco
cream, teal and brass. Nothing we built should look like the ground it stands on. That is
also why the earlier interior-room prototype is not an inconsistency — it is superseded
geometry in a palette that still applies to interiors and UI.

#### Lessons from the first two renders

- **`bmesh.bisect` silently removed the wrong half.** The first exterior had no habitat at
  all — just the bare plinth it should have been standing on — and nothing errored. Domes
  and dishes are now made by BURYING a sphere in the plinth: from a fixed isometric camera
  the underside is never visible, and it cannot be got backwards.
- **Ribs placed by hand-written trig did not match the vault they belonged to** and rendered
  as loose ribbons beside it. Anything positioned along a rotated object's axis derives that
  axis from the same angle the object uses.
- **A 120-segment displaced plane reads as faceted low-poly**, which is a different art
  style than the one chosen. Finer subdivision plus smooth shading.

## 5. Architecture

The load-bearing rule: **the simulation is pure C# and knows nothing about
Unity.** Rendering, input, and UI are adapters on top of it.

```
Assets/Scripts/
  Logic/          ← pure C#, own .asmdef, NO UnityEngine reference
                     tick resolution, resource math, needs, events
  Adapters/       ← MonoBehaviours; read input, call Logic, push to view
  UI/             ← uGUI controllers
  Config/         ← ScriptableObject definitions (module stats, skills, costs)
Tests/
  EditMode/       ← NUnit over Logic/ — fast, no scene required
```

**Enforce it with an Assembly Definition.** Create an `.asmdef` for `Logic/`
and do not add `UnityEngine` to its references. The project then *fails to
compile* if anyone reaches for a `Transform` inside the rules layer. That is a
compiler-enforced architectural boundary, not a convention.

Why this matters here specifically: a tick-based economy is the kind of thing
that must be unit-tested and balanced offline. If the sim is tangled into
MonoBehaviours, balancing becomes "play the game for 20 minutes and guess."
With a pure layer you can run 10,000 simulated days in a test and graph it.

**ScriptableObjects for all tuning values.** Room output rates, consumption
rates, event probabilities. Never hardcode a balance number in a script — they
change constantly and belong in editable assets.


### Engineering standards

Non-negotiable. These exist because a base-building sim accumulates systems
fast, and the difference between "six months to ship" and "never ships" is
almost entirely whether the codebase stayed changeable.

#### Composition over inheritance

Unity's component model is already built on this — the mistake is fighting it
by importing OO habits from elsewhere.

- **No deep MonoBehaviour hierarchies.** Many small, single-purpose components
  composed onto a GameObject. Max inheritance depth of **1**; if you want a
  second level, you want an interface.
- **Module types are DATA, not subclasses.** The naive design is
  `class OxygenModule : Module`, and it is a trap — every new module type then
  means a new class and a new `switch`. Instead: one `Module` behaviour driven
  by a `ModuleDefinition` ScriptableObject holding production rates, costs,
  capacity, failure characteristics and required skills. Adding a module becomes
  authoring an asset, not writing code.
- **Behaviour is injected, not inherited.** In `Logic/`, prefer interfaces plus
  small structs/records. A new variant is added by *implementing the interface*
  — never by adding an `if type == X` branch in shared code.
- **Favour pure functions and immutable inputs** in the tick path. A tick takes
  state in and returns new state out; it does not mutate global singletons.

#### Testing

Core game functionality **must** have unit tests. Concretely:

- **Everything in `Logic/` is tested.** That layer has no `UnityEngine`
  reference, so its tests are NUnit **Edit Mode** tests that run in
  milliseconds with no scene, no play mode, no mocking framework required.
- **Minimum covered surface:**
  - tick resolution — production, consumption, and shortfall ordering
  - resource math — caps, decay, negative-clamping
  - crew needs — consumption rates, thresholds, death conditions
  - failure model — mean time between failures, cascade rules
  - event triggers — probability gates and preconditions
  - save/load — full round-trip equality
  - progression — unlock gating
- **Balance is a test, not a vibe.** Because the sim is pure, a test can run
  10,000 simulated days headlessly and assert the economy neither death-spirals
  nor trivially solves itself. This is the single biggest practical payoff of
  the architecture, and it is unavailable if logic lives in MonoBehaviours.
- Adapters and UI are **not** required to be unit tested — they should be thin
  enough that there is little to test. If an adapter is complex enough to need
  tests, that is a signal the logic leaked upward.

#### Structure and clarity

- **No magic numbers.** Every tuning value lives in a ScriptableObject.
  Balance changes must never require a recompile.
- **No magic strings.** Categories (module types, resource kinds, event ids) are
  enums or typed asset references, never bare strings.
- **One responsibility per file**, named for what it does.
- **Explicit access modifiers**; default to `private`, expose deliberately.
- Serialized fields are `[SerializeField] private`, never bare `public`.
- **JSDoc-equivalent XML doc comments** on public types and methods in `Logic/`.
- Comment the *why*, not the *what* — especially any non-obvious economy rule
  or ordering constraint in the tick.

> When code starts, these graduate into a `CLAUDE.md` at the project root so
> future sessions inherit them automatically.

---

## 7. Milestones

Realistic for a first game, part-time: **12–15 months.**

This is a **three-pillar game** — colony, exploration, espionage. The estimate
grew from 4–6 months during planning as scope was added. It is written honestly
rather than optimistically; see the scope-trade question in §9.

| # | Milestone | Exit criteria | Est. |
|---|---|---|---|
| **M0** | Setup + vertical slice | Unity/Rider/Xcode installed. One module, one crew member, one resource, **one failure**, **one deployment revealing one map tile**. One module through the Blender pipeline. **Running on a physical phone.** | 3 wks |
| **M1** | Core loop | 4 resources, 7 modules, drag-to-assign, acute failures, save/load. Playable and provably fun with no map. | 5 wks |
| **M2** | The map | Fog-of-war regions, deployments as decision sequences, deposits, outposts, 3 vehicle tiers. **This is the game.** | 6 wks |
| **M3** | Content + progression | Module tiers, blueprints, the signal thread, the probe goal, balance via headless sim tests. | 5 wks |
| **M4** | Espionage layer | Rival state, agent specialisation and ranks, missions both directions, Security assignment, **prisoners held across the 26-month launch window, exchange, extraction**, cover identities. | 9 wks |
| **M5** | Polish | Audio, juice, onboarding. Store assets. | 3 wks |
| **M6** | Ship | TestFlight + Play internal testing, external testers, fix, submit. | 2 wks |

**M0 is the real gate.** If the loop isn't fun with one of everything, stop and
rethink rather than adding content on top of a weak core.

**M2 is the risk concentration.** The map is what makes the game long; it is also
the biggest single build. If anything slips, it slips here.

---

## 8. Risks

| Risk | Severity | Mitigation |
|---|---|---|
| **Scope creep** | 🔴 **Critical** | Estimate went 4–6 months → 12–15 during a single planning session. Espionage was cut five times and then added. **This is the top risk to the project and to the stated goal of shipping.** The design grew a lot in planning — empire, espionage, politics, contact. All of it is parked in §2 "Explicitly deferred" **by name**, so re-adding one is a visible decision, not a drift. Any new system must displace one. |
| **Art** — no artist, art-hungry genre | 🟡 Med | Procedural Blender pipeline covers modules and props; SVG covers UI; CC0 PBR libraries supply realism; Kenney fills gaps. **Crew figures are the residual risk** — hand-drawn, and the one thing no script can do. |
| **Discovery content volume** | 🟡 Med | "There is always another signal" is the anti-stagnation engine, and it implies content. Mitigate with **procedural site generation** over hand-authored destinations; hand-author only the signal hook. |
| **Balance is unfun** | 🟡 Med | Pure sim layer plus Edit Mode tests to run thousands of simulated days headlessly, asserting the economy neither death-spirals nor trivially solves itself. |
| **Maintenance becomes a treadmill** | 🟡 Med | Structural, not incidental: acute failures rather than decay bars, and automation as the reward for progressing. If playtests feel like chores, the fix is faster automation unlocks, not fewer failures. |
| **First-time engine friction** | 🟡 Med | M0 is deliberately oversized to absorb learning. |
| **Discovery — nobody finds the game** | 🟡 Med | Accepted. The goal is shipping. Build in public if motivation allows. |
| **Disk space** | 🟢 Low | 60 GB free; skip the iOS Simulator runtime; one editor version only. |

---

## 9. Open questions

- [x] ~~Visual style~~ — **isometric cutaway, retro-futurist Deco, rendered in
      Cycles**, pre-rendered to sprites. Pipeline validated 2026-09-09.
- [x] ~~Core premise~~ — **build / maintain / defend / allocate**, with
      discovery as the forward pull. Settled 2026-09-09.
- [x] ~~Do we depict aliens~~ — **no. Never.** See the hard constraint in §2.
- [x] ~~Moon or Mars~~ — **Mars**, decided 2026-09-09. See "The setting: Mars"
      in §1.
- [x] ~~What is the mystery~~ — **something was here before.** Decided
      2026-09-09. Accuracy narrows to "rigorous engineering, one fenced
      speculative premise". See §3.
- [x] ~~Is there ever a hostile actor~~ — **yes, two rivals who fight, spy, trade and
      ally.** Changed 2026-12-22; it was a claim race only (2026-09-09). See §1.
- [x] ~~Real-time or turn-based~~ — **real-time**, decided 2026-09-09.
- [x] ~~Is crew loss permanent~~ — **career-ending before life-ending**;
      cumulative radiation dose retires crew rather than killing them. Death is
      possible but must always trace to a decision. Decided 2026-09-09. See §3.
- [x] **SCOPE TRADE — does anything come out to make room for espionage?** Rover cutaway
      scenes came out; trips now run in the background (2026-12-22).
- [x] **Choosing between percentages on trips** — **removed 2026-12-22.** People go, do what
      they think best, and come home: hurt or not, with what they carried and what they found.
- [x] **Where do people come from besides Earth?** Survivors in wrecks and lost colonies,
      prisoners who change sides, and the workers of a rival base you beat. No births: a child
      takes 18 years. Decided 2026-12-22.
- [x] **What is a cave for?** A Cave Colony: bunks no flare or raider reaches, and basalt for
      tougher armour and walls. Tunnels do the same under the main base. 2026-12-22.
- [x] **Dangers besides dust:** solar flares (three sols of warning), meteors, marsquakes, and
      second bases that stop answering. The player flies the drone to find out why, and can
      mark ground from the air for a second colony. Rough landing sites are easier to hold
      and slower to build on. 2026-12-22.
      At 12–15 months this is the single biggest threat to "learn by shipping."
      Candidates, in the order I would cut them:
      1. **Agriculture** — newest system; food folds back into Life Support
      2. **Artifacts + research Lab** — the mystery becomes v2 content
      3. **Vehicle tier 3 + far map ring** — smaller map, shorter game
      4. **Nothing** — accept 12–15 months
      *Recommendation: cut 1, and reconsider 2 after M0.*
- [x] ~~Interior cutaway or exterior view~~ — **exterior, with inspection
      panels carrying the character.** Decided 2026-09-09. See §4.
- [x] ~~Track CO₂~~ — **no.** Free and unlimited on Mars; already abstracted. See §4.
- [ ] **Title.** "Shelter" is a folder name and no longer fits the setting.

## 10. Immediate next steps

1. Answer the two blocking questions in §9 — **Moon or Mars**, and **whether a
   hostile actor ever exists**. Both change the build.
2. Install Xcode (App Store; long download — start it first, **skip the
   Simulator runtime**, saves ~8 GB).
3. Install Unity Hub → Unity 6 LTS + **iOS Build Support** + **Android Build
   Support**.
4. Install Rider via JetBrains Toolbox; select the free non-commercial licence.
5. `brew install git-lfs && git lfs install` — **before** any binary asset lands.
6. Create the Unity project with URP; commit with LFS already configured.
7. Port `art/blender/build_room.py` to a colony module and do the CC0 PBR
   texture pass (§4) to settle the realism question.
8. Build M0's vertical slice.
9. Pick a title — "Shelter" is a folder name and no longer fits the setting.

---

## 11. Implementation status

Updated as work lands. `sim/` is a standalone .NET solution so the simulation can
be built and tested **before Unity exists**; the sources target netstandard2.1 /
C# 9 — Unity 6's ceiling — so porting into `Assets/Scripts/Logic/` behind an
`.asmdef` is a file copy, not a rewrite.

### Built and tested — 324 passing tests

| Area | State |
|---|---|
| `ResourcePool` | stores, caps, clamping; `Consume` returns shortfall rather than going negative |
| `CrewMember` / `DoseModel` | named crew, monotonic dose, EVA restriction enforced in the domain |
| `ModuleDefinition` / `ModuleInstance` | data-driven; **one** module class, no type switch anywhere |
| `OutpostDefinition` / `OutpostInstance` | ice mine + ore mine, crewed, off-base |
| `VehicleDefinition` | 3 tiers gating range; fuel cost per trip |
| `MarsColony.Tick()` | generators → power satisfaction → production → upkeep → crew needs → **water loop** → shortfall deaths → failure rolls → dose |
| `IRandomSource` | injected; runs are reproducible and balance is regression-testable |
| `ColonyMap` / `MapSite` | fog of war; Hidden → Detected → Surveyed → Exploited → RivalClaimed |
| `MapGenerator` | procedural, seeded; rings 1–6, yield scaling with distance; story sites hand-placed in the far map |
| `Deployment` / `Encounter` | **press-your-luck** missions resolved as decisions, with suit oxygen as the clock |
| `EncounterLibrary` | authored encounters — content, not code. Push / cautious / turn-back shape. |
| `Shelter.Sim.Diag` | console harness — `dotnet run` for the colony economy, `dotnet run -- deploy` to play a mission |
| `StandingOrder` / `CrewSafety` / `RiskPosture` | **the autopilot** — crew resolve their own assignment each sol, refuse unsafe work, and say why |
| `ModuleStaffingPriority` | air → power → food → infirmary → comms, then everything that merely compounds |
| Automatic repairs | maintenance crew fix one module each per sol, worst-first, until materials run out |
| Injury / `HealingRate` | out of commission for sols; the Infirmary halves it; untreated severe injuries cost a skill point permanently |
| `ShelterQuality` | three-step scale — nothing / pressurised cabin / manned installation |

### Findings from the harness

Each of these came from running the sim, not from reasoning about it. All are
now asserted by tests so they cannot silently regress.

1. **A sealed colony dies.** Nothing in-base makes Materials; repairs consume
   them; the cache runs out and the death spiral follows. This is the design's
   central claim, working. → `WithoutResupply_TheColonyIsDoomed`
2. **Resupply alone is not enough.** Hauled alloys keep machines running but do
   not refill the water loop. Exploration must find a **source**, not just
   salvage. → `ResupplyAlone_DoesNotSaveYou_BecauseWaterStillLeaks`
3. **Ice + alloys + enough hands = viable.** → `IceMinePlusResupply_MakesTheColonyViable`
4. **Solving one constraint by robbing another kills you.** Staffing an ice mine
   from greenhouse crew fixed water and starved everyone. The allocation puzzle
   is real and emergent, not scripted.
5. **Overbuilding on a fixed crew is punished** — more upkeep, more failures,
   more water committed, and the same people spread thinner.
6. **Outpost duty costs careers.** Surface crew accrue dose ~5× faster.

### Testing notes worth keeping

- **Failure counts and failure *rates* are both misleading** when comparing
  colonies: a dying colony racks up fewer absolute failures, and its rate is
  deflated too because broken modules stop rolling. Compare survival time and
  committed footprint instead.
- **Fixtures must land with full water tanks.** An empty loop on sol 1 is not a
  scenario, it is an oversight — and it produced a confusing "balance" failure.

### Deployment design — press-your-luck

Borrowed from *Darkest Dungeon* and *FTL*, because the shape reliably produces
"one more room". Every encounter offers a PUSH (more reward, more oxygen, real
risk), a CAUTIOUS option, and often a TURN BACK that banks everything.

The teeth: **running out of oxygen loses the entire haul.** Without that, the
optimal play is always to push and the tension evaporates.

Odds are shown BEFORE committing (XCOM, Total War) — a visible number you weigh
is a decision; a hidden one is a slot machine. Crew skill shifts odds by ±6% per
point and is capped at 95%, so skill is an edge, never a bypass.

Reaching a target SURVEYS it, which is why a thin haul is still worth the trip:
it converts a Detected guess into a Surveyed fact you can build on.

### Integration — the systems now talk to each other

`MarsColony` holds the map. Deployments pull real crew off their posts (production
drops while they are gone), consume fuel by range, and on return bank the haul,
apply dose and injuries to actual people, and survey the target. Surveyed deposits
become outposts. The rival claims sites on a schedule as sols pass.

Crew can now be **injured**: sidelined for sols, still eating, doing no work — so
a bad deployment costs the colony, not just a die roll.

`dotnet run -- campaign` plays the whole arc with a heuristic operator.

#### What the campaign harness proved

**A real bug, found by playing rather than reasoning.** `RecomputeCapacities()`
zeroed every cap before rebuilding, and `SetCap` clamps stored amounts down to the
cap — so **adding any module or outpost destroyed everything in storage**. It
presented as a mysterious death spiral five sols after building an ice mine.
Fixed, with two regression tests.

**The interlocking failure chain works.** A run that survived 212 sols with all
eight crew then died like this:

```
fuel exhausted → no deployments → materials drain → repairs stop
   → the reclaimer breaks and stays broken → recovery 92% → 70%
   → water collapses → life support fails
```

Every link is visible and preventable. That is the shape the design wanted.

**Over-investing in one constraint starves another** — observed three separate
times. An operator that built every ice mine it found put six of eight crew
outside, emptied the greenhouses, and starved everyone at sol 136 **with 504 water
in the tanks**. This is emergent, not scripted, and it is the game's central
tension appearing on its own.

**An opening with no margin is arbitrary, not tense.** Two generators supplied
exactly the demand, so any single failure browned out the greenhouses and
spiralled. Every run became a coin flip. Starting configurations need slack.

#### Balance status

**Resolved.** The campaign now runs the full 300 sols with all eight crew alive,
16 deployments, and stable fuel. The fuel "shortage" was a staffing shortage; see
*Automated plant vs. crewed work* above.

Remaining pressure is the right kind: **materials drain from 120 to 3 over 300
sols**, which is a slow squeeze that keeps forcing exploration rather than a
cliff. The rival takes 7 sites over the same span, so the map genuinely shrinks.

### Save / load

`ColonySnapshot` is a plain DTO — primitives, strings and lists, nothing else.

**Deliberately format-agnostic.** The logic layer produces the DTO and stops
there: no JSON library, no file I/O, no dependency dragged through the asmdef
boundary that §5 exists to protect. Unity serialises it with Newtonsoft, tests
do whatever they like, a backend could put it on a wire.

Two properties worth naming:

- **Definitions are referenced, never copied.** A save records that `gen1` is a
  Generator tier 1 — not what a Generator tier 1 produces. So rebalancing the
  catalog does not invalidate saves, which matters enormously while balance is
  still moving.
- **The PRNG's POSITION is saved, not just its seed.** Restoring the seed alone
  silently forks the timeline: the loaded colony would suffer different failures
  from the one you saved, and "my colony died at sol 340" would stop being
  reproducible. `SeededRandom` counts draws and winds forward on load.

#### A second bug, found by a save round-trip

`KillMostVulnerable` called `Kill()` *before* detaching, and `Kill()` nulls
`AssignedModuleId` — the very field the detach keys off. So **dead crew stayed on
the module roster forever**, inflating staffing and producing output from
corpses. Surfaced only because a snapshot listed a dead crew member as staff.
Fixed, with a regression test.

That is twice now that exercising the systems together found something reading
the code did not.

### Unity vertical slice — M0 toolchain proven (removed 2026-12-22)

The logic sources now live in `sim/Shelter.Logic/` and nowhere else. The rest is history.

`unity/` holds a Unity 6000.0.83f1 LTS project with iOS + Android build support.

**The logic sources live in `unity/Assets/Scripts/Logic/` and nowhere else.** The
standalone .NET project LINKS them via a glob rather than copying, so `dotnet test`
runs the same code headlessly in ~100 ms and the two can never drift.

**The architectural boundary is now compiler-enforced.** `Shelter.Logic.asmdef`
sets `"noEngineReferences": true`, so a `using UnityEngine;` anywhere under
`Logic/` fails the build. §5's rule stopped being a convention and became a
build error.

| Layer | Where |
|---|---|
| `Logic/` | pure C#, engine-free, 74 tests |
| `Adapters/ColonyRuntime` | real-time clock, calls `Tick()`, republishes the report. **No rules.** |
| `UI/ColonyHud` | view only — reads state, turns taps into adapter calls |
| `Editor/SliceSceneBuilder` | builds the scene FROM CODE, so it is diffable and reproducible |
| `Editor/BuildScript` | headless iOS and Android builds |

**Verified:** Unity compiles `Shelter.Logic.dll` with zero errors, and
`BuildScript.BuildIos` produces a complete Xcode project (658 MB, IL2CPP). The
port was a file move — writing to Unity's C# 9 / netstandard2.1 ceiling from day
one meant nothing needed rewriting.

Two packaging notes for whoever comes next: Unity 6 does **not** include
`com.unity.ugui` by default (only the core `com.unity.modules.ui`), and
`NamedBuildTarget` lives in `UnityEditor.Build`.

**Still to do for M0:** deploy to a physical iPhone (needs signing in Xcode) and
confirm the loop is legible on a real screen.

### Not built yet

Probes as a distinct capability · research and artifacts · agriculture tiers
beyond T2 · the rival claim schedule driving the map over time · espionage ·
save/load · anything Unity-side.
