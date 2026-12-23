"""
Builds the colony's exterior base view — the screen the game has been missing.

    blender --background --python art/blender/build_exterior.py

GAME-PLAN.md §4 decided this: an exterior isometric view of the colony on Martian
terrain, modules as objects connected by corridors, with detail in tap-through
inspection panels rather than in animated crew. This is the first proof that the
kit can produce it.

Output: art/renders/exterior_base.png
"""
import bpy
import math
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import (CREAM, TEAL, BRASS, RUST, DARKMET, AMBER,
                 MARS_DUST, MARS_MID, MARS_ROCK, MARS_SHADOW,
                 material, clear_scene, shade, fluted_drum, stepped_plinth,
                 brass_band, corridor, mars_ground, isometric_camera,
                 mars_light, configure_render, buried_dome, barrel_vault)

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "renders", "exterior_base.png"))


def habitat(location):
    """
    A pressurised dome on a stepped plinth — the colony's anchor, so it carries
    the most deco: fluting, a brass band, and a crown.
    """
    x, y, z = location
    parts = stepped_plinth("hab_plinth", 1.15, steps=3, location=(x, y, z))
    for p in parts:
        shade(p, material("m_plinth", MARS_SHADOW, roughness=0.9))

    dome = buried_dome("hab_dome", 1.15, (x, y, z + 0.66), squash=0.80, bury=0.42)
    shade(dome, material("m_cream", CREAM, roughness=0.55))

    drum = fluted_drum("hab_drum", 1.18, 0.34, flutes=28,
                       location=(x, y, z + 0.30))
    shade(drum, material("m_teal", TEAL, roughness=0.6))

    band = brass_band("hab_band", 1.20, 0.50, thickness=0.035, location=(x, y, z))
    shade(band, material("m_brass", BRASS, roughness=0.35, metallic=0.85))
    return dome


def solar_array(location, panels=3):
    """Tilted collectors on a mast. The thing the dust actually settles on."""
    x, y, z = location
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.09, depth=0.85,
                                        location=(x, y, z + 0.42))
    mast = bpy.context.object
    mast.name = "solar_mast"
    shade(mast, material("m_darkmet", DARKMET, roughness=0.5, metallic=0.6))

    for i in range(panels):
        offset = (i - (panels - 1) * 0.5) * 0.78
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x + offset, y, z + 0.86))
        panel = bpy.context.object
        panel.name = "solar_panel_%d" % i
        panel.scale = (0.34, 0.62, 0.022)
        panel.rotation_euler = (math.radians(-26), 0, 0)
        shade(panel, material("m_panel", "#2b3a4a", roughness=0.22, metallic=0.35))

        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(x + offset, y, z + 0.84))
        frame = bpy.context.object
        frame.name = "solar_frame_%d" % i
        frame.scale = (0.37, 0.65, 0.012)
        frame.rotation_euler = (math.radians(-26), 0, 0)
        shade(frame, material("m_brass", BRASS, roughness=0.35, metallic=0.85))


def greenhouse(location):
    """A barrel vault, glazed and warmly lit — the one structure that glows."""
    x, y, z = location
    angle = math.radians(20)

    vault = barrel_vault("gh_vault", 0.62, 2.2, (x, y, z + 0.30),
                         rotation_z=angle, bury=0.30)
    shade(vault, material("m_glass", "#8fb89a", roughness=0.15, emission=0.45))

    # Ribs placed along the vault's OWN axis. The first version placed them with a
    # hand-written trig expression that did not match the vault's rotation, and
    # they came out as loose ribbons floating beside it.
    axis_x = -math.sin(angle)
    axis_y = math.cos(angle)
    for i in range(5):
        along = (i - 2) * 0.48
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.635, minor_radius=0.032,
            major_segments=32, minor_segments=8,
            location=(x + axis_x * along, y + axis_y * along, z + 0.30 - 0.62 * 0.30))
        rib = bpy.context.object
        rib.name = "gh_rib_%d" % i
        rib.rotation_euler = (math.radians(90), 0.0, angle)
        shade(rib, material("m_cream", CREAM, roughness=0.55))

    # End caps, so it reads as sealed rather than as an open trough.
    for end in (-1, 1):
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=32, radius=0.63, depth=0.06,
            location=(x + axis_x * 1.13 * end, y + axis_y * 1.13 * end,
                      z + 0.30 - 0.62 * 0.30))
        cap = bpy.context.object
        cap.name = "gh_cap_%d" % end
        cap.rotation_euler = (math.radians(90), 0.0, angle)
        shade(cap, material("m_cream", CREAM, roughness=0.55))


def reclaimer(location):
    """Water plant: squat tanks and pipework. Utilitarian on purpose."""
    x, y, z = location
    for i, offset in enumerate((-0.34, 0.34)):
        drum = fluted_drum("rec_tank_%d" % i, 0.34, 0.86, flutes=16,
                           location=(x + offset, y, z + 0.43))
        shade(drum, material("m_rust", RUST, roughness=0.7))
    cap = brass_band("rec_band", 0.36, 0.80, thickness=0.03, location=(x - 0.34, y, z))
    shade(cap, material("m_brass", BRASS, roughness=0.35, metallic=0.85))
    cap2 = brass_band("rec_band2", 0.36, 0.80, thickness=0.03, location=(x + 0.34, y, z))
    shade(cap2, material("m_brass", BRASS, roughness=0.35, metallic=0.85))


def comms_mast(location):
    """A dish on a lattice mast — the prologue's whole objective, made visible."""
    x, y, z = location
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.20, radius2=0.07, depth=1.5,
                                    location=(x, y, z + 0.75))
    mast = bpy.context.object
    mast.name = "comms_mast"
    shade(mast, material("m_darkmet", DARKMET, roughness=0.5, metallic=0.6))

    dish = buried_dome("comms_dish", 0.46, (x, y, z + 1.58), squash=0.42, bury=0.0)
    dish.rotation_euler = (math.radians(-32), 0.0, math.radians(30))
    shade(dish, material("m_cream", CREAM, roughness=0.5))


def landing_pad(location):
    """Where Earth's pods come down. A chevron ring, deco's other loop motif."""
    x, y, z = location
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=1.05, depth=0.07,
                                        location=(x, y, z + 0.035))
    pad = bpy.context.object
    pad.name = "pad"
    shade(pad, material("m_darkmet", DARKMET, roughness=0.8))

    for i in range(12):
        a = i / 12.0 * math.tau
        bpy.ops.mesh.primitive_cube_add(
            size=1.0, location=(x + math.cos(a) * 0.86, y + math.sin(a) * 0.86, z + 0.08))
        chevron = bpy.context.object
        chevron.name = "pad_chevron_%d" % i
        chevron.scale = (0.10, 0.028, 0.012)
        chevron.rotation_euler = (0, 0, a)
        shade(chevron, material("m_amber", AMBER, roughness=0.4, emission=0.6))


def build():
    clear_scene()

    ground = mars_ground(size=44.0)
    shade(ground, material("m_mars", MARS_MID, roughness=0.95))

    # Laid out as a real base would be: the hab central, power upwind of nothing in
    # particular but clear of the dome's shadow, greenhouse and water adjacent
    # because they share a loop, comms out on its own high ground.
    habitat((0.0, 0.0, 0.0))
    greenhouse((2.6, -0.6, 0.0))
    reclaimer((-2.4, -1.1, 0.0))
    solar_array((-1.2, 2.9, 0.0))
    comms_mast((3.4, 2.6, 0.0))
    landing_pad((-3.6, 2.2, 0.0))

    links = [
        ((0.0, 0.0), (2.6, -0.6)),
        ((0.0, 0.0), (-2.4, -1.1)),
        ((0.0, 0.0), (-1.2, 2.9)),
    ]
    for i, (a, b) in enumerate(links):
        tube = corridor("link_%d" % i, (a[0], a[1], 0.34), (b[0], b[1], 0.34), radius=0.20)
        shade(tube, material("m_cream", CREAM, roughness=0.6))

    # Centred on the built area, which sits slightly off the origin.
    isometric_camera(target=(0.0, 0.9, 0.7), scale=10.5)
    mars_light()
    configure_render(OUT, resolution=1400, samples=110)
    bpy.ops.render.render(write_still=True)
    print("EXTERIOR WRITTEN: " + OUT)


build()
