"""
LOOK-DEV: a target frame for the base view. Not wired into the game.

    Blender -b --factory-startup -P art/blender/lookdev_base.py -- OUT.png [scale%] [samples] [day|dusk]

Orthographic on purpose: anything seen here can be cut into sprites plus a ground
plate and reassembled in Unity. x is screen-right, y is away from the camera.
"""
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector, Matrix, noise

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]
SCALE = int(args[1]) if len(args) > 1 else 50
SAMPLES = int(args[2]) if len(args) > 2 else 48
DUSK = len(args) > 3 and args[3] == "dusk"
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import hifi_kit
from hifi_kit import *


# ------------------------------------------------------------------ ground ---
BASE = [(0, 2, 7), (-6.2, -8, 5), (6.3, -7, 5.5), (-7.6, 10, 3.6), (7.4, 10.5, 3.6), (8.8, 1.6, 3.2),
        (4.6, -20, 6), (-1, 22, 7), (6, 21, 5), (-6, 21, 5), (0, -7, 5)]
CRATERS = [(-9.5, 32, 5.2, 1.5), (9, 33, 3.2, .9), (-10, -27, 3.4, .8), (-10.6, 1, 1.5, .35),
           (11, -13, 1.8, .4), (1, 30, 1.4, .3), (-3, -30, 1.2, .25), (10.5, 25, 1.3, .3), (-11, 16.5, 1.2, .3)]
TRACKS = [[(-12, -31), (-9, -24), (-5.5, -19.5), (-2, -15), (-.5, -10), (-1.2, -4.5)],
          [(-5.5, -19.5), (-1, -20.5), (1, -20.3)],
          [(-.5, -10), (2, -13.4), (7, -13.2), (12, -9)],
          [(-12, 6), (-8, 5.5), (-5.4, 7), (-3.5, 12), (-2.5, 17), (-12, 26)]]


def smooth_line(p):
    out = []
    for i in range(len(p) - 1):
        a, b, c, d = (Vector(p[max(0, min(len(p) - 1, j))]) for j in (i - 1, i, i + 1, i + 2))
        for k in range(14):
            t = k / 14
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [Vector(p[-1])]


SEGS = [(l[i], l[i + 1]) for l in map(smooth_line, TRACKS) for i in range(len(l) - 1)]


def smoothstep(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def flat(x, y):
    f = 1.
    for bx, by, r in BASE:
        f = min(f, smoothstep(r * .85, r * 1.5, math.hypot(x - bx, y - by)))
    return f


def track(x, y):
    """(rut, disturbed) — two wheel lines and the scuffed ground between them."""
    p, best = Vector((x, y)), 9.
    for a, b in SEGS:
        if abs(a.x - x) > 2.2 or abs(a.y - y) > 2.2:
            continue
        d = b - a
        t = max(0, min(1, (p - a).dot(d) / max(d.length_squared, 1e-6)))
        best = min(best, (p - a - d * t).length)
    return math.exp(-((best - .5) / .13) ** 2), math.exp(-(best / .85) ** 2)


def height(x, y):
    f = flat(x, y)
    p = Vector((x, y, 3.1))
    big = noise.fractal(p * .07, 1., 2.1, 4) * 1.9
    mid = noise.ridged_multi_fractal(p * .24, 1., 2.2, 5, 1., 2.) * .16
    w = noise.noise(p * .12) * 5
    dune = (math.sin((x * .8 + y * 1.5 + w) * 1.9) * .5 + .5) ** 2 * .1 * smoothstep(-.1, .35, noise.noise(p * .1 + Vector((9, 4, 0))))
    fine = noise.fractal(p * 1.6, .9, 2.2, 4) * .035
    z = (big + mid + dune) * f + fine * (.35 + .65 * f)
    for cx, cy, r, d in CRATERS:
        q = math.hypot(x - cx, y - cy) / r * (1 + .12 * noise.noise(Vector((x * .6, y * .6, cx))))
        if q < 2.4:
            z += d * (min(q * q, 1) - 1 if q < 1 else 0) + d * .42 * math.exp(-((q - 1.02) / .24) ** 2)
    return z


print("ground")
NX, NY = 520, 1240
X0, X1, Y0, Y1 = -15.5, 15.5, -40, 44
xs, ys = np.linspace(X0, X1, NX), np.linspace(Y0, Y1, NY)
verts, tint = [], []
for y in ys:
    for x in xs:
        rut, dist = track(x, y)
        verts.append((x, y, height(x, y) - .055 * rut))
        tint.append(min(1, .45 * dist + .6 * rut + .5 * (1 - flat(x, y))))
i = np.arange(NX * NY).reshape(NY, NX)
faces = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4)
me = bpy.data.meshes.new("ground")
me.from_pydata(verts, [], faces.tolist())
me.shade_smooth()
at = me.attributes.new("worn", "FLOAT", "POINT")
at.data.foreach_set("value", tint)
g = bpy.data.objects.new("ground", me)
col.objects.link(g)

GM, nt, b = new_mat("mars")
n1, n2, n3 = noise_node(nt, .16, 8), noise_node(nt, .9, 10, .68), noise_node(nt, 14, 8, .75)
c = ramp(nt, n1.outputs[0], [(.32, srgb("#5d3a2a")), (.47, srgb("#8a563c")), (.6, srgb("#a97354")), (.76, srgb("#c49a78"))]).outputs[0]
c = mix(nt, .5, c, ramp(nt, n2.outputs[0], [(.3, (.3,) * 3 + (1,)), (.7, (.78,) * 3 + (1,))]).outputs[0], "OVERLAY")
c = mix(nt, .3, c, ramp(nt, n3.outputs[0], [(.35, (.2,) * 3 + (1,)), (.7, (.8,) * 3 + (1,))]).outputs[0], "OVERLAY")
a = nt.nodes.new("ShaderNodeAttribute"); a.attribute_name = "worn"
c = mix(nt, ramp(nt, a.outputs["Fac"], [(0, (0, 0, 0, 1)), (1, (.62,) * 3 + (1,))]).outputs[0], c, srgb("#57301f"))
nt.links.new(c, b.inputs["Base Color"])
b.inputs["Roughness"].default_value = .93
b.inputs["Specular IOR Level"].default_value = .15
bp = nt.nodes.new("ShaderNodeBump")
bp.inputs["Strength"].default_value, bp.inputs["Distance"].default_value = .55, .06
nt.links.new(n3.outputs[0], bp.inputs["Height"]); nt.links.new(bp.outputs[0], b.inputs["Normal"])
me.materials.append(GM)

print("rocks")
RM, nt, b = new_mat("rock")
n = noise_node(nt, 3.2, 8, .7)
geo = nt.nodes.new("ShaderNodeNewGeometry"); sp = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(geo.outputs["Normal"], sp.inputs[0])
c = ramp(nt, n.outputs[0], [(.3, srgb("#3d2419")), (.55, srgb("#7a4830")), (.75, srgb("#a06a49"))]).outputs[0]
c = mix(nt, ramp(nt, sp.outputs[2], [(.55, (0, 0, 0, 1)), (.95, (.75,) * 3 + (1,))]).outputs[0], c, srgb("#a06a4c"))
nt.links.new(c, b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .9
ROCKS = []
for k in range(9):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1)
    off = Vector((k * 13.1, 5, 2))
    planes = [(Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized(), random.uniform(.5, .85)) for _ in range(11)]
    for v in bm.verts:
        for nrm, d in planes:              # chop flats: angular basalt, not potatoes
            e = v.co.dot(nrm) - d
            if e > 0:
                v.co -= nrm * e * .93
        v.co += v.co.normalized() * noise.fractal(v.co * 2.2 + off, 1, 2, 5) * .11
        v.co.z *= .7
    rm = bpy.data.meshes.new("rock%d" % k)
    bm.to_mesh(rm); bm.free(); rm.materials.append(RM)
    ROCKS.append(rm)
count = 0
while count < 4200:
    x, y = random.uniform(X0, X1), random.uniform(Y0 + 2, Y1 - 2)
    f = flat(x, y)
    dens = smoothstep(-.25, .4, noise.noise(Vector((x * .17, y * .17, 8))))
    if random.random() > (.12 + .88 * dens) * (.05 + .95 * f) or track(x, y)[1] > .35:
        continue
    s = min(.05 * random.paretovariate(1.45), .95 if f > .95 else .14)
    ob = bpy.data.objects.new("r", random.choice(ROCKS))
    ob.location = (x, y, height(x, y) + s * .12)
    ob.rotation_euler = (random.uniform(-.3, .3), random.uniform(-.3, .3), random.uniform(0, TAU))
    ob.scale = (s * random.uniform(.8, 1.35), s, s * random.uniform(.7, 1.1))
    col.objects.link(ob); count += 1


print("base")
hifi_kit.height = height

# --- central habitat
drum(0, 2, 4.1, 1.5, 28)
shell_dome(0, 2, 1.5, 3.95)
cyl(T(0, 2, 4.62), .75, .35, HULL2); torus(T(0, 2, 4.97), .72, .06, GREY)
cyl(T(0, 2, 4.95), .5, .1, CYAN)
rod((.35, 2.3, 4.9), (.35, 2.3, 6.4), .025, GREY); box(T(.35, 2.3, 6.42), .09, .09, .09, RED, 0)
airlock(-1.3, -1.9, -math.pi / 2 - .3)
airlock(3.6, .2, -.45)

# --- greenhouse dome: the colour in the picture
gx, gy = -6.2, -8
drum(gx, gy, 3.5, .85, 24, windows=False)
glass_dome(gx, gy, .85, 3.42)
cyl(T(gx, gy, .7), 3.3, .16, SOIL)
for r, n in ((2.85, 26), (2.15, 18)):
    for i in range(n):
        a = TAU * i / n
        if i % 6:
            foliage(gx + r * math.cos(a), gy + r * math.sin(a), 1., .3)
torus(T(gx, gy, .88), 1.62, .1, HULL2)
cyl(T(gx, gy, .82), 1.5, .14, DECK)
for a in range(6):
    tree(gx + .95 * math.cos(a * 1.05), gy + .95 * math.sin(a * 1.05), .9, random.uniform(.7, 1.3))
tree(gx, gy, .9, 1.75)
for i in range(6):
    a = TAU * i / 6 + .3
    lamp("POINT", (gx + 2.3 * math.cos(a), gy + 2.3 * math.sin(a), 1.75), "#ffe2b0", 42, .15)
    box(T(gx + 2.3 * math.cos(a), gy + 2.3 * math.sin(a), 1.95, a), .1, .7, .05, WHITE, 0)
lamp("POINT", (gx, gy, 3.1), "#ffdca8", 70, .3)
airlock(gx + .4, gy - 3.4, -math.pi / 2 + .1)

# --- two crop vaults
for vx, vy in ((5.0, -5.2), (8.0, -8.0)):
    rz = math.radians(-43)
    M = T(vx, vy, 0, rz)
    L, R = 5.4, 1.2
    box(M @ T(0, 0, .12), 2.75, L + .3, .5, DECK)
    box(M @ T(0, 0, .38), 2.5, L, .22, HULL2)
    bm = bmesh.new()
    sg = 10
    rows = [[bm.verts.new((R * math.cos(math.pi * j / sg), y, .48 + R * math.sin(math.pi * j / sg))) for j in range(sg + 1)] for y in (-L / 2, L / 2)]
    for j in range(sg):
        bm.faces.new((rows[0][j], rows[0][j + 1], rows[1][j + 1], rows[1][j]))
    obj("vault", bm, GLASS, M, smooth=True)
    for i in range(8):
        y = -L / 2 + L * i / 7
        P = M @ T(0, y, .48)
        pts = [P @ Vector((R * math.cos(math.pi * j / 14), 0, R * math.sin(math.pi * j / 14))) for j in range(15)]
        for p, q in zip(pts, pts[1:]):
            rod(p, q, .05, FRAME, 8)
    for k in (.25, .5, .75):
        p = Vector((R * math.cos(math.pi * k), 0, .48 + R * math.sin(math.pi * k)))
        rod(M @ (p + Vector((0, -L / 2, 0))), M @ (p + Vector((0, L / 2, 0))), .035, FRAME, 8)
    for s in (-1, 1):
        cyl(M @ T(0, s * (L / 2 + .02), .48, 0, math.pi / 2) @ T(0, 0, -.1), R + .05, .2, HULL, seg=40)
        box(M @ T(0, s * (L / 2 + .15), .95), .6, .1, .8, ORANGE if s < 0 else GREY)
        box(M @ T(s * .62, 0, .56), .75, L - .5, .16, SOIL)
        for i in range(11):
            p = M @ Vector((s * .62, -L / 2 + .55 + i * (L - 1.1) / 10, .8))
            foliage(p.x, p.y, p.z, .27)
        box(M @ T(s * .5, 0, 1.38), .06, L - .7, .04, WHITE, 0)
    for i in range(3):
        lamp("POINT", M @ Vector((0, -1.7 + 1.7 * i, 1.3)), "#ffd9b8", 24, .15)

# --- side pods
drum(-7.6, 10, 2.0, 1.15, 16); shell_dome(-7.6, 10, 1.15, 1.92, 2, .85, .2)
drum(7.4, 10.5, 2.0, 1.15, 16); shell_dome(7.4, 10.5, 1.15, 1.92, 2, .85, .2)

# --- hub node in front of the habitat, where the walkways meet
drum(0, -7.2, 1.35, 1.35, 12)
cyl(T(0, -7.2, 1.35), 1.25, .22, HULL, r2=.9); cyl(T(0, -7.2, 1.55), .55, .16, GREY)
cyl(T(0, -7.2, 1.7), .34, .05, WARM)
corridor((0, -2.2), (0, -5.9)); corridor((-1.3, -7.3), (-2.8, -7.7)); corridor((1.3, -6.9), (3.0, -6.3))
corridor((-3.3, 4.7), (-6.2, 8.5)); corridor((3.3, 4.8), (6.0, 9.0)); corridor((4.1, 1.8), (6.6, 1.6))
corridor((5.7, -6.3), (7.0, -7.3), .5, .62)

# --- life support: pressure tanks, pipework
cyl(T(8.8, 1.6, -.15), 2.5, .32, DECK, seg=8)
for tx, ty, h, r in ((8.0, 2.5, 2.5, .72), (9.7, 2.3, 2.9, .72), (8.2, .7, 1.7, .6), (9.8, .5, 2.1, .6)):
    cyl(T(tx, ty, .15), r, h, HULL, seg=40)
    for q in (.2, .5, .8):
        torus(T(tx, ty, .15 + h * q), r + .01, .045, GREY, 40)
    bm = half_ico(r, 4, .55); obj("cap", bm, HULL2, T(tx, ty, .15 + h), smooth=True)
    cyl(T(tx, ty, .15 + h * .62), r + .015, h * .1, ORANGE, seg=40, bevel=0)
    rod((tx, ty, h + .4), (tx, ty, h + .85), .06, GREY)
for a, b_ in (((8, 2.5, 3.2), (9.7, 2.3, 3.2)), ((8.2, .7, .5), (9.8, .5, .5)), ((8, 2.5, .6), (8.2, .7, .6)), ((9.7, 2.3, 1.2), (9.8, .5, 1.2))):
    rod(a, b_, .08, FOIL)
lamp("POINT", (8.9, 1.5, 1.6), "#8fe0ff", 30, .2); box(T(8.95, 1.5, .8), .5, .5, 1.1, GREY); box(T(8.95, 1.23, 1.), .3, .04, .3, CYAN, 0)

# --- solar field
for row, y in enumerate((17.6, 21.2, 24.8)):
    for i in range(4):
        x = -7.6 + i * 4.0 + (row % 2) * .5
        if x > 6.2 and row == 0:
            continue
        z = height(x, y)
        M = T(x, y, z + 1.15, .12, math.radians(33))
        box(M, 3.5, 2.1, .07, GREY)
        o = box(M @ T(0, 0, .045), 3.36, 1.98, .03, CELLS, 0)
        box(M @ T(0, 0, .065), .06, 2.05, .03, FRAME, 0)
        rod((x, y, z - .1), (x, y, z + 1.1), .09, GREY)
        box(T(x, y, z + .05), .7, .7, .2, DECK)

# --- comms dish
cx, cy = 9.4, 16.2
z = height(cx, cy)
cyl(T(cx, cy, z - .1), .9, .35, DECK)
for a in range(3):
    p, q = TAU * a / 3, TAU * (a + 1) / 3
    P = lambda t, h: (cx + (.55 - .3 * h / 3.4) * math.cos(t), cy + (.55 - .3 * h / 3.4) * math.sin(t), z + h)
    rod(P(p, 0), P(p, 3.4), .05, FRAME)
    for k in range(5):
        rod(P(p, k * .68), P(q, k * .68 + .68), .025, FRAME, 6)
bm = bmesh.new()
prev = None
for k in range(9):
    r = 1.75 * k / 8 + .01
    ring = [bm.verts.new((r * math.cos(TAU * j / 48), r * math.sin(TAU * j / 48), .2 * r * r)) for j in range(48)]
    if prev:
        for j in range(48):
            bm.faces.new((prev[j], prev[(j + 1) % 48], ring[(j + 1) % 48], ring[j]))
    prev = ring
D = T(cx, cy, z + 3.7, math.radians(-25), math.radians(48))
o = obj("dish", bm, HULL, D, smooth=True); o.modifiers.new("s", "SOLIDIFY").thickness = .05
torus(D @ T(0, 0, .61), 1.75, .05, GREY)
for a in range(3):
    rod(D @ Vector((1.2 * math.cos(a * 2.09), 1.2 * math.sin(a * 2.09), .3)), D @ Vector((0, 0, 1.5)), .025, GREY, 6)
box(D @ T(0, 0, 1.5), .2, .2, .25, ORANGE); box(T(cx, cy, z + 5.0), .1, .1, .1, RED, 0)

# --- landing pad with the hopper on it
px, py = 4.8, -20.4
cyl(T(px, py, -.2), 4.3, .42, DECK, seg=8, bevel=.06)
cyl(T(px, py, .2), 4.0, .05, DARK, seg=8)
torus(T(px, py, .25), 2.75, .045, ORANGE); torus(T(px, py, .25), 2.45, .025, HULL)
for i in range(24):
    a = TAU * i / 24
    if i % 2:
        box(T(px, py, .255, a) @ T(3.35, 0, 0), .55, .16, .02, ORANGE, 0)
    if i % 3 == 0:
        cyl(T(px, py, .22, a) @ T(3.78, 0, 0), .1, .12, DARK, seg=12)
        cyl(T(px, py, .33, a) @ T(3.78, 0, 0), .075, .06, WHITE if i % 2 else RED, seg=12, bevel=0)
        p = T(px, py, .6, a) @ Vector((3.6, 0, 0)); lamp("POINT", p, "#ffc98a", 14, .08)
cyl(T(px, py, 1.05), .42, .5, DARK, r2=.25); cyl(T(px, py, .75), .6, .4, GREY, r2=.3)
cyl(T(px, py, 1.45), 1.2, 1.1, FOIL, seg=16, bevel=.06)
cyl(T(px, py, 2.55), 1.3, 1.5, HULL, r2=1.12, seg=48)
for q in (2.6, 3.3, 4.02):
    torus(T(px, py, q), 1.31 - (q - 2.55) * .12, .05, GREY)
bm = half_ico(1.12, 4, .85); obj("nose", bm, HULL, T(px, py, 4.05), smooth=True)
cyl(T(px, py, 3.56), 1.235, .22, ORANGE, r2=1.215, bevel=0)
for a in (-2.3, -1.57, -.84):
    M = T(px, py, 3.0, a) @ T(1.24, 0, 0)
    box(M, .1, .5, .38, DARK, .08); box(M @ T(.04, 0, 0), .06, .38, .27, WARM, .06)
for i in range(4):
    a = TAU * i / 4 + .5
    q = T(px, py, 0, a)
    foot = q @ Vector((2.25, 0, .3))
    rod(q @ Vector((1.15, 0, 2.3)), foot, .085, GREY); rod(q @ Vector((1.1, .4, 1.5)), foot, .045, FRAME); rod(q @ Vector((1.1, -.4, 1.5)), foot, .045, FRAME)
    cyl(q @ T(2.25, 0, .24), .33, .1, GREY)
    box(q @ T(1.3, 0, 3.75), .25, .3, .3, DARK)
rod((px + .4, py + .3, 4.8), (px + .4, py + .3, 5.7), .02, GREY); box(T(px + .4, py + .3, 5.7), .09, .09, .09, RED, 0)


rover(-4.9, -19.8, -.05)
rover(-3.9, 12.8, 1.9, .85)


for c in ((1.6, -18.6, -.9), (2.3, -18.2, -1.1), (-2.7, -12.4, -.5), (-3.3, -12.2, -.2), (-.9, -4.6, -1.5),
          (4.9, 14.2, 2.2), (6.8, -2.6, -2.), (-9.6, 6.6, .4)):
    crew(*c, z=.24 if math.hypot(c[0] - px, c[1] - py) < 4 else None)

for x, y, a in ((2.6, -14.4, .2), (3.4, -14.2, .5), (3.0, -13.5, .1), (-10, -13.0, .3), (6.6, 4.3, .4), (7.3, 4.6, .1), (-3.4, -3.8, .8)):
    z = height(x, y)
    box(T(x, y, z + .28, a), .75, .55, .55, random.choice((HULL2, ORANGE, GREY)), .04)
    box(T(x, y, z + .28, a), .79, .1, .59, DARK, 0)
for p in ((-2.6, -10.8), (2.6, -10.6), (-1.6, -16.4), (-10.4, -4.0), (10.8, -3.2), (-4.4, 14.6), (3.4, 13.4), (-10.3, 7.0), (-7.6, -15.5), (10.2, -15.8)):
    mast(*p)
# cables across the sand tie the outliers to the base
for a, b_ in (((-2, 17), (-1.5, 6.1)), ((9, 15.4), (8.2, 12.3)), ((1.2, -8.3), (3.2, -16.5))):
    prev = None
    for k in range(25):
        t = k / 24
        x = a[0] + (b_[0] - a[0]) * t + .3 * math.sin(t * 7); y = a[1] + (b_[1] - a[1]) * t
        p = (x, y, height(x, y) + .04)
        if prev:
            rod(prev, p, .045, DARK, 6)
        prev = p

# ------------------------------------------------------------ light & lens ---
sun = bpy.data.lights.new("sun", "SUN")
sun.energy, sun.angle, sun.color = 4.6, math.radians(.6), (1., .78, .58)
so = bpy.data.objects.new("sun", sun)
el, az = math.radians(25), math.radians(203)     # low, from the left and slightly in front
so.rotation_euler = Vector((-math.cos(el) * math.cos(az), -math.cos(el) * math.sin(az), -math.sin(el))).to_track_quat("-Z", "Y").to_euler()
col.objects.link(so)
if DUSK:
    sun.energy, sun.color = .55, (1., .5, .3)
w = bpy.data.worlds.new("w"); scene.world = w; w.use_nodes = True
nt = w.node_tree
bg = next(n for n in nt.nodes if n.type == "BACKGROUND")
tc = nt.nodes.new("ShaderNodeTexCoord"); s = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(tc.outputs["Generated"], s.inputs[0])
nt.links.new(ramp(nt, s.outputs[2], [(0, srgb("#d8936a")), (.25, srgb("#8d7f92")), (1, srgb("#4b5f8c"))]).outputs[0], bg.inputs[0])
bg.inputs[1].default_value = .2 if DUSK else .62

cam = bpy.data.cameras.new("cam"); cam.type = "ORTHO"; cam.ortho_scale = 42.5; cam.clip_end = 400
co = bpy.data.objects.new("cam", cam); col.objects.link(co); scene.camera = co
E = math.radians(38)
tgt = Vector((0, .2, 0))
co.location = tgt + Vector((0, -math.cos(E), math.sin(E))) * 120
co.rotation_euler = (tgt - co.location).to_track_quat("-Z", "Y").to_euler()

r = scene.render
r.engine = "CYCLES"
r.resolution_x, r.resolution_y, r.resolution_percentage = 1080, 1920, SCALE
cy_ = scene.cycles
cy_.samples, cy_.use_denoising, cy_.sample_clamp_indirect = SAMPLES, True, 4
cy_.max_bounces, cy_.transparent_max_bounces = 6, 16
try:
    pr = bpy.context.preferences.addons["cycles"].preferences
    pr.compute_device_type = "METAL"; pr.get_devices()
    for d in pr.devices:
        d.use = d.type == "METAL"
    if any(d.use for d in pr.devices):
        cy_.device = "GPU"
except Exception as e:
    print("no gpu:", e)
print("DEVICE", cy_.device)
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"
scene.view_settings.exposure = .3
r.filepath = OUT
bpy.ops.render.render(write_still=True)

# ----------------------------------------------- lens: bloom, haze, vignette ---
im = bpy.data.images.load(OUT)
W, H = im.size
px_ = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4)
rgb = px_[..., :3]


def blur(a, rad):
    k = np.exp(-.5 * (np.arange(-3 * rad, 3 * rad + 1) / rad) ** 2); k /= k.sum()
    for ax in (0, 1):
        pad = [(0, 0)] * 3; pad[ax] = (3 * rad, 3 * rad)
        a = np.apply_along_axis(lambda v: np.convolve(v, k, "valid"), ax, np.pad(a, pad, mode="edge"))
    return a


hot = np.clip(rgb - .74, 0, 1) * 2.2
f = W / 1080
bloom = blur(hot, max(1, int(5 * f))) * .55 + blur(hot, max(1, int(22 * f))) * .75
rgb = 1 - (1 - rgb) * (1 - np.clip(bloom * np.array([1.1, .92, .7]), 0, 1))
v = np.linspace(0, 1, H)[:, None, None]                       # 0 at the bottom row
haze = np.clip((v - .55) / .45, 0, 1) ** 1.5 * .42
rgb = rgb * (1 - haze) + np.array([.30, .24, .30] if DUSK else [.82, .64, .50]) * haze
u = np.linspace(-1, 1, W)[None, :, None]
rgb *= 1 - .22 * np.clip(u ** 2 * .6 + (2 * v - 1) ** 2 * .7, 0, 1) * (v < .6)
px_[..., :3] = np.clip(rgb, 0, 1)
im.pixels[:] = px_.ravel(); im.save()
print("DONE", OUT)
