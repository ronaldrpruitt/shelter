"""
Generates Mars heightmaps and albedo maps as images, for Blender to displace with.

    imported by build_terrain.py

WHY NOT BLENDER'S PROCEDURAL TEXTURES. They were tried first and the result looked
like tree bark: a Voronoi displacement makes CELLS, and Mars is not cellular. What
Mars actually has is a smooth dusty plain punctuated by circular craters with
raised rims, plus wind streaks trailing from obstacles — none of which any stock
noise node produces. Drawing the heightfield directly gives control over the one
thing that makes a Mars surface recognisable: real crater profiles.
"""
import math
import numpy as np


def _fbm(shape, rng, octaves=7, persistence=0.52, base_scale=3.0):
    """Fractal noise, built by summing smoothed random fields at halving scales."""
    h, w = shape
    total = np.zeros(shape, dtype=np.float32)
    amplitude = 1.0
    norm = 0.0
    scale = base_scale

    for _ in range(octaves):
        gh, gw = max(2, int(scale)), max(2, int(scale))
        grid = rng.random((gh, gw)).astype(np.float32)

        # Bilinear upsample of the coarse grid to full size.
        ys = np.linspace(0, gh - 1, h, dtype=np.float32)
        xs = np.linspace(0, gw - 1, w, dtype=np.float32)
        y0 = np.floor(ys).astype(int); y1 = np.minimum(y0 + 1, gh - 1)
        x0 = np.floor(xs).astype(int); x1 = np.minimum(x0 + 1, gw - 1)
        fy = (ys - y0)[:, None]; fx = (xs - x0)[None, :]
        # Smoothstep the interpolation, or the octaves show as a visible lattice.
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)

        top = grid[np.ix_(y0, x0)] * (1 - fx) + grid[np.ix_(y0, x1)] * fx
        bot = grid[np.ix_(y1, x0)] * (1 - fx) + grid[np.ix_(y1, x1)] * fx
        total += (top * (1 - fy) + bot * fy) * amplitude

        norm += amplitude
        amplitude *= persistence
        scale *= 2.0

    return total / max(norm, 1e-6)


def _value_noise(shape, rng, cells):
    """One octave of smooth value noise at a given cell count."""
    h, w = shape
    gh, gw = max(2, int(cells)), max(2, int(cells))
    grid = rng.random((gh, gw)).astype(np.float32)

    ys = np.linspace(0, gh - 1, h, dtype=np.float32)
    xs = np.linspace(0, gw - 1, w, dtype=np.float32)
    y0 = np.floor(ys).astype(int); y1 = np.minimum(y0 + 1, gh - 1)
    x0 = np.floor(xs).astype(int); x1 = np.minimum(x0 + 1, gw - 1)
    fy = (ys - y0)[:, None]; fx = (xs - x0)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)

    top = grid[np.ix_(y0, x0)] * (1 - fx) + grid[np.ix_(y0, x1)] * fx
    bot = grid[np.ix_(y1, x0)] * (1 - fx) + grid[np.ix_(y1, x1)] * fx
    return top * (1 - fy) + bot * fy


def _box_blur(arr, radius):
    """
    Separable box blur over a float field, by summed-area table.

    Written here rather than reached for from Pillow, which refuses to gaussian-blur
    a float image, and from SciPy, which is not a dependency. Three passes of a box
    approximate a gaussian closely enough for terrain.
    """
    if radius < 1:
        return arr
    out = arr.astype(np.float32)
    for _ in range(3):
        for axis in (0, 1):
            padded = np.pad(out, [(radius + 1, radius) if a == axis else (0, 0)
                                  for a in (0, 1)], mode="edge")
            cumulative = np.cumsum(padded, axis=axis)
            lo = np.take(cumulative, np.arange(0, out.shape[axis]), axis=axis)
            hi = np.take(cumulative, np.arange(2 * radius + 1, out.shape[axis] + 2 * radius + 1),
                         axis=axis)
            out = (hi - lo) / float(2 * radius + 1)
    return out


def _ridged(shape, rng, octaves=7, base_cells=4.0, gain=2.0):
    """
    RIDGED MULTIFRACTAL — the thing that makes terrain look like terrain.

    Plain fractal noise produces rolling blobs, which is why the first plates read
    as a lumpy field however much they were tuned. Folding each octave about zero
    (1 - |n|) turns its smooth maxima into sharp CRESTS, and weighting each octave
    by the one above concentrates detail on the ridges while leaving valleys smooth
    — which is how a real landscape is organised, and exactly what the vista
    reference shows: hard crested ridgelines standing over long quiet plains.
    """
    total = np.zeros(shape, dtype=np.float32)
    weight = np.ones(shape, dtype=np.float32)
    amplitude = 1.0
    norm = 0.0
    cells = base_cells

    for _ in range(octaves):
        n = _value_noise(shape, rng, cells)
        signal = 1.0 - np.abs(n * 2.0 - 1.0)
        signal = signal * signal                      # sharpen the crest
        signal = signal * weight                      # detail follows the ridges
        weight = np.clip(signal * gain, 0.0, 1.0)

        total += signal * amplitude
        norm += amplitude
        amplitude *= 0.52
        cells *= 2.0

    return total / max(norm, 1e-6)


def _mesas(height, rng, strength, steps=4):
    """
    Flat-topped plateaus with steep edges.

    Mars is full of them and they are most of what gives the vista reference its
    silhouette. Quantising the height inside selected regions produces the terrace
    without an erosion simulation: flats become flat, and the jumps between them
    become escarpments.
    """
    if strength <= 0.0:
        return height
    mask = _value_noise(height.shape, rng, 3.0)
    mask = np.clip((mask - 0.45) / 0.35, 0.0, 1.0)
    terraced = np.round(height * steps) / steps
    return height * (1.0 - mask * strength) + terraced * (mask * strength)


def _crater(height, albedo, cx, cy, radius, depth, rng):
    """
    One crater, with the profile a real impact leaves: a bowl, a RAISED RIM around
    it, and a faint ejecta blanket outside that.

    The rim is what makes a crater read as a crater rather than as a dent — under a
    low sun it catches light on one side and casts into the bowl on the other.
    """
    h, w = height.shape
    r = int(radius * 2.6) + 2
    x0, x1 = max(0, int(cx - r)), min(w, int(cx + r))
    y0, y1 = max(0, int(cy - r)), min(h, int(cy + r))
    if x1 <= x0 or y1 <= y0:
        return

    yy, xx = np.mgrid[y0:y1, x0:x1]
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / max(radius, 1e-6)

    # AN ERODED, IRREGULAR RIM. Perfect circles read as punched holes; every crater
    # in the reference has a broken, partial rim. Warping the radius by angle and
    # varying how much of the rim survives turns a hole into a landform.
    ang = np.arctan2(yy - cy, xx - cx)
    wobble = (0.06 * np.sin(ang * 3 + rng.random() * 6.28)
              + 0.04 * np.sin(ang * 7 + rng.random() * 6.28))
    d = d * (1.0 + wobble)
    survival = 0.45 + 0.55 * (0.5 + 0.5 * np.sin(ang * 2 + rng.random() * 6.28))

    bowl = np.where(d < 1.0, -depth * (1.0 - d ** 2), 0.0)
    rim = np.where((d >= 0.82) & (d < 1.45),
                   depth * 0.45 * np.exp(-((d - 1.05) ** 2) / 0.018), 0.0) * survival
    ejecta = np.where((d >= 1.2) & (d < 2.4),
                      depth * 0.10 * np.exp(-(d - 1.2) * 1.9), 0.0)

    height[y0:y1, x0:x1] += (bowl + rim + ejecta).astype(np.float32)

    # Fresh craters expose darker rock; old ones fill with bright dust.
    fresh = rng.random() < 0.45
    tone = -0.16 if fresh else 0.10
    mask = np.where(d < 1.15, tone * (1.0 - d / 1.15), 0.0)
    albedo[y0:y1, x0:x1] += mask.astype(np.float32)


def _wind_streaks(albedo, rng, count, angle_deg):
    """
    Pale tails downwind of obstacles — the most recognisable surface marking on
    Mars after craters, and the thing that tells you the place has weather.
    """
    h, w = albedo.shape
    a = math.radians(angle_deg)
    dx, dy = math.cos(a), math.sin(a)

    for _ in range(count):
        cx, cy = rng.random() * w, rng.random() * h
        length = rng.uniform(0.04, 0.16) * w
        width = rng.uniform(0.004, 0.013) * w
        strength = rng.uniform(0.05, 0.15)

        steps = int(length)
        for s in range(steps):
            px, py = cx + dx * s, cy + dy * s
            if not (0 <= px < w and 0 <= py < h):
                break
            fade = 1.0 - s / float(steps)
            rr = int(width * (0.6 + fade))
            x0, x1 = max(0, int(px - rr)), min(w, int(px + rr) + 1)
            y0, y1 = max(0, int(py - rr)), min(h, int(py + rr) + 1)
            if x1 <= x0 or y1 <= y0:
                continue
            # Very faint per step: these accumulate along the whole tail, and at the
            # first value they painted bright smears that dominated the plate.
            albedo[y0:y1, x0:x1] += strength * fade * 0.012


def generate(size, seed, relief=1.0, crater_density=1.0, canyons=0, streaks=90,
             wind_angle=28.0):
    """
    Returns (height, albedo) as float arrays in roughly 0..1.

    relief          overall vertical scale of the background terrain
    crater_density  how heavily cratered — an impact basin is high, a young
                    volcanic flank is low
    canyons         how many rift scars to cut across the plate
    """
    rng = np.random.default_rng(seed)

    # Background terrain: mostly gentle, because Martian plains ARE mostly gentle.
    # QUIET BACKGROUND. Craters must be the loudest relief on the plate, and in the
    # first version the fractal base had more amplitude than they did — so every
    # crater rendered as a soft smudge inside a larger rolling swell.
    # TERRAIN IS BUILT FROM TWO KINDS OF GROUND, not one.
    #
    # Ridged multifractal supplies crested highland; plain fractal noise supplies the
    # long quiet plains between. A third, very low-frequency mask decides which is
    # where, so one plate has BOTH — mountainous in places, flat in others — which is
    # what every reference image shows and what a single noise function cannot do.
    #
    # FEW OCTAVES, THEN BLUR. Seven octaves of ridged noise produced a uniformly
    # crunchy surface, like crumpled paper: detail at every scale and no landforms.
    # Real terrain has large shapes with comparatively smooth flanks, so the detail
    # is deliberately cut short and the result smoothed.
    ridges = _ridged((size, size), rng, octaves=4, base_cells=3.2)
    plains = _fbm((size, size), rng, octaves=4, persistence=0.45, base_scale=2.5)

    region = _value_noise((size, size), rng, 2.2)
    region = np.clip((region - 0.46) / 0.22, 0.0, 1.0)
    # Blur the mask too, or the highlands end at a hard curve that reads as a disc
    # stamped onto the plain.
    region = _box_blur(region, max(2, size // 220))

    height = plains * 0.22 + ridges * region * 1.35
    height = _box_blur(height, max(2, size // 260))
    height = (height - height.mean()) * relief

    # Broad albedo patches — the dark regions visible from orbit, independent of
    # relief. Dropped by accident when the terrain block above was rewritten, which
    # left every plate referencing an albedo that had never been created.
    albedo = _fbm((size, size), rng, octaves=5, persistence=0.55, base_scale=2.0)
    albedo = (albedo - albedo.mean()) * 0.30 + 0.5

    # Craters, in a realistic size distribution: many small, few large.
    count = int(260 * crater_density)
    for _ in range(count):
        radius = size * (0.004 + 0.05 * rng.random() ** 3.2)
        # DEPTH IN THE SAME UNITS AS THE TERRAIN. Expressed in pixels — as
        # `radius * 0.22` was — a crater is hundreds of times deeper than the whole
        # landscape is tall, so after normalisation the terrain flattened to nothing
        # and the plate became craters on a featureless plain. Depth is now a
        # fraction of the PLATE, which is the same scale the height field uses.
        _crater(height, albedo,
                rng.random() * size, rng.random() * size,
                radius, depth=(radius / size) * 0.95 * relief, rng=rng)

    # Rift canyons: long, deep, roughly parallel — Valles Marineris in miniature.
    for c in range(canyons):
        a = math.radians(rng.uniform(-18, 18) + 90 * (c % 2))
        cx, cy = rng.random() * size, rng.random() * size
        length = size * rng.uniform(0.5, 1.1)
        halfwidth = size * rng.uniform(0.012, 0.03)
        for s in range(int(length)):
            px = cx + math.cos(a) * (s - length / 2)
            py = cy + math.sin(a) * (s - length / 2)
            # Wander, so it is a rift and not a ruled line.
            px += math.sin(s * 0.01) * size * 0.02
            x0, x1 = max(0, int(px - halfwidth * 2)), min(size, int(px + halfwidth * 2))
            y0, y1 = max(0, int(py - halfwidth * 2)), min(size, int(py + halfwidth * 2))
            if x1 <= x0 or y1 <= y0:
                continue
            yy, xx = np.mgrid[y0:y1, x0:x1]
            d = np.sqrt((xx - px) ** 2 + (yy - py) ** 2) / halfwidth
            # Also a fraction of the plate, for the same reason. In pixel units these
            # cut so deep that they rendered as solid black ribbons.
            cut = np.where(d < 1.0,
                           -(1.0 - d ** 2) * (halfwidth / size) * 2.2 * relief, 0.0)
            height[y0:y1, x0:x1] += cut.astype(np.float32)
            # Barely tinted. Drawn at -0.12 these rendered as thick marker-pen
            # ribbons across the plate; a rift reads through its SHADOW, not through
            # being painted dark.
            albedo[y0:y1, x0:x1] += np.where(d < 1.0, -0.025 * (1.0 - d), 0.0).astype(np.float32)

    _wind_streaks(albedo, rng, streaks, wind_angle)

    # Dune grain, fine and directional.
    # Dune grain, fine and very shallow. At 0.02 it was amplified by the shading
    # into a sandpaper texture over the whole plate, which buried the landforms it
    # was meant to sit on.
    grain = _fbm((size, size), rng, octaves=3, persistence=0.6, base_scale=90.0)
    height += (grain - grain.mean()) * 0.0018 * relief
    albedo += (grain - grain.mean()) * 0.10

    height = (height - height.min()) / max(float(np.ptp(height)), 1e-6)
    albedo = np.clip(albedo, 0.0, 1.0)
    return height, albedo


def save_png(array, path):
    from PIL import Image
    img = (np.clip(array, 0.0, 1.0) * 65535).astype(np.uint16)
    Image.fromarray(img, mode="I;16").save(path)
