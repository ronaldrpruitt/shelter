"""
Renders every module type as an individual isometric sprite, plus a contact sheet.

    blender --background --python art/blender/build_modules.py

WHY SPRITES AND NOT ONE BIG SCENE. Unity composites the base view from live colony
state — which modules exist, how many, where — so it needs each building as its own
transparent image on a SHARED projection and a SHARED scale. Render them together
and you get one picture of one arrangement, which is a poster, not a kit.

Output: art/sprites/module_<Type>.png  and  art/sprites/_sheet.png
"""
import bpy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)

from kit import (MARS_MID, material, clear_scene, shade, mars_ground,
                 isometric_camera, mars_light, configure_render)
from modules import BUILDERS

OUT_DIR = os.path.normpath(os.path.join(HERE, "..", "sprites"))

# ONE SCALE FOR EVERY SPRITE. If each module were framed to fit, a comms mast and a
# storage depot would come out the same size on screen and the base would have no
# sense of proportion at all.
SPRITE_SCALE = 4.2
SPRITE_PX = 512


def render_module(name, builder):
    clear_scene()

    # A SHADOW CATCHER, not a lump of terrain.
    #
    # The first pass put a displaced 6-unit ground patch under each module, which
    # rendered as a lopsided mound with hard diagonal edges in every single sprite —
    # and worse, baked the sky into the image so nothing could be composited. The
    # base view supplies the terrain; a sprite needs its CONTACT SHADOW and nothing
    # else, over transparency.
    bpy.ops.mesh.primitive_plane_add(size=8.0, location=(0, 0, 0))
    catcher = bpy.context.object
    catcher.name = "ShadowCatcher"
    catcher.is_shadow_catcher = True

    builder((0.0, 0.0, 0.0))

    isometric_camera(target=(0.0, 0.0, 0.55), scale=SPRITE_SCALE)
    mars_light()

    path = os.path.join(OUT_DIR, "module_%s.png" % name)
    configure_render(path, resolution=SPRITE_PX, samples=72, transparent=True)
    bpy.ops.render.render(write_still=True)
    print("SPRITE: %s" % path)


def build():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name in sorted(BUILDERS):
        render_module(name, BUILDERS[name])
    print("SPRITES DONE: %d" % len(BUILDERS))


build()
