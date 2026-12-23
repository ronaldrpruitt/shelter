"""
One builder per ModuleType. The colony's whole vocabulary of buildings.

    imported by build_modules.py (sprites) and build_exterior.py (whole bases)

ART DIRECTION — modern modular space hardware. Reference: art/reference/
(Surviving Mars, a modular hab pack, an isometric Mars colony). White panelled
hulls, faceted geodesic domes, glazed vaults with visible frames, tube corridors
with airlock collars. Colour appears ONLY as accent: orange hazard markings, the
teal of glazing, the green of plants under glass.

SUPERSEDES the art deco / atompunk direction (fluting, brass banding, sunbursts,
cream and teal). See GAME-PLAN.md §4.

EVERY BUILDER OBEYS THE SAME CONTRACT: build at the origin, footprint roughly
within a 2.4-unit square, sit ON z=0. Break that and the kit stops assembling — a
module twice the size of its neighbours reads as a bug, not as a big module.
"""
import bpy
import math
import sys
import os

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import (HULL, HULL_SHADE, STRUCTURE, DARKMET, HAZARD, GLASS, PLANT, LIT,
                 MARS_SHADOW, material, hardware_material, shade, box, deck, collar, porthole,
                 panelled_drum, faceted_dome, smooth_dome, barrel_vault,
                 hazard_stripes, legs)

# Surfaces are asked of the ACTIVE STYLE rather than hard-coded, so the same
# geometry can be rendered in every design language and the comparison is about
# the language instead of about which variant got the nicer shapes.
import styles

M_HULL   = lambda: styles.current().hull()
M_SHADE  = lambda: styles.current().hull_shade()
M_STRUCT = lambda: styles.current().structure()
M_DARK   = lambda: styles.current().dark()
M_HAZARD = lambda: styles.current().accent()
M_DECK   = lambda: styles.current().deck()
M_GLASS  = lambda: styles.current().glass()
M_GLAZING = lambda: styles.current().glazing()
# Foliage is lifted well above a natural leaf green: seen THROUGH glass and under
# a dome's own shadow, a realistic dark green renders as near-black.
M_PLANT  = lambda: material("m_plant_bright", "#6fae52", roughness=0.75)
M_LIT    = lambda: styles.current().lit()

# In some languages the STRUCTURE carries the colour; in others it is quiet metal
# and colour appears only as a marking. Builders that draw a frame ask for this.
def M_FRAME():
    s = styles.current()
    return s.accent() if s.accent_is_structural else s.hull()


# ------------------------------------------------------------------ habitat ---

def habitat(location=(0, 0, 0)):
    """
    A geodesic dome on a hull ring. The colony's anchor and the most recognisable
    silhouette in every reference image.
    """
    x, y, z = location
    shade(deck("hab_deck", (x, y, z), 1.22), M_DECK())
    shade(panelled_drum("hab_ring", 1.14, 0.30, panels=16, location=(x, y, z + 0.21)),
          M_SHADE())
    # TALLER. At squash 0.78 with bury 0.40 this rendered as a bun — the references
    # all have domes with real height, which is most of what makes them read as
    # pressure vessels rather than as lids.
    shade(faceted_dome("hab_dome", 1.10, (x, y, z + 0.34), subdivisions=2,
                       squash=1.02, bury=0.30), M_HULL())
    shade(collar("hab_collar", 1.16, 0.36, 0.035, (x, y, z)), M_DARK())
    for i in range(3):
        a = math.radians(-40 + i * 40)
        shade(porthole("hab_port_%d" % i,
                       (x + math.sin(a) * 1.10, y - math.cos(a) * 1.10, z + 0.22)),
              M_LIT())


# --------------------------------------------------------------- greenhouse ---

def greenhouse(location=(0, 0, 0)):
    """
    A glass dome with a garden inside it — trees, beds and a path, all visible
    through the roof.

    REBUILT FROM A BARREL VAULT. The vault worked as hardware but it hid its own
    contents: a low tube with a green strip under it reads as a machine with
    something growing in it, not as a garden. A dome is the image everyone already
    has of a Mars greenhouse, and crucially it has HEADROOM — which means trees,
    and a tree is the single clearest signal that a place is alive.

    The glass is the thinnest, clearest material in the kit. If you cannot see the
    garden through it, the whole structure is pointless.
    """
    x, y, z = location

    # --- foundation ring and a low kerb the glass seats onto ---
    shade(deck("gh_deck", (x, y, z), 1.06, height=0.06), M_DECK())
    shade(panelled_drum("gh_kerb", 1.02, 0.16, panels=18, location=(x, y, z + 0.12)),
          M_HULL())

    # --- the garden, built BEFORE the glass so it is visibly inside it ---
    soil = material("gh_soil", "#4a3524", roughness=0.95)
    for i, (dx, dy, r) in enumerate(((-0.34, 0.22, 0.30), (0.36, -0.10, 0.32),
                                     (0.02, 0.46, 0.24), (-0.10, -0.42, 0.28))):
        bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=r, depth=0.10,
                                            location=(x + dx, y + dy, z + 0.21))
        shade(bpy.context.object, soil)

    # Trees: a trunk and two canopy masses, which is enough to read as a tree at
    # sprite size and much clearer than one sphere on a stick.
    trunk_mat = material("gh_trunk", "#5c452c", roughness=0.9)
    for dx, dy, h, spread in ((-0.34, 0.22, 0.62, 0.30),
                              (0.36, -0.10, 0.74, 0.34),
                              (0.02, 0.46, 0.50, 0.24)):
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.030, depth=h,
                                            location=(x + dx, y + dy, z + 0.26 + h * 0.5))
        shade(bpy.context.object, trunk_mat)
        for lift, scale in ((0.62, 1.0), (0.86, 0.66)):
            bpy.ops.mesh.primitive_ico_sphere_add(
                subdivisions=2, radius=spread * scale,
                location=(x + dx, y + dy, z + 0.26 + h * lift))
            canopy = bpy.context.object
            canopy.scale = (1.0, 1.0, 0.80)
            for poly in canopy.data.polygons:
                poly.use_smooth = False
            shade(canopy, M_PLANT())

    # Low planting, so the floor is not bare between the trees.
    for i in range(9):
        a = i / 9.0 * math.tau
        rr = 0.44 + (i % 3) * 0.16
        bpy.ops.mesh.primitive_ico_sphere_add(
            subdivisions=1, radius=0.085 + (i % 2) * 0.03,
            location=(x + math.cos(a) * rr, y + math.sin(a) * rr, z + 0.24))
        bush = bpy.context.object
        bush.scale = (1.0, 1.0, 0.55)
        for poly in bush.data.polygons:
            poly.use_smooth = False
        shade(bush, M_PLANT())

    # --- the glass dome, last, over the top of all of it ---
    dome = smooth_dome("gh_dome", 1.02, (x, y, z + 0.18), squash=0.94, bury=0.06)
    shade(dome, M_GLAZING())

    # Meridian ribs. Thin — heavy framing would hide the garden the dome exists
    # to show, which is the mistake the vault made.
    for i in range(8):
        a = i / 8.0 * math.pi
        bpy.ops.mesh.primitive_torus_add(
            major_radius=1.02, minor_radius=0.012,
            major_segments=48, minor_segments=6,
            location=(x, y, z + 0.18))
        rib = bpy.context.object
        rib.rotation_euler = (math.radians(90), 0.0, a)
        rib.scale = (1.0, 1.0, 0.94)
        shade(rib, M_FRAME())
    shade(collar("gh_eaves", 1.03, 0.20, 0.022, (x, y, z)), M_FRAME())

    # --- LIGHT THE GARDEN. Sunlight arriving at a low Martian angle barely reaches
    #     the floor of a dome, so the planting rendered as dark shapes in a bowl. A
    #     grow-light inside is both the fix and the truth: a Mars greenhouse is lit,
    #     because 43% of Earth's sunlight will not raise a crop.
    #
    #     POINT LIGHTS WITH ZERO RADIUS, not area lamps. An area lamp is a visible
    #     emissive quad, and setting visible_camera on it did not suppress that —
    #     it rendered as a hard white disc hanging inside the dome, hiding the
    #     garden it was added to reveal. A zero-radius point has no geometry to see.
    for lx, ly, lz, power in ((0.0, 0.0, 0.82, 42.0),
                              (-0.35, -0.40, 0.52, 16.0),
                              (0.40, 0.30, 0.52, 16.0)):
        bpy.ops.object.light_add(type="POINT", location=(x + lx, y + ly, z + lz))
        lamp = bpy.context.object
        lamp.name = "gh_grow_%.0f" % power
        lamp.data.energy = power
        lamp.data.shadow_soft_size = 0.0
        lamp.data.color = (1.0, 0.97, 0.90)

    # --- airlock porch, so there is a way in ---
    shade(panelled_drum("gh_lock", 0.20, 0.34, panels=8,
                        location=(x + 0.94, y - 0.50, z + 0.23)), M_HULL())
    shade(collar("gh_lock_ring", 0.21, 0.40, 0.020, (x + 0.94, y - 0.50, z)), M_DARK())


# -------------------------------------------------------------- life support ---

def life_support(location=(0, 0, 0)):
    """Water plant: two pressure tanks, a manifold, a cooler. Utilitarian on purpose."""
    x, y, z = location
    shade(deck("ls_deck", (x, y, z), 0.92), M_DECK())
    for i, offset in enumerate((-0.40, 0.40)):
        shade(panelled_drum("ls_tank_%d" % i, 0.36, 0.94, panels=10,
                            location=(x + offset, y, z + 0.53)), M_HULL())
        shade(collar("ls_collar_%d" % i, 0.375, 0.96, 0.028, (x + offset, y, z)), M_DARK())
        shade(smooth_dome("ls_cap_%d" % i, 0.36, (x + offset, y, z + 1.00),
                          squash=0.45, bury=0.0), M_SHADE())
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.07, depth=0.80,
                                        location=(x, y, z + 0.72))
    pipe = bpy.context.object
    pipe.rotation_euler = (0, math.radians(90), 0)
    shade(pipe, M_STRUCT())
    shade(box("ls_plate", (x, y - 0.30, z + 0.30), (0.16, 0.02, 0.10)), M_HAZARD())


# ---------------------------------------------------------------- generator ---

def generator(location=(0, 0, 0), panels=3):
    """A solar farm: tilted arrays on a frame. What the dust settles on."""
    x, y, z = location
    shade(deck("gen_deck", (x, y, z), 0.30, height=0.05), M_DECK())
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.075, depth=0.62,
                                        location=(x, y, z + 0.33))
    shade(bpy.context.object, M_STRUCT())
    # A spine, so the arrays read as ONE machine rather than three loose cards.
    shade(box("gen_spine", (x, y, z + 0.62), (1.16, 0.05, 0.035)), M_STRUCT())
    for i in range(panels):
        offset = (i - (panels - 1) * 0.5) * 0.76
        shade(box("gen_frame_%d" % i, (x + offset, y, z + 0.66), (0.35, 0.62, 0.012),
                  rotation=(math.radians(-28), 0, 0)), M_HULL())
        shade(box("gen_cell_%d" % i, (x + offset, y, z + 0.685), (0.32, 0.58, 0.010),
                  rotation=(math.radians(-28), 0, 0)),
              material("m_cell", "#2f4356", roughness=0.18, metallic=0.4))


# --------------------------------------------------------------- comms array ---

def comms_array(location=(0, 0, 0)):
    """A dish on a lattice mast — the prologue's entire objective, made visible."""
    x, y, z = location
    shade(deck("comms_deck", (x, y, z), 0.34), M_DECK())
    for leg in range(3):
        a = leg / 3.0 * math.tau
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=6, radius=0.026, depth=1.55,
            location=(x + math.cos(a) * 0.11, y + math.sin(a) * 0.11, z + 0.80))
        shade(bpy.context.object, M_STRUCT())
    for tier in range(4):
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.11, minor_radius=0.013, major_segments=12, minor_segments=6,
            location=(x, y, z + 0.30 + tier * 0.36))
        shade(bpy.context.object, M_STRUCT())
    dish = smooth_dome("comms_dish", 0.48, (x, y, z + 1.62), squash=0.38, bury=0.0)
    dish.rotation_euler = (math.radians(-34), 0.0, math.radians(30))
    shade(dish, M_HULL())
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.05, radius2=0.02, depth=0.30,
                                    location=(x + 0.15, y - 0.21, z + 1.84))
    horn = bpy.context.object
    horn.rotation_euler = (math.radians(-34), 0.0, math.radians(30))
    shade(horn, M_DARK())


# ------------------------------------------------------------------ workshop ---

def workshop(location=(0, 0, 0)):
    """
    A fabrication hall with a sawtooth roof — north lights over a work floor. The
    sawtooth is what distinguishes it from the habitat at a glance, which is the
    entire job of a silhouette in an isometric base.
    """
    x, y, z = location
    hw, hd = 1.02, 0.70
    shade(box("ws_hall", (x, y, z + 0.32), (hw, hd, 0.32)), M_HULL())
    shade(box("ws_skirt", (x, y, z + 0.05), (hw * 1.03, hd * 1.03, 0.05)), M_DECK())

    for i in range(4):
        offset = (i - 1.5) * 0.50
        shade(box("ws_tooth_%d" % i, (x + offset, y, z + 0.74), (0.22, hd, 0.22),
                  rotation=(0, math.radians(38), 0)), M_SHADE())
        shade(box("ws_light_%d" % i, (x + offset + 0.12, y, z + 0.78), (0.025, hd * 0.94, 0.20),
                  rotation=(0, math.radians(38), 0)), M_LIT())

    shade(box("ws_door", (x, y - hd, z + 0.28), (0.34, 0.03, 0.26)), M_DARK())
    hazard_stripes("ws_marks", (x, y - hd - 0.16, z), (0.34, 0.14, 0.01), count=4)
    for bar in bpy.context.scene.objects:
        if bar.name.startswith("ws_marks"):
            shade(bar, M_HAZARD())


# ---------------------------------------------------------------- laboratory ---

def laboratory(location=(0, 0, 0)):
    """A stacked instrument block with a lit observation cupola. Research reads VERTICAL."""
    x, y, z = location
    shade(deck("lab_deck", (x, y, z), 0.72), M_DECK())
    shade(panelled_drum("lab_lower", 0.60, 0.52, panels=14, location=(x, y, z + 0.32)), M_HULL())
    shade(collar("lab_collar_a", 0.62, 0.58, 0.026, (x, y, z)), M_DARK())
    shade(panelled_drum("lab_upper", 0.44, 0.44, panels=12, location=(x, y, z + 0.82)), M_SHADE())
    shade(collar("lab_collar_b", 0.46, 1.04, 0.024, (x, y, z)), M_DARK())
    shade(smooth_dome("lab_cupola", 0.32, (x, y, z + 1.10), squash=0.85, bury=0.18), M_GLASS())
    for i in range(2):
        shade(porthole("lab_port_%d" % i, (x - 0.30 + i * 0.60, y - 0.52, z + 0.34), 0.07),
              M_LIT())


# ---------------------------------------------------------------- fuel plant ---

def fuel_plant(location=(0, 0, 0)):
    """
    Sabatier reactor: a pressure vessel, a horizontal cryo tank and a vent stack.
    The only structure that vents, which is what makes it legible at a glance.
    """
    x, y, z = location
    shade(deck("fuel_deck", (x, y, z), 0.94), M_DECK())
    shade(panelled_drum("fuel_vessel", 0.42, 1.05, panels=12,
                        location=(x - 0.24, y, z + 0.58)), M_HULL())
    shade(collar("fuel_collar", 0.435, 1.06, 0.03, (x - 0.24, y, z)), M_DARK())

    bpy.ops.mesh.primitive_cylinder_add(vertices=28, radius=0.27, depth=0.92,
                                        location=(x + 0.58, y - 0.18, z + 0.36))
    tank = bpy.context.object
    tank.rotation_euler = (0, math.radians(90), math.radians(18))
    bpy.ops.object.shade_smooth()
    shade(tank, M_SHADE())
    shade(box("fuel_cradle", (x + 0.58, y - 0.18, z + 0.12), (0.34, 0.16, 0.08)), M_STRUCT())

    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.045, depth=1.35,
                                        location=(x - 0.24, y + 0.34, z + 0.68))
    shade(bpy.context.object, M_STRUCT())
    shade(box("fuel_hazard", (x - 0.24, y - 0.44, z + 0.40), (0.18, 0.02, 0.09)), M_HAZARD())


# ----------------------------------------------------------------- infirmary ---

def infirmary(location=(0, 0, 0)):
    """
    A clean low block with a lit clerestory — deliberately the calmest silhouette
    in the kit. It is where people are taken when things have gone wrong.
    """
    x, y, z = location
    hw, hd = 0.54, 0.46
    shade(box("inf_skirt", (x, y, z + 0.04), (hw * 1.05, hd * 1.05, 0.04)), M_DECK())
    shade(box("inf_block", (x, y, z + 0.32), (hw, hd, 0.28)), M_HULL())
    shade(box("inf_clerestory", (x, y, z + 0.66), (hw * 0.82, hd * 0.82, 0.08)), M_LIT())
    shade(box("inf_cap", (x, y, z + 0.78), (hw * 0.96, hd * 0.96, 0.05)), M_SHADE())
    # A cross, in hazard orange — the only signage anywhere on the colony.
    shade(box("inf_cross_v", (x, y - hd - 0.005, z + 0.40), (0.05, 0.012, 0.15)), M_HAZARD())
    shade(box("inf_cross_h", (x, y - hd - 0.005, z + 0.40), (0.15, 0.012, 0.05)), M_HAZARD())


# --------------------------------------------------------- radiation shelter ---

def radiation_shelter(location=(0, 0, 0)):
    """
    Mostly BURIED, because that is how you actually shield a solar event: regolith
    over your head. A berm with a hatch and a vent reads instantly as underground
    beside everything else standing up.
    """
    x, y, z = location
    shade(smooth_dome("shelter_berm", 1.02, (x, y, z + 0.08), squash=0.32, bury=0.08),
          material("m_regolith", MARS_SHADOW, roughness=0.95))
    # A ring of spoil, so it reads as EXCAVATED rather than as a bump in the ground.
    shade(collar("shelter_rim", 1.00, 0.03, 0.07, (x, y, z)),
          material("m_regolith2", "#6a5240", roughness=0.95))

    shade(panelled_drum("shelter_hatch", 0.28, 0.20, panels=8,
                        location=(x + 0.30, y - 0.26, z + 0.30)), M_HULL())
    shade(collar("shelter_hatch_ring", 0.29, 0.40, 0.024, (x + 0.30, y - 0.26, z)), M_DARK())
    shade(box("shelter_mark", (x + 0.30, y - 0.52, z + 0.30), (0.10, 0.012, 0.05)), M_HAZARD())

    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.055, depth=0.44,
                                        location=(x - 0.40, y + 0.22, z + 0.36))
    shade(bpy.context.object, M_STRUCT())


# ------------------------------------------------------------- storage depot ---

def storage_depot(location=(0, 0, 0)):
    """Stacked containers under a canopy. Reads as VOLUME, which is its whole job."""
    x, y, z = location
    hw, hd = 0.48, 0.36
    cw, cd, ch = hw * 0.44, hd * 0.42, 0.17

    shade(box("depot_deck", (x, y, z + 0.04), (hw, hd, 0.04)), M_DECK())
    stack = ((-hw * 0.48, -hd * 0.46, 0.08 + ch, HULL),
             (hw * 0.48, -hd * 0.46, 0.08 + ch, HULL_SHADE),
             (-hw * 0.48, hd * 0.46, 0.08 + ch, HULL_SHADE),
             (hw * 0.48, hd * 0.46, 0.08 + ch, HULL),
             (0.0, 0.0, 0.08 + ch * 3.2, HULL))
    for i, (dx, dy, dz, col) in enumerate(stack):
        shade(box("depot_crate_%d" % i, (x + dx, y + dy, z + dz), (cw, cd, ch)),
              material("m_crate_%d" % i, col, roughness=0.65))
        shade(box("depot_seam_%d" % i, (x + dx, y + dy, z + dz), (cw * 1.02, cd * 1.02, 0.012)),
              M_DARK())
    shade(box("depot_flash", (x + hw * 0.48, y - hd * 0.46, z + 0.08 + ch),
              (cw * 0.30, cd * 1.03, 0.05)), M_HAZARD())

    shade(box("depot_canopy", (x, y, z + 0.96), (hw * 1.08, hd * 1.08, 0.025)), M_SHADE())
    for sx in (-1, 1):
        for sy in (-1, 1):
            bpy.ops.mesh.primitive_cylinder_add(
                vertices=8, radius=0.028, depth=0.94,
                location=(x + sx * hw * 1.02, y + sy * hd * 1.02, z + 0.48))
            shade(bpy.context.object, M_STRUCT())


# ---------------------------------------------------------------- vehicle bay ---

def vehicle_bay(location=(0, 0, 0)):
    """
    A pressurised garage with an open mouth and a marked apron. The open door
    matters: this is the module that lets vehicles exist, so it should look like a
    way OUT.
    """
    x, y, z = location
    shade(barrel_vault("bay_vault", 0.64, 1.5, (x, y, z + 0.34), bury=0.32), M_HULL())
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.65, depth=0.07,
                                        location=(x, y + 0.76, z + 0.34 - 0.64 * 0.32))
    back = bpy.context.object
    back.rotation_euler = (math.radians(90), 0, 0)
    shade(back, M_SHADE())
    # A lip around the mouth, so the opening reads as a door and not a cut face.
    bpy.ops.mesh.primitive_torus_add(major_radius=0.65, minor_radius=0.035,
                                     major_segments=32, minor_segments=8,
                                     location=(x, y - 0.76, z + 0.34 - 0.64 * 0.32))
    lip = bpy.context.object
    lip.rotation_euler = (math.radians(90), 0, 0)
    shade(lip, M_DARK())

    shade(box("bay_apron", (x, y - 1.16, z + 0.02), (0.64, 0.42, 0.02)), M_DECK())
    for bar in hazard_stripes("bay_marks", (x, y - 1.16, z + 0.02), (0.60, 0.38, 0.01), count=4):
        shade(bar, M_HAZARD())


BUILDERS = {
    "Generator": generator,
    "LifeSupport": life_support,
    "Habitat": habitat,
    "Greenhouse": greenhouse,
    "Workshop": workshop,
    "Laboratory": laboratory,
    "FuelPlant": fuel_plant,
    "CommsArray": comms_array,
    "Infirmary": infirmary,
    "RadiationShelter": radiation_shelter,
    "StorageDepot": storage_depot,
    "VehicleBay": vehicle_bay,
}
