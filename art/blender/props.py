"""
Everything that is not a building: vehicles, cargo, and people.

    imported by build_variants.py

WHY ASTRONAUTS ARE HERE AT ALL. GAME-PLAN §4 took crew off the critical path —
they live in inspection panels, not as sprites in the base view. That still holds
for the SIMULATION's crew. But a suited figure standing beside a dome is the only
thing in any of these renders that says how big a dome is, and without one the
whole colony floats at an unreadable scale. They are set dressing and a unit of
measure, not simulated characters.
"""
import bpy
import math
import sys
import os

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import styles
from kit import shade, box, deck, collar, panelled_drum, smooth_dome, barrel_vault, material


def _S():
    return styles.current()


# ------------------------------------------------------------------- vehicles ---

def rover(location=(0, 0, 0)):
    """
    Pressurised rover: a long low hull riding high on six outboard wheels.

    THE FIRST VERSION LOOKED LIKE A WOODEN TOY TRUCK, and the reason was
    proportion, not detail. It had a tall boxy cabin sitting on small wheels tucked
    underneath — which is the silhouette of a lorry. What makes a rover read as a
    rover is the opposite of a truck:

      * the hull is LONG and LOW, and rounded, because it is a pressure vessel
      * the wheels are LARGE relative to the body and stand OUTBOARD of it on
        rocker arms, instead of hiding under the bodywork
      * there is obvious GROUND CLEARANCE — you can see daylight under the hull,
        which is the whole point of a vehicle built for boulders
      * the glass is a big canted wraparound at the front, not a window in a wall

    Every real Mars rover has used a rocker arrangement, and that outboard-wheel
    silhouette is what the eye recognises.
    """
    x, y, z = location
    s = _S()
    hull_z = z + 0.42          # the hull rides high; the clearance is the character

    # --- the pressure hull: a capsule lying along X, not a box ---
    bpy.ops.mesh.primitive_cylinder_add(vertices=28, radius=0.24, depth=0.98,
                                        location=(x - 0.04, y, hull_z))
    body = bpy.context.object
    body.name = "rov_hull"
    body.rotation_euler = (0, math.radians(90), 0)
    bpy.ops.object.shade_smooth()
    shade(body, s.hull())
    for end, rad in ((-0.53, 0.24), (0.45, 0.24)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=rad,
                                             location=(x - 0.04 + end, y, hull_z))
        cap = bpy.context.object
        bpy.ops.object.shade_smooth()
        shade(cap, s.hull())

    # --- canted windscreen, SET INTO the nose rather than stuck on it ---
    # The first attempt was a box wider than the hull at an angle, which poked out
    # of the front as two glass shards.
    shade(box("rov_glass", (x - 0.47, y, hull_z + 0.05), (0.10, 0.175, 0.105),
              rotation=(0, math.radians(-22), 0)), s.glass())

    # --- roof deck: a radiator panel INSET on the hull, and a whip antenna ---
    # Sized under the hull radius, or it overhangs and reads as a detached slab.
    shade(box("rov_roof", (x - 0.04, y, hull_z + 0.225), (0.30, 0.155, 0.016)),
          s.hull_shade())
    bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.008, depth=0.30,
                                        location=(x + 0.26, y + 0.12, hull_z + 0.40))
    shade(bpy.context.object, s.dark())

    # --- rear airlock: a flush hatch on the back cap, so it reads as a thing you
    #     get OUT of. Previously a torus ringing the nose, which looked like a
    #     collar somebody had left on the wrong end.
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.135, depth=0.035,
                                        location=(x + 0.60, y, hull_z))
    hatch = bpy.context.object
    hatch.rotation_euler = (0, math.radians(90), 0)
    shade(hatch, s.hull_shade())
    bpy.ops.mesh.primitive_torus_add(major_radius=0.145, minor_radius=0.016,
                                     major_segments=24, minor_segments=8,
                                     location=(x + 0.605, y, hull_z))
    ring = bpy.context.object
    ring.rotation_euler = (0, math.radians(90), 0)
    shade(ring, s.dark())
    shade(box("rov_stripe", (x + 0.20, y - 0.24, hull_z + 0.02), (0.10, 0.015, 0.05)),
          s.accent())

    # --- chassis spine, kept NARROW so the clearance stays visible ---
    shade(box("rov_spine", (x, y, z + 0.24), (0.52, 0.055, 0.035)), s.structure())

    # --- six wheels, outboard on rocker arms ---
    for sx in (-0.40, 0.02, 0.44):
        for sy in (-1, 1):
            hub_y = y + sy * 0.34
            bpy.ops.mesh.primitive_cylinder_add(vertices=22, radius=0.185, depth=0.115,
                                                location=(x + sx, hub_y, z + 0.185))
            wheel = bpy.context.object
            wheel.name = "rov_wheel"
            wheel.rotation_euler = (math.radians(90), 0, 0)
            shade(wheel, s.dark())
            # Pale hub, so a dark wheel still reads against dark ground.
            bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.075, depth=0.125,
                                                location=(x + sx, hub_y, z + 0.185))
            hub = bpy.context.object
            hub.rotation_euler = (math.radians(90), 0, 0)
            shade(hub, s.hull_shade())

            # The rocker arm reaching out from the spine to the hub.
            bpy.ops.mesh.primitive_cylinder_add(
                vertices=8, radius=0.022, depth=0.30,
                location=(x + sx, y + sy * 0.19, z + 0.215))
            arm = bpy.context.object
            arm.rotation_euler = (math.radians(90), 0, 0)
            shade(arm, s.structure())


def hopper(location=(0, 0, 0)):
    """
    Suborbital hopper: a stubby lander on four splayed legs, engines beneath.

    Reads as a THING THAT FLIES, which the rover must not — that distinction is
    the entire point of the second vehicle tier.
    """
    x, y, z = location
    shade(panelled_drum("hop_body", 0.34, 0.62, panels=10, location=(x, y, z + 0.62)),
          _S().hull())
    shade(smooth_dome("hop_nose", 0.34, (x, y, z + 0.93), squash=0.7, bury=0.0), _S().hull())
    shade(collar("hop_collar", 0.35, 0.62, 0.028, (x, y, z)), _S().dark())
    shade(box("hop_window", (x, y - 0.33, z + 0.86), (0.11, 0.02, 0.07)), _S().glass())

    for i in range(4):
        a = (i + 0.5) / 4.0 * math.tau
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=8, radius=0.028, depth=0.62,
            location=(x + math.cos(a) * 0.30, y + math.sin(a) * 0.30, z + 0.30))
        leg = bpy.context.object
        leg.rotation_euler = (math.radians(20) * math.sin(a), math.radians(20) * math.cos(a), 0)
        shade(leg, _S().structure())
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=12, radius=0.075, depth=0.04,
            location=(x + math.cos(a) * 0.40, y + math.sin(a) * 0.40, z + 0.02))
        shade(bpy.context.object, _S().dark())

    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.16, radius2=0.09, depth=0.20,
                                    location=(x, y, z + 0.22))
    bell = bpy.context.object
    bell.rotation_euler = (math.radians(180), 0, 0)
    shade(bell, _S().dark())


# ----------------------------------------------------------------- cargo drop ---

def supply_pod(location=(0, 0, 0)):
    """
    A cargo pod Earth aimed at you, sitting where it came down: scorched blunt
    base, crumpled airbag ring, hatch already open.

    THE OPEN HATCH MATTERS. A sealed pod is a delivery; an open one is a pod
    somebody has already walked out to and emptied, which is the actual story of
    every supply drop in the game.
    """
    x, y, z = location
    shade(smooth_dome("pod_shell", 0.42, (x, y, z + 0.30), squash=0.82, bury=0.30),
          _S().hull())
    shade(collar("pod_ring", 0.43, 0.16, 0.055, (x, y, z)), _S().dark())
    shade(box("pod_hatch", (x + 0.34, y - 0.26, z + 0.30), (0.02, 0.15, 0.13),
              rotation=(0, 0, math.radians(-38))), _S().hull_shade())
    shade(box("pod_flash", (x, y - 0.42, z + 0.30), (0.11, 0.02, 0.05)), _S().accent())

    # Scorching on the base, and the pad it crushed on landing.
    shade(deck("pod_scorch", (x, y, z), 0.52, height=0.03),
          material("pod_scorch_mat", "#4a3a30", roughness=0.95))
    for i in range(3):
        a = i / 3.0 * math.tau + 0.6
        shade(box("pod_debris_%d" % i,
                  (x + math.cos(a) * 0.62, y + math.sin(a) * 0.62, z + 0.03),
                  (0.07, 0.05, 0.03), rotation=(0, 0, a)), _S().hull_shade())


# ------------------------------------------------------------------ astronauts ---

def astronaut(location=(0, 0, 0), facing=0.0, arm_raise=0.0):
    """
    A suited figure, roughly 1.8 m tall in kit units.

    THE ONLY UNIT OF SCALE IN ANY OF THESE RENDERS. Without a person beside it a
    dome could be four metres across or forty, and every earlier sheet had exactly
    that problem.

    Proportioned like a suit rather than like a snowman: the first pass was a
    single leg column under a box with a ball on top, and read as a chess piece.
    A pressure suit's silhouette is bulky torso, small head, visible pack, and legs
    slightly apart — that is what survives at sprite size, so that is what this is.
    """
    x, y, z = location
    s = _S()
    suit = material("suit_white", "#eceae4", roughness=0.55)
    joint = material("suit_joint", "#c9c5bc", roughness=0.7)
    visor = material("suit_visor", "#2a2f33", roughness=0.10, metallic=0.8)

    # Legs, apart. One column reads as a plinth, two read as a person standing.
    for side in (-1, 1):
        # Bulky. A pressure suit has no thin limbs, and at 0.042 these read as
        # a wire armature rather than as somebody wearing several layers.
        bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.056, depth=0.34,
                                            location=(x + side * 0.062, y, z + 0.18))
        shade(bpy.context.object, suit)
        shade(box("ast_boot", (x + side * 0.062, y - 0.014, z + 0.026),
                  (0.062, 0.072, 0.026)), s.dark())

    # Torso: wider at the shoulders than the waist.
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.098, depth=0.28,
                                        location=(x, y, z + 0.49))
    torso = bpy.context.object
    torso.scale = (1.0, 0.74, 1.0)
    shade(torso, suit)
    shade(box("ast_shoulders", (x, y, z + 0.60), (0.115, 0.072, 0.035)), joint)

    # Life-support pack, and the accent stripe that ties the crew to the palette.
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.072, depth=0.22,
                                        location=(x, y + 0.088, z + 0.50))
    pack = bpy.context.object
    pack.scale = (1.0, 0.62, 1.0)
    shade(pack, s.hull_shade())
    shade(box("ast_stripe", (x, y - 0.075, z + 0.50), (0.028, 0.006, 0.085)), s.accent())

    # Arms, hanging slightly out from the body as a pressurised suit forces them to.
    for side in (-1, 1):
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=10, radius=0.040, depth=0.26,
            location=(x + side * 0.125, y, z + 0.46))
        arm = bpy.context.object
        arm.rotation_euler = (0, math.radians(side * (13 + arm_raise * 52)), 0)
        shade(arm, suit)

    # Neck ring, then a helmet SMALLER than the shoulders.
    shade(collar("ast_neck", 0.055, 0.645, 0.014, (x, y, z)), joint)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=22, ring_count=14, radius=0.078,
                                         location=(x, y, z + 0.715))
    helm = bpy.context.object
    bpy.ops.object.shade_smooth()
    shade(helm, suit)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=22, ring_count=14, radius=0.079,
                                         location=(x, y - 0.016, z + 0.715))
    vis = bpy.context.object
    vis.scale = (0.82, 0.60, 0.66)
    bpy.ops.object.shade_smooth()
    shade(vis, visor)


def crew_pair(location=(0, 0, 0)):
    """Two figures, one gesturing. A group reads as PEOPLE where one reads as a prop."""
    x, y, z = location
    astronaut((x - 0.16, y - 0.05, z), facing=0.5)
    astronaut((x + 0.17, y + 0.08, z), facing=-0.7, arm_raise=0.7)


PROPS = {
    "Rover": rover,
    "Hopper": hopper,
    "SupplyPod": supply_pod,
    "Crew": crew_pair,
}
