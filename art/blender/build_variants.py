"""
Renders the whole kit in every design language, for side-by-side comparison.

    blender --background --python art/blender/build_variants.py

The GEOMETRY IS IDENTICAL across variants and only the style changes, so the
comparison is about the design language rather than about which variant happened
to get the nicer shapes.

Output: art/sprites/<style>/…  plus a scale reference render per style.
"""
import bpy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)

import styles
from kit import clear_scene, isometric_camera, mars_light, configure_render
from modules import BUILDERS
from props import PROPS, astronaut

OUT_ROOT = os.path.normpath(os.path.join(HERE, "..", "sprites"))
SPRITE_SCALE = 4.2
SPRITE_PX = 460
SAMPLES = 90          # glass transmission needs more rays than opaque hull did


def render_one(name, builder, out_dir, scale=SPRITE_SCALE, with_scale_figure=False):
    clear_scene()

    bpy.ops.mesh.primitive_plane_add(size=8.0, location=(0, 0, 0))
    catcher = bpy.context.object
    catcher.is_shadow_catcher = True

    builder((0.0, 0.0, 0.0))

    # A figure beside the building, so the sprite states its own size.
    if with_scale_figure:
        astronaut((1.35, -0.55, 0.0), facing=0.4)

    isometric_camera(target=(0.0, 0.0, 0.55), scale=scale)
    mars_light()
    configure_render(os.path.join(out_dir, "%s.png" % name),
                     resolution=SPRITE_PX, samples=SAMPLES, transparent=True)
    bpy.ops.render.render(write_still=True)


def build():
    for style in styles.STYLES:
        styles.use(style)
        out_dir = os.path.join(OUT_ROOT, style.key)
        os.makedirs(out_dir, exist_ok=True)

        for name in sorted(BUILDERS):
            render_one(name, BUILDERS[name], out_dir)
            print("VARIANT %s/%s" % (style.key, name))

        # Props are smaller than buildings, so they get a tighter frame — but a
        # DECLARED one, not a fitted one, or they would lose their true proportion.
        for name in sorted(PROPS):
            render_one(name, PROPS[name], out_dir, scale=2.1)
            print("VARIANT %s/%s" % (style.key, name))

        # One render per style with a figure for scale, on the biggest structure.
        render_one("_scale", BUILDERS["Habitat"], out_dir, scale=5.0,
                   with_scale_figure=True)
        print("VARIANT %s/_scale" % style.key)

    print("VARIANTS DONE")


build()
