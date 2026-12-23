"""
Renders the map's Mars surface plates. Pure Python — no Blender.

    python3 art/blender/build_plates.py

WHY NOT BLENDER. The plate is a top-down shaded heightfield, and that is exactly
what a normal-and-light dot product produces directly. Going through Blender meant
a displaced mesh, a Cycles render and several minutes per plate for a picture the
same maths makes in under a second, with none of the control. Blender still builds
everything with real geometry and real materials; a lit heightmap is not that.

Each landing site gets its own ground, matching GAME-PLAN §3's table: Hellas is a
battered impact basin, Valles is cut by rifts, Tharsis is smooth volcanic flank,
Utopia is dusty northern plain.

Output: art/terrain/plate_<site>.png
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import heightfield

OUT_DIR = os.path.normpath(os.path.join(HERE, "..", "terrain"))
SIZE = 1400

# Sampled from the orbital Mars reference in art/inspiration/, same ramp the
# module kit uses. Mars separates ground by albedo inside one narrow warm band.
DUST_BRIGHT = np.array([0xbe, 0x7c, 0x44], dtype=np.float32)
DUST        = np.array([0xa6, 0x6f, 0x42], dtype=np.float32)
ROCK        = np.array([0x69, 0x4f, 0x39], dtype=np.float32)
SHADOW      = np.array([0x55, 0x43, 0x31], dtype=np.float32)

SITES = [
    dict(key="utopia",  seed=101, relief=0.85, craters=0.55,  canyons=0, streaks=150,
         wind=22.0, tint=1.02),
    dict(key="hellas",  seed=202, relief=1.25, craters=1.15,  canyons=0, streaks=70,
         wind=-14.0, tint=0.94),
    dict(key="valles",  seed=303, relief=1.60, craters=0.35, canyons=4, streaks=50,
         wind=8.0, tint=0.90),
    dict(key="tharsis", seed=404, relief=1.15, craters=0.22, canyons=1, streaks=95,
         wind=40.0, tint=0.97),
]


def shade(height, albedo, tint):
    """
    Lit from a low sun, which is the only reason relief is visible from directly
    overhead: at high sun nothing casts, and the plate renders flat.
    """
    # Exaggerate the gradient — the heightfield is normalised to 0..1 over a plate
    # tens of kilometres across, so its true slopes are far too gentle to shade.
    # A LARGE EXAGGERATION, because np.gradient measures slope PER PIXEL: a landform
    # spanning hundreds of pixels has almost no per-pixel change, and at the original
    # 5.6 only the crater rims — which are locally steep — showed at all. The terrain
    # itself rendered dead flat.
    gy, gx = np.gradient(height.astype(np.float32) * 118.0)
    lx, ly, lz = -0.60, -0.54, 0.59
    inv = 1.0 / np.sqrt(gx * gx + gy * gy + 1.0)
    lam = np.clip((-gx * lx - gy * ly + lz) * inv, 0.0, 1.0)

    # Ambient floor, because a shadowed slope on Mars is lit by a bright dusty sky
    # rather than falling to black.
    lam = 0.30 + 0.78 * lam

    # A SMOOTH RAMP, not a branch. The first version picked between a dark ramp and
    # a bright one with np.where at the midpoint, which posterised the whole plate
    # into two tones and buried the craters in speckle. Interpolating continuously
    # through four stops keeps the albedo variation subtle, which is also what Mars
    # actually looks like — the rover photograph is remarkably low-contrast.
    a = np.clip(albedo, 0.0, 1.0)
    # Compress toward the middle: the raw field clips at both ends and blotches.
    a = 0.5 + (a - 0.5) * 0.62

    # DUST SETTLES, ROCK IS EXPOSED. Steep ground is darker because dust slides off
    # it — which is both true and the thing that makes an escarpment read as rock
    # rather than as a shaded slope of the same dust as everywhere else.
    steep = np.clip(np.sqrt(gx * gx + gy * gy) * 0.75, 0.0, 1.0)
    a = np.clip(a - steep * 0.30, 0.0, 1.0)

    # Weighted toward the bright end. Centring the ramp on rock made the whole
    # plate read as wet soil; Mars is a DUSTY planet and most of its surface sits at
    # the bright end of its own narrow range.
    stops = np.array([0.0, 0.26, 0.56, 1.0], dtype=np.float32)
    ramp = np.stack([SHADOW, ROCK, DUST, DUST_BRIGHT])
    base = np.empty(a.shape + (3,), dtype=np.float32)
    for c in range(3):
        base[..., c] = np.interp(a, stops, ramp[:, c])

    rgb = base * lam[..., None] * tint * 1.18
    return np.clip(rgb, 0, 255).astype(np.uint8)


def build():
    os.makedirs(OUT_DIR, exist_ok=True)
    for site in SITES:
        height, albedo = heightfield.generate(
            SIZE, seed=site["seed"], relief=site["relief"],
            crater_density=site["craters"], canyons=site["canyons"],
            streaks=site["streaks"], wind_angle=site["wind"])

        img = Image.fromarray(shade(height, albedo, site["tint"]))
        # A touch of blur, then sharpen: it knocks the per-pixel gradient noise off
        # the shading without softening the crater rims, which are the whole point.
        img = img.filter(ImageFilter.GaussianBlur(0.6))
        img = img.filter(ImageFilter.UnsharpMask(radius=2, percent=55, threshold=3))

        path = os.path.join(OUT_DIR, "plate_%s.png" % site["key"])
        img.save(path)
        print("PLATE %s  %dx%d" % (path, img.width, img.height))
    print("PLATES DONE")


build()
