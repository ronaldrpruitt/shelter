"""
Builds one Shelter room as an isometric sprite and renders it.

    blender --background --python art/blender/build_room.py

ART DIRECTION — Art Deco / atompunk (ref: Fallout Vault-Tec, Silo).
Deco is a *geometric* style, which is precisely why it suits a procedural
pipeline: fluting, stepped cornices, chevrons and sunbursts are all loops.
The vocabulary, applied consistently across every room:

  * vertical FLUTING on wall panels and cabinetry
  * STEPPED / ziggurat cornices and plinths
  * BRASS banding and inlay against cream and deep teal
  * SUNBURST motif as the room's focal ornament
  * CHEVRON floor inlay
  * rounded bakelite fixtures with AMBER screens (never blue-white)

Hard-surface geometry only. Characters are hand-drawn — see GAME-PLAN.md §4.

Output: art/renders/room_water.png
"""
import bpy
import math
import os

# ---------------------------------------------------------------- palette ---
# Shared with the SVG icon set so 2D UI and 3D rooms are one visual system.
BG          = "#141210"   # warm near-black
FLOOR_DARK  = "#241f1a"
WALL_CREAM  = "#c9bda1"
WALL_DEEP   = "#2f4b46"   # deep teal panel
BRASS       = "#c9a961"
BRASS_DARK  = "#8a6d3a"
OXBLOOD     = "#7a3b39"
BAKELITE    = "#2b2320"
AMBER       = "#e8a13c"
WATER       = "#4f9d94"   # deco teal, still reads as water
BONE        = "#ded3ba"


def srgb(hex_str, a=1.0):
    """#RRGGBB -> Blender linear RGBA (so hex values match on screen)."""
    h = hex_str.lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, a)


# ------------------------------------------------------------- primitives ---
_materials = {}


def mat(name, hex_color, rough=0.6, metallic=0.0, emit=None,
        noise_scale=9.0, rough_var=0.26, bump=0.30):
    """Principled material with procedural surface variation.

    A perfectly uniform roughness value is the single biggest reason CG reads as
    plastic — no real surface is uniform. A noise texture drives both a
    roughness spread and a micro-bump, which is what makes brass look like
    brass instead of orange plastic.
    """
    key = (name, hex_color, rough, metallic, emit, noise_scale, rough_var, bump)
    if key in _materials:
        return _materials[key]
    m = bpy.data.materials.new(name=name)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = srgb(hex_color)
    b.inputs["Metallic"].default_value = metallic

    # noise -> roughness spread
    tex = nt.nodes.new("ShaderNodeTexNoise")
    tex.inputs["Scale"].default_value = noise_scale
    tex.inputs["Detail"].default_value = 9.0
    tex.inputs["Roughness"].default_value = 0.62
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    lo = max(0.0, min(1.0, rough - rough_var))
    hi = max(0.0, min(1.0, rough + rough_var))
    ramp.color_ramp.elements[0].position = 0.32
    ramp.color_ramp.elements[0].color = (lo, lo, lo, 1.0)
    ramp.color_ramp.elements[1].position = 0.68
    ramp.color_ramp.elements[1].color = (hi, hi, hi, 1.0)
    nt.links.new(tex.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], b.inputs["Roughness"])

    # noise -> micro surface relief
    bmp = nt.nodes.new("ShaderNodeBump")
    bmp.inputs["Strength"].default_value = bump
    bmp.inputs["Distance"].default_value = 0.02
    nt.links.new(tex.outputs["Fac"], bmp.inputs["Height"])
    nt.links.new(bmp.outputs["Normal"], b.inputs["Normal"])

    if emit is not None:
        b.inputs["Emission Color"].default_value = srgb(hex_color)
        b.inputs["Emission Strength"].default_value = emit
    _materials[key] = m
    return m


def box(name, loc, size, material, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name, o.scale = name, size
    o.data.materials.append(material)
    return o


def cyl(name, loc, radius, depth, material, rot=(0, 0, 0), verts=28):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius,
                                        depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(material)
    return o


def bevel(o, width=0.012, segments=2):
    """Edge bevel — without it, flat colors read as untextured programmer art."""
    m = o.modifiers.new(name="Bevel", type='BEVEL')
    m.width, m.segments = width, segments
    m.limit_method = 'ANGLE'
    m.angle_limit = math.radians(40)


# ---------------------------------------------------- deco motif builders ---
def flute_panel(prefix, origin, span, height, axis, count, material,
                depth=0.045, width=0.055):
    """Vertical reeding — the single most identifiable Deco surface treatment.
    `axis` is 'x' or 'y'; ribs run vertically, spaced evenly across `span`."""
    for i in range(count):
        t = (i + 0.5) / count
        if axis == 'x':
            loc = (origin[0] - span / 2 + span * t, origin[1], origin[2])
            size = (width, depth, height)
        else:
            loc = (origin[0], origin[1] - span / 2 + span * t, origin[2])
            size = (depth, width, height)
        bevel(box(f"{prefix}{i}", loc, size, material), width=0.006)


def stepped_cornice(prefix, center, width_x, depth_y, base_z, steps, material,
                    step_h=0.075, inset=0.055):
    """Ziggurat setback — Deco's signature silhouette, on cornices and plinths."""
    for s in range(steps):
        o = box(f"{prefix}{s}",
                (center[0], center[1], base_z + step_h * (s + 0.5)),
                (width_x - inset * 2 * s, depth_y - inset * 2 * s, step_h),
                material)
        bevel(o, width=0.008)


def sunburst(prefix, center, rays, inner, outer, material, thickness=0.075):
    """Radiating fan on the back wall (XZ plane) — the room's focal ornament.
    Rays fan across the upper half only, the classic 'rising sun' arrangement."""
    for i in range(rays):
        a = math.radians(180.0 * i / (rays - 1))   # 0..180 deg, upper fan
        length = outer - inner
        mid = inner + length / 2
        o = box(f"{prefix}{i}",
                (center[0] + math.cos(a) * mid, center[1],
                 center[2] + math.sin(a) * mid),
                (length, 0.05, thickness),
                material, rot=(0, -a, 0))
        bevel(o, width=0.005)


def chevron_run(prefix, start_y, count, x_center, material,
                arm=0.42, spacing=0.46, z=0.012, thick=0.055):
    """Chevron floor inlay — paired arms forming a repeating V."""
    for i in range(count):
        y = start_y + i * spacing
        for sign in (-1, 1):
            o = box(f"{prefix}{i}_{sign}",
                    (x_center + sign * arm * 0.35, y, z),
                    (arm, thick, 0.022),
                    material, rot=(0, 0, math.radians(38 * sign)))
            bevel(o, width=0.004)


# ------------------------------------------------------------ scene setup ---
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# Cycles, not EEVEE. Path-traced global illumination gives real bounce light,
# contact shadows and accurate metal reflections — EEVEE approximates all three,
# and the approximation is exactly what reads as "cartoon".
scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type = 'METAL'          # Apple Silicon GPU
    prefs.get_devices()
    for d in prefs.devices:
        d.use = True
    scene.cycles.device = 'GPU'
except Exception as e:
    print(f"GPU unavailable, falling back to CPU: {e}")
    scene.cycles.device = 'CPU'
scene.cycles.samples = 220
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 10
scene.cycles.diffuse_bounces = 6
scene.cycles.glossy_bounces = 6

# World: an HDRI drives reflections and ambient light, but CAMERA rays see a
# flat dark background. Without an environment to reflect, metal is
# indistinguishable from painted plastic — this is the single largest realism
# lever for a brass-heavy Deco interior. Light Path -> Is Camera Ray switches
# between the two, so we get metal reflections AND a clean sprite background.
world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
wnt = world.node_tree
for n in list(wnt.nodes):
    if n.type != 'OUTPUT_WORLD':
        wnt.nodes.remove(n)
out_node = wnt.nodes["World Output"]

env = wnt.nodes.new("ShaderNodeTexEnvironment")
_hdri = os.path.expanduser("~/Documents/Projects/shelter/art/hdri/studio_small_08_1k.hdr")
if os.path.exists(_hdri):
    env.image = bpy.data.images.load(_hdri)
bg_env = wnt.nodes.new("ShaderNodeBackground")
bg_env.inputs["Strength"].default_value = 0.55
wnt.links.new(env.outputs["Color"], bg_env.inputs["Color"])

bg_flat = wnt.nodes.new("ShaderNodeBackground")
bg_flat.inputs["Color"].default_value = srgb(BG)
bg_flat.inputs["Strength"].default_value = 1.0

lp = wnt.nodes.new("ShaderNodeLightPath")
mix = wnt.nodes.new("ShaderNodeMixShader")
wnt.links.new(lp.outputs["Is Camera Ray"], mix.inputs[0])
wnt.links.new(bg_env.outputs["Background"], mix.inputs[1])   # fac 0 -> lighting
wnt.links.new(bg_flat.outputs["Background"], mix.inputs[2])  # fac 1 -> camera
wnt.links.new(mix.outputs["Shader"], out_node.inputs["Surface"])

# --------------------------------------------------------- room structure ---
# Isometric cutaway: camera sits at (+X, -Y, +Z), so +Y and -X are the far
# walls. No ceiling, no near walls — that is what makes the interior readable.
W, D, H = 4.4, 3.1, 2.9

f = box("Floor", (0, 0, -0.06), (W, D, 0.12), mat("floor", FLOOR_DARK, rough=0.55))
bevel(f)
bw = box("WallBack", (0, D / 2, H / 2), (W, 0.12, H), mat("wallc", WALL_CREAM, rough=0.8))
bevel(bw)
lw = box("WallLeft", (-W / 2, 0, H / 2), (0.12, D, H), mat("wallt", WALL_DEEP, rough=0.8))
bevel(lw)

# Deep-teal dado band running the lower third of the cream wall
bevel(box("Dado", (0, D / 2 - 0.075, 0.42), (W, 0.045, 0.84),
          mat("dado", WALL_DEEP, rough=0.75)))
# Brass speed-lines above the dado — Streamline Moderne banding
for i, z in enumerate((0.90, 0.975)):
    bevel(box(f"Band{i}", (0, D / 2 - 0.085, z), (W, 0.03, 0.028),
              mat("brassband", BRASS, rough=0.30, metallic=1.0)), width=0.005)

# Fluted panels: back wall upper register, and the full left wall
flute_panel("FluteBack", (0, D / 2 - 0.085, 1.92), W * 0.94, 1.66, 'x', 26,
            mat("flute", BONE, rough=0.7))
flute_panel("FluteLeft", (-W / 2 + 0.085, 0, H / 2 - 0.1), D * 0.92, H * 0.78, 'y', 18,
            mat("flutel", WALL_DEEP, rough=0.7))

# Stepped cornices crowning both walls
stepped_cornice("CornBack", (0, D / 2 - 0.12, 0), W, 0.30, H - 0.24, 3,
                mat("corn", BONE, rough=0.65))
stepped_cornice("CornLeft", (-W / 2 + 0.12, 0, 0), 0.30, D, H - 0.24, 3,
                mat("cornl", BONE, rough=0.65))

# Floor: brass border frame + chevron inlay run
for i, (sx, sy) in enumerate(((W - 0.5, 0.035), (0.035, D - 0.5))):
    for sign in (-1, 1):
        off = ((D - 0.5) / 2 * sign, 0) if i == 0 else (0, 0)
        loc = (0, sign * (D - 0.5) / 2, 0.012) if i == 0 else (sign * (W - 0.5) / 2, 0, 0.012)
        bevel(box(f"Border{i}_{sign}", loc, (sx, sy, 0.022),
                  mat("inlay", BRASS_DARK, rough=0.38, metallic=1.0)), width=0.004)
chevron_run("Chev", -0.95, 5, -0.15, mat("chev", BRASS_DARK, rough=0.38, metallic=1.0))

# ------------------------------------------------------ props: reclaimers ---
# Caged tanks with stepped brass crowns. Visible liquid height IS the game
# state — a player reads "low water" from silhouette, no number required.
TANK_Y, TANK_R, TANK_H = 0.62, 0.44, 1.72
FILL = (0.86, 0.48)          # per-tank fill fraction, driven by sim state

for i, x in enumerate((-1.15, 0.28)):
    # stepped plinth and crown — ziggurat profile top and bottom
    stepped_cornice(f"Plinth{i}", (x, TANK_Y, 0), TANK_R * 1.78, TANK_R * 1.78,
                    0.0, 2, mat("plinth", BRASS_DARK, rough=0.42, metallic=1.0),
                    step_h=0.06, inset=0.045)
    stepped_cornice(f"Crown{i}", (x, TANK_Y, 0), TANK_R * 1.62, TANK_R * 1.62,
                    TANK_H - 0.13, 3, mat("crown", BRASS, rough=0.32, metallic=1.0),
                    step_h=0.05, inset=0.035)
    # brass staves around the liquid column
    for s in range(8):
        a = math.radians(s * 45 + 12)
        st = box(f"Stave{i}_{s}",
                 (x + math.cos(a) * TANK_R, TANK_Y + math.sin(a) * TANK_R, TANK_H / 2),
                 (0.062, 0.062, TANK_H - 0.42),
                 mat("stave", BRASS, rough=0.34, metallic=1.0), rot=(0, 0, a))
        bevel(st, width=0.006)
    # the liquid itself, emissive so it glows in a warm dark room
    fill_h = (TANK_H - 0.52) * FILL[i]
    cyl(f"Water{i}", (x, TANK_Y, 0.20 + fill_h / 2), TANK_R - 0.075, fill_h,
        mat("water", WATER, rough=0.08, emit=0.55))

# Sunburst ornament on the back wall, between the tanks and the console
sunburst("Sun", (1.42, D / 2 - 0.10, 1.30), 9, 0.10, 0.46,
         mat("sun", BRASS, rough=0.30, metallic=1.0))

# --------------------------------------------------------- props: console ---
# Rounded bakelite cabinet, brass trim, AMBER screen. Never blue-white.
con = box("Console", (1.45, -0.25, 0.44), (0.86, 0.6, 0.88),
          mat("console", BAKELITE, rough=0.55))
bevel(con, width=0.05, segments=4)
bevel(box("ConsoleTrim", (1.45, -0.25, 0.90), (0.90, 0.64, 0.05),
          mat("trim", BRASS, rough=0.30, metallic=1.0)), width=0.012)
box("Screen", (1.45, -0.56, 0.66), (0.62, 0.02, 0.34), mat("screen", AMBER, rough=0.18, emit=1.1))
for i, dx in enumerate((-0.22, 0.0, 0.22)):
    col = AMBER if i != 1 else OXBLOOD
    box(f"Dial{i}", (1.45 + dx, -0.56, 0.28), (0.09, 0.02, 0.09),
        mat(f"dial{i}", col, rough=0.2, emit=3.2))

# Fluted storage lockers replacing plain crates
for i, (x, y, h) in enumerate(((-1.82, -0.92, 1.05), (-1.30, -1.02, 0.72))):
    body = box(f"Locker{i}", (x, y, h / 2), (0.52, 0.46, h),
               mat("locker", OXBLOOD, rough=0.7))
    bevel(body, width=0.02)
    flute_panel(f"LockFlute{i}", (x, y - 0.235, h / 2), 0.42, h * 0.82, 'x', 7,
                mat("lockflute", BRASS_DARK, rough=0.44, metallic=1.0),
                depth=0.03, width=0.03)
    stepped_cornice(f"LockTop{i}", (x, y, 0), 0.56, 0.50, h, 2,
                    mat("locktop", BRASS_DARK, rough=0.42, metallic=1.0),
                    step_h=0.05, inset=0.045)

# Ceiling gantry with warm tube light
bevel(box("Gantry", (0, D / 2 - 0.62, H - 0.34), (W * 0.9, 0.08, 0.08),
          mat("gantry", BRASS_DARK, rough=0.42, metallic=1.0)), width=0.01)
box("StripLight", (0, D / 2 - 0.62, H - 0.46), (2.7, 0.13, 0.09),
    mat("strip", "#ffe6bb", rough=0.3, emit=3.2))

# --------------------------------------------------------------- lighting ---
def area_light(name, loc, rot, energy, size, color="#ffffff"):
    bpy.ops.object.light_add(type='AREA', location=loc, rotation=rot)
    l = bpy.context.active_object
    l.name = name
    l.data.energy, l.data.size = energy, size
    l.data.color = srgb(color)[:3]
    return l


# Warm tungsten key (atompunk interiors are lit by incandescent, not daylight),
# cool teal fill for separation, warm rim, and a bounce to keep shadows open.
area_light("Key",    (-3.4, -5.0, 5.8), (math.radians(44), 0, math.radians(-36)), 2600, 7, "#ffdfae")
area_light("Fill",   ( 5.2, -3.8, 3.0), (math.radians(68), 0, math.radians(56)),   620, 6, "#8fb3b0")
area_light("Rim",    ( 0.5,  5.4, 3.8), (math.radians(-62), 0, 0),                 700, 5, "#e0b071")
area_light("Bounce", ( 0.0, -3.4, 0.85), (math.radians(84), 0, 0),                 420, 6, "#d6c3a4")

# ----------------------------------------------------------------- camera ---
TARGET, DIST = (0.0, 0.0, 1.15), 14.0
_a = 0.5773502692                       # 1/sqrt(3), the isometric unit axis
bpy.ops.object.camera_add(
    location=(TARGET[0] + DIST * _a, TARGET[1] - DIST * _a, TARGET[2] + DIST * _a),
    rotation=(math.radians(54.736), 0, math.radians(45)))
cam = bpy.context.active_object
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 6.6
cam.data.dof.use_dof = True
cam.data.dof.focus_distance = DIST
cam.data.dof.aperture_fstop = 3.6
scene.camera = cam

# ----------------------------------------------------------------- render ---
scene.render.resolution_x = scene.render.resolution_y = 900
scene.render.film_transparent = False
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'AgX - High Contrast'
scene.view_settings.exposure = -0.25

out = os.path.expanduser("~/Documents/Projects/shelter/art/renders/room_water.png")
scene.render.filepath = out
scene.render.image_settings.file_format = 'PNG'
bpy.ops.render.render(write_still=True)
print(f"RENDERED -> {out}")
