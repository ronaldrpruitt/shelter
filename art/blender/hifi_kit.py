"""
Hi-fi colony kit: materials, mesh helpers and building parts.

    imported by lookdev_base.py (concept stills) and export_web.py (three.js models)

Parts are added to `col`; set `hifi_kit.col` to redirect them. `height(x, y)` is the
ground under free-standing pieces: flat here, replaced by lookdev_base with terrain.
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, noise

TAU = math.tau
col = bpy.context.scene.collection


def height(x, y):
    return 0.


# ---------------------------------------------------------------- materials ---
def srgb(h):
    h = h.lstrip("#")
    v = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in v) + (1,)


def new_mat(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    return m, nt, next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")


def noise_node(nt, scale, detail=6, rough=.6):
    n = nt.nodes.new("ShaderNodeTexNoise")
    g = nt.nodes.new("ShaderNodeNewGeometry")
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    nt.links.new(g.outputs["Position"], n.inputs["Vector"])
    return n


def ramp(nt, src, stops):
    r = nt.nodes.new("ShaderNodeValToRGB")
    e = r.color_ramp.elements
    while len(e) < len(stops):
        e.new(.5)
    for el, (p, c) in zip(e, stops):
        el.position, el.color = p, c
    nt.links.new(src, r.inputs["Fac"])
    return r


def mix(nt, fac, a, b, mode="MIX"):
    m = nt.nodes.new("ShaderNodeMixRGB")
    m.blend_type = mode
    for sock, v in zip(m.inputs, (fac, a, b)):
        if isinstance(v, (float, int, tuple)):
            sock.default_value = v
        else:
            nt.links.new(v, sock)
    return m.outputs[0]


def surface(name, colour, metal=0., rough=.45, dust=.5):
    """Painted / metal hardware: patchy roughness and rust-coloured dust low down."""
    m, nt, b = new_mat(name)
    n = noise_node(nt, 1.7)
    fine = noise_node(nt, 9)
    base = srgb(colour)
    dark = tuple(c * .72 for c in base[:3]) + (1,)
    c = mix(nt, ramp(nt, fine.outputs[0], [(.35, (0, 0, 0, 1)), (.7, (1, 1, 1, 1))]).outputs[0], dark, base)
    # dust: strongest near the ground, broken up by noise
    g = nt.nodes.new("ShaderNodeNewGeometry")
    s = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(g.outputs["Position"], s.inputs[0])
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value = 0., 1.7
    mr.inputs["To Min"].default_value, mr.inputs["To Max"].default_value = 1.15 * dust, .16 * dust
    nt.links.new(s.outputs["Z"], mr.inputs["Value"])
    mul = nt.nodes.new("ShaderNodeMath"); mul.operation = "MULTIPLY"
    nt.links.new(mr.outputs[0], mul.inputs[0])
    nt.links.new(ramp(nt, n.outputs[0], [(.3, (.25,) * 3 + (1,)), (.65, (1, 1, 1, 1))]).outputs[0], mul.inputs[1])
    c = mix(nt, mul.outputs[0], c, srgb("#a06c4e"))
    nt.links.new(c, b.inputs["Base Color"])
    b.inputs["Metallic"].default_value = metal
    rr = ramp(nt, n.outputs[0], [(.3, (rough - .14,) * 3 + (1,)), (.75, (rough + .2,) * 3 + (1,))])
    nt.links.new(rr.outputs[0], b.inputs["Roughness"])
    return m


def glow(name, colour, strength):
    m, nt, b = new_mat(name)
    b.inputs["Base Color"].default_value = (.02, .02, .02, 1)
    b.inputs["Emission Color"].default_value = srgb(colour)
    b.inputs["Emission Strength"].default_value = strength
    return m


HULL = surface("hull", "#e9e4da", rough=.38, dust=.55)
HULL2 = surface("hull2", "#b9b8b4", rough=.42, dust=.6)
GREY = surface("grey", "#62666b", metal=1, rough=.38, dust=.35)
DARK = surface("dark", "#25282c", rough=.5, dust=.45)
FRAME = surface("frame", "#d9dbdb", metal=1, rough=.28, dust=.15)
ORANGE = surface("orange", "#f0721c", rough=.4, dust=.3)
FOIL = surface("foil", "#e0a447", metal=1, rough=.26, dust=.1)
DECK = surface("deck", "#70665d", rough=.75, dust=.85)
RUBBER = surface("rubber", "#1b1a19", rough=.8, dust=.9)
SOIL = surface("soil", "#3b2618", rough=.9, dust=0)
WARM = glow("warm", "#ffb45e", 9)
WARMDIM = glow("warmdim", "#ff9d45", 3.2)
WHITE = glow("white", "#fff0d8", 22)
CYAN = glow("cyan", "#6fdcff", 9)
RED = glow("red", "#ff3b1f", 30)
LEAVES = []
for i, h in enumerate(("#4f9a35", "#2f7a34", "#86b83c", "#3f8f56")):
    m, nt, b = new_mat("leaf%d" % i)
    b.inputs["Base Color"].default_value = srgb(h)
    b.inputs["Roughness"].default_value = .55
    LEAVES.append(m)

GLASS = bpy.data.materials.new("glass")
GLASS.use_nodes = True
nt = GLASS.node_tree
nt.nodes.clear()
o = nt.nodes.new("ShaderNodeOutputMaterial")
mx = nt.nodes.new("ShaderNodeMixShader")
tr = nt.nodes.new("ShaderNodeBsdfTransparent"); tr.inputs[0].default_value = (.86, .97, .95, 1)
gl = nt.nodes.new("ShaderNodeBsdfGlossy"); gl.inputs["Roughness"].default_value = .06
fr = nt.nodes.new("ShaderNodeLayerWeight"); fr.inputs["Blend"].default_value = .22
nt.links.new(fr.outputs["Facing"], mx.inputs[0])
nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(gl.outputs[0], mx.inputs[2])
nt.links.new(mx.outputs[0], o.inputs[0])

# solar cells: deep blue with a silver grid, in object space
CELLS, nt, b = new_mat("cells")
tc = nt.nodes.new("ShaderNodeTexCoord")
br = nt.nodes.new("ShaderNodeTexBrick")
br.offset = 0
br.inputs["Scale"].default_value = 1
br.inputs["Brick Width"].default_value = .3
br.inputs["Row Height"].default_value = .3
br.inputs["Mortar Size"].default_value = .012
br.inputs["Color1"].default_value = srgb("#142b5c")
br.inputs["Color2"].default_value = srgb("#1d3f7d")
br.inputs["Mortar"].default_value = srgb("#b9c4cf")
nt.links.new(tc.outputs["Object"], br.inputs["Vector"])
nt.links.new(br.outputs[0], b.inputs["Base Color"])
b.inputs["Roughness"].default_value = .16
b.inputs["Coat Weight"].default_value = .6


# ------------------------------------------------------------ mesh helpers ---
def obj(name, bm, mats, M=None, bevel=0., smooth=False):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for m in (mats if isinstance(mats, (list, tuple)) else [mats]):
        me.materials.append(m)
    if smooth:
        me.shade_smooth()
    ob = bpy.data.objects.new(name, me)
    if M is not None:
        ob.matrix_world = M
    col.objects.link(ob)
    if bevel:
        md = ob.modifiers.new("b", "BEVEL")
        md.width, md.segments, md.limit_method = bevel, 2, "ANGLE"
    return ob


def T(x=0, y=0, z=0, rz=0., rx=0., ry=0.):
    return (Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, "Z")
            @ Matrix.Rotation(ry, 4, "Y") @ Matrix.Rotation(rx, 4, "X"))


def box(M, sx, sy, sz, mat, bevel=.03):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    return obj("box", bm, mat, M, bevel)


def cyl(M, r, h, mat, r2=None, seg=48, bevel=.03):
    """Upright cylinder whose BASE is at the matrix origin."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    bmesh.ops.translate(bm, vec=(0, 0, h / 2), verts=bm.verts)
    for f in bm.faces:
        f.smooth = len(f.verts) == 4
    return obj("cyl", bm, mat, M, bevel)


def torus(M, R, r, mat, seg=72):
    bm = bmesh.new()
    rings = []
    for i in range(seg):
        a = TAU * i / seg
        rings.append([bm.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a),
                                    r * math.sin(b))) for b in (TAU * j / 8 for j in range(8))])
    for i in range(seg):
        for j in range(8):
            bm.faces.new((rings[i][j], rings[(i + 1) % seg][j], rings[(i + 1) % seg][(j + 1) % 8], rings[i][(j + 1) % 8]))
    return obj("torus", bm, mat, M, smooth=True)


def rod(a, b, r, mat, seg=12):
    a, b = Vector(a), Vector(b)
    d = b - a
    M = Matrix.Translation(a) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()
    return cyl(M, r, d.length, mat, seg=seg, bevel=0)


def half_ico(r, sub, squash=1.):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=Matrix.Rotation(math.radians(31.7), 3, "X"))
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0),
                           plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.scale(bm, vec=(1, 1, squash), verts=bm.verts)
    return bm


def lamp(kind, loc, colour, power, size=.3, target=None, angle=60):
    l = bpy.data.lights.new("l", kind)
    l.color, l.energy = srgb(colour)[:3], power
    if kind == "SPOT":
        l.spot_size, l.spot_blend = math.radians(angle), .7
    if kind in ("POINT", "SPOT"):
        l.shadow_soft_size = size
    ob = bpy.data.objects.new("l", l)
    ob.location = loc
    if target:
        ob.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    col.objects.link(ob)


# --------------------------------------------------------------- buildings ---


def drum(x, y, r, h, n=20, z=0., windows=True, lit=.75):
    """Panelled ring wall: gaps between panels, windows, ribs, a lip and a skirt."""
    cyl(T(x, y, z - .25), r + .45, .42, DECK, r2=r + .2)
    cyl(T(x, y, z), r - .06, h, DARK, seg=96)
    w = TAU * r / n
    for i in range(n):
        a = TAU * (i + .5) / n
        M = T(x, y, z + h * .5, a) @ T(r, 0, 0)
        if windows and i % 2:
            box(M @ T(-.02, 0, -h * .31), .1, w * .9, h * .3, HULL2)
            box(M @ T(-.02, 0, h * .36), .1, w * .9, h * .2, HULL)
            box(M @ T(-.03, 0, .04 * h), .06, w * .8, h * .3, WARM if random.random() < lit else DARK, .01)
            for s in (-1, 1):
                box(M @ T(.01, s * w * .2, .04 * h), .05, .03, h * .34, GREY, 0)
        else:
            box(M, .12, w * .93, h * .94, HULL if i % 4 else HULL2)
            if i % 6 == 0:
                box(M @ T(.1, 0, -.1 * h), .16, w * .42, h * .42, GREY)
            if i % 8 == 2:
                box(M @ T(.07, 0, .28 * h), .03, w * .7, h * .1, ORANGE, 0)
    torus(T(x, y, z + h), r + .03, .06, GREY)
    torus(T(x, y, z + .06), r + .06, .05, GREY)
    if r > 1.5:
        m = max(12, int(r * 9))
        ring = [Vector((x + (r + .1) * math.cos(TAU * i / m), y + (r + .1) * math.sin(TAU * i / m), z + h + .36)) for i in range(m)]
        for i in range(m):                                   # handrail round the roof edge
            rod(ring[i] - Vector((0, 0, .32)), ring[i], .012, FRAME, 5); rod(ring[i], ring[(i + 1) % m], .013, FRAME, 5)
        for i in range(n):                                   # conduits, junction boxes, vents
            a = TAU * (i + .1) / n; P = T(x, y, z, a) @ T(r + .07, 0, 0)
            if i % 3 == 0:
                rod(P @ Vector((0, 0, .05)), P @ Vector((0, 0, h)), .022, GREY, 6)
            if i % 4 == 1:
                box(P @ T(.05, .12, h * .2), .16, .2, .24, HULL2, .02); box(P @ T(.14, .12, h * .2), .01, .12, .15, DARK, 0)
            if i % 5 == 2:
                cyl(P @ T(.25, .1, -.02), .09, .42, HULL2, seg=12)
        L = T(x, y, z, 2.2) @ T(r + .16, 0, 0)
        for s in (-.13, .13):
            rod(L @ Vector((0, s, 0)), L @ Vector((0, s, h + .4)), .014, FRAME, 5)
        for i in range(int(h / .14)):
            rod(L @ Vector((0, -.13, .1 + i * .14)), L @ Vector((0, .13, .1 + i * .14)), .01, FRAME, 5)


def shell_dome(x, y, z, r, sub=3, squash=.82, lit=.12):
    """Geodesic hull: every facet its own raised panel over a dark frame."""
    bm = half_ico(r, sub, squash)
    fs = [f for f in bm.faces]
    bmesh.ops.inset_individual(bm, faces=fs, thickness=.014 * r / 3.6 + .006, depth=.02)
    rnd = random.Random(int(x * 91 + y * 17))
    for f in bm.faces:
        f.material_index = 1
    for f in fs:
        q = rnd.random()
        f.material_index = 3 if q < lit else 2 if q < lit + .2 else 0
    cyl(T(x, y, z), r * .96, .1, DARK)
    obj("dome", bm, [HULL, GREY, HULL2, WARMDIM], T(x, y, z))
    for i in range(5):                                       # service rails and boxes break the clean curve
        a = TAU * i / 5 + .5
        for t in (.35, .95):
            p = Vector((r * math.cos(t) * math.cos(a), r * math.cos(t) * math.sin(a), r * math.sin(t) * squash))
            box(T(x + p.x, y + p.y, z + p.z, a, 0, math.pi / 2 - t) @ T(0, 0, .04), .2 + .1 * (i % 3), .16, .12, GREY if i % 2 else HULL2, .02)
        pts = [Vector((x + (r + .05) * math.cos(t) * math.cos(a + .2), y + (r + .05) * math.cos(t) * math.sin(a + .2), z + (r + .05) * math.sin(t) * squash)) for t in (0, .25, .5, .75, 1., 1.25)]
        if i % 2 == 0:
            for p, q in zip(pts, pts[1:]):
                rod(p, q, .022, GREY, 6)


def glass_dome(x, y, z, r, squash=.86):
    bm = half_ico(r, 2, squash)
    fr = bm.copy()
    obj("glass", bm, GLASS, T(x, y, z))
    o = obj("frame", fr, FRAME, T(x, y, z))
    m = o.modifiers.new("w", "WIREFRAME"); m.thickness = .11; m.use_even_offset = False


def foliage(x, y, z, s):
    """Leaf-card clumps, not green spheres."""
    bm = bmesh.new()
    for _ in range(int(60 + 90 * s)):
        d = Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, .8))).normalized() * s * random.uniform(.45, 1)
        q = Matrix.Translation(d) @ Matrix.Rotation(random.uniform(0, TAU), 4, "Z") @ Matrix.Rotation(random.uniform(-1, 1), 4, "X")
        l = .13 + .1 * s
        vs = [bm.verts.new(q @ Vector(p)) for p in ((-l * .45, 0, 0), (0, -l, .02), (l * .45, 0, 0), (0, l, .03))]
        bm.faces.new(vs)
    obj("leaf", bm, random.choice(LEAVES), T(x, y, z))


def tree(x, y, z, h):
    rod((x, y, z), (x + .05, y, z + h), .05, SOIL)
    for _ in range(4):
        foliage(x + random.uniform(-.25, .25), y + random.uniform(-.25, .25), z + h + random.uniform(-.15, .3), .4)


def corridor(a, b, r=.62, z=.72):
    a, b = Vector((*a, z)), Vector((*b, z))
    d = b - a
    L = d.length
    M = Matrix.Translation(a) @ Matrix.Rotation(math.atan2(d.y, d.x), 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "Y")
    cyl(M, r - .05, L, DARK, seg=32, bevel=0)
    n = max(2, round(L / .85))
    for i in range(n):
        s = L * i / n
        P = M @ T(0, 0, s + .06)
        if i % 3 == 1:
            # window bay: sill, lit strip each side, roof cap
            for sgn in (-1, 1):
                box(P @ T(-.12, sgn * (r - .05), L / n * .5 - .03), .3, .07, L / n * .7, WARM, .01)
            box(P @ T(-r * .8, 0, L / n * .5 - .03), .2, r * 1.25, L / n * .86, HULL)
        else:
            cyl(P, r, L / n - .1, HULL if i % 2 else HULL2, seg=16)
        torus(M @ T(0, 0, s), r + .02, .055, GREY, 32)
    for s in (L * .3, L * .7):
        p = a + d * (s / L)
        box(T(p.x, p.y, .1, math.atan2(d.y, d.x)), .35, 1.25, .5, GREY)


def airlock(x, y, a):
    M = T(x, y, 0, a)
    box(M @ T(.45, 0, .78), 1.2, 1.25, 1.5, HULL, .12)
    box(M @ T(1.07, 0, .7), .06, .8, 1.15, DARK)
    box(M @ T(1.1, 0, .74), .05, .5, .85, ORANGE)
    box(M @ T(1.1, 0, 1.0), .07, .3, .18, WHITE, 0)
    box(M @ T(1.1, 0, 1.47), .1, .7, .09, WHITE, 0)
    box(M @ T(1.65, 0, .06), 1.2, 1.1, .1, GREY)
    p = M @ Vector((1.5, 0, 1.45))
    lamp("POINT", p, "#ffd9a0", 45, .15)


def mast(x, y, h=2.6, power=170):
    z = height(x, y)
    rod((x, y, z), (x, y, z + h), .045, GREY)
    box(T(x, y, z + .1), .34, .34, .24, DARK)
    box(T(x, y, z + h), .5, .16, .1, DARK)
    box(T(x, y, z + h - .07), .42, .12, .04, WHITE, 0)
    lamp("SPOT", (x, y, z + h - .12), "#ffcf94", power, .1, (x, y - .01, z), 125)


def rover(x, y, a, s=1.):
    M = T(x, y, height(x, y), a) @ Matrix.Scale(s, 4)
    box(M @ T(0, 0, .72), 2.7, 1.15, .22, GREY, .05)
    box(M @ T(-.15, 0, 1.2), 2.2, 1.2, .85, HULL, .2)
    box(M @ T(1.05, 0, 1.12), .55, 1.08, .62, HULL2, .16)
    box(M @ T(1.24, 0, 1.24), .26, .9, .32, DARK, .08); box(M @ T(1.36, 0, 1.24), .05, .74, .2, WARMDIM, .02)
    for sd in (-1, 1):
        box(M @ T(-.2, sd * .605, 1.28), 1.2, .03, .2, WARM, .01)
        box(M @ T(-.2, sd * .61, .98), 2., .03, .09, ORANGE, 0)
        for wx in (-1., 0, 1.):
            W = M @ T(wx, sd * .78, .4, 0, math.pi / 2) @ T(0, 0, -.16)
            cyl(W, .4, .32, RUBBER, seg=28, bevel=.05); cyl(W @ T(0, 0, -.02), .2, .36, GREY, seg=16)
        box(M @ T(1.36, sd * .38, .95), .06, .2, .13, WHITE, 0)
        lamp("SPOT", M @ Vector((1.45, sd * .38, .95)), "#ffe6bd", 520, .04, M @ Vector((6, sd * .6, -.2)), 48)
    box(M @ T(-.6, 0, 1.68), .9, .8, .12, DARK); box(M @ T(.35, .3, 1.7), .4, .3, .2, FOIL)
    rod(M @ Vector((-1.1, -.4, 1.6)), M @ Vector((-1.1, -.4, 2.6)), .018, GREY); box(M @ T(-1.1, -.4, 2.6), .07, .07, .07, RED, 0)


def ball(M, r, mat, sx=1., sy=1., sz=1.):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=44 if r > .15 else 14, v_segments=28 if r > .15 else 9, radius=r)
    return obj("ball", bm, mat, M @ Matrix.Diagonal((sx, sy, sz, 1)), smooth=True)


SUIT = surface("suit", "#d9d5cb"); SHELL = surface("shell", "#e4e1da"); VISOR = surface("visor", "#c08a35", 1., .12); STRIPE = surface("stripe", "#b0482a")

# Joints in metres, facing +x. L/R: hip, knee, ankle, then shoulder, elbow, wrist. `lean` tips the upper body.
POSES = {
    "stand": dict(up=0, lean=.02, L=((0, .115, .93), (.05, .15, .52), (.0, .17, .12)), R=((0, -.115, .93), (.02, -.14, .51), (-.05, -.16, .12)),
                  A=((0, .27, 1.45), (-.02, .37, 1.17), (.17, .36, .97)), B=((0, -.27, 1.45), (-.05, -.36, 1.17), (.10, -.37, .94))),
    "point": dict(up=0, lean=.03, L=((0, .115, .93), (.06, .15, .52), (.03, .17, .12)), R=((0, -.115, .93), (.0, -.15, .51), (-.10, -.18, .12)),
                  A=((0, .27, 1.45), (-.03, .37, 1.17), (.16, .30, 1.02)), B=((.02, -.27, 1.46), (.26, -.38, 1.40), (.50, -.42, 1.50))),
    "kneel": dict(up=-.40, lean=.38, L=((0, .115, .53), (.40, .16, .47), (.36, .17, .12)), R=((0, -.115, .53), (.10, -.16, .07), (-.30, -.17, .10)),
                  A=((0, .27, 1.45), (.10, .36, 1.18), (.36, .24, 1.12)), B=((0, -.27, 1.45), (.12, -.36, 1.18), (.38, -.20, 1.08))),
}
for i in range(4):                                       # a slow, wide lope: contact, pass, contact, pass
    k = (1, 0, -1, 0)[i]; lift = (0, .12, 0, 0)[i], (0, 0, 0, .12)[i]
    leg = lambda s, k, up: ((0, s * .115, .93), (.12 * k + .06 + up * .9, s * .14, .53 + up * .4), (.27 * k - (up * 1.2), s * .15, .13 + up))
    arm = lambda s, k: ((0, s * .27, 1.45), (-.13 * k, s * .37, 1.19), (.12 - .17 * k, s * .35, .99 + .03 * abs(k)))
    POSES["walk%d" % i] = dict(up=-.02 * abs(k), lean=.09, L=leg(1, k, lift[1]), R=leg(-1, -k, lift[0]), A=arm(1, k), B=arm(-1, -k))


def cloth(M, parts, mat, faces=4200):
    """One sewn garment from overlapping tubes: fused, softened, then creased where it bends."""
    bm = bmesh.new()
    for a, b, ra, rb in parts:
        a, b = Vector(a), Vector(b); d = b - a; n = max(1, int(d.length / .035))
        for i in range(n + 1):
            t = i / n; r = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=ra + (rb - ra) * t)
            bmesh.ops.translate(bm, verts=r["verts"], vec=a + d * t)
    me = bpy.data.meshes.new("cloth"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("cloth", me); bpy.context.collection.objects.link(o)
    m = o.modifiers.new("fuse", "REMESH"); m.mode = "VOXEL"; m.voxel_size = .016; m.use_smooth_shade = True
    m = o.modifiers.new("soft", "SMOOTH"); m.factor = .5; m.iterations = 5
    bpy.context.view_layer.update(); done = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    bm = bmesh.new(); bm.from_mesh(done); bm.normal_update()
    joints = [Vector(p) for a, b, _, _ in parts for p in (a, b)]
    for v in bm.verts:
        near = min(((v.co - p).length for p in joints)); axis = min(parts, key=lambda q: (v.co - (Vector(q[0]) + Vector(q[1])) / 2).length)
        d = (Vector(axis[1]) - Vector(axis[0])).normalized(); along = v.co.dot(d); w = noise.noise(v.co * 6)
        crease = 1 - abs(math.sin(along * 52 + w * 4.5))                                  # rings pressed into the fabric, tightest at joints
        v.co += v.normal * (-.024 * crease ** 3 * max(.3, 1 - near / .22) + .010 * noise.noise(v.co * 13) + .004 * noise.noise(v.co * 31))
    bm.to_mesh(done); bm.free(); o = bpy.data.objects.new("suit", done); bpy.context.collection.objects.link(o)
    done.materials.clear(); done.materials.append(mat); o.matrix_world = M
    for p in done.polygons: p.use_smooth = True
    m = o.modifiers.new("thin", "DECIMATE"); m.ratio = min(1, faces / max(1, len(done.polygons) * 2))
    return o


def aim(a, b):
    """Frame at a, z along a to b."""
    a, b = Vector(a), Vector(b); return Matrix.Translation(a) @ (b - a).to_track_quat("Z", "X").to_matrix().to_4x4()


def crew(x, y, a, s=.42, z=None, pose="stand"):
    """A surface pressure suit: fabric limbs with convolutes, hard torso, bubble helmet, life-support pack."""
    z = height(x, y) if z is None else z; P = POSES[pose]
    M = T(x, y, z, a) @ Matrix.Scale(s, 4); hip = Matrix.Translation((0, 0, .95 + P["up"]))
    U = hip @ Matrix.Rotation(P["lean"], 4, "Y") @ Matrix.Translation((0, 0, -.95)); up = lambda p: U @ Vector(p)
    parts = [(up((0, .05, 1.0)), up((0, .09, 1.40)), .165, .165), (up((0, -.05, 1.0)), up((0, -.09, 1.40)), .165, .165)]
    for leg in (P["L"], P["R"]):
        h, k, f = leg; parts += [(h, k, .125, .098), (k, f, .095, .088)]
    for arm in (P["A"], P["B"]):
        sh, e, w = (up(p) for p in arm); parts += [(up((0, math.copysign(.15, arm[0][1]), 1.44)), sh, .12, .1), (sh, e, .094, .077), (e, w, .077, .06)]
    cloth(M, parts, SUIT)
    # hard torso, waist and neck
    ball(M @ U @ T(.015, 0, 1.33), .2, SHELL, .98, 1.16, 1.12); torus(M @ U @ T(0, 0, 1.045), .185, .02, GREY, 40); torus(M @ U @ T(.02, 0, 1.565), .135, .022, GREY, 40)
    cyl(M @ U @ T(.02, 0, 1.53), .15, .05, HULL2, r2=.137, seg=36, bevel=0)
    # chest unit, hoses, harness
    box(M @ U @ T(.225, 0, 1.30), .085, .23, .15, HULL2, .012); box(M @ U @ T(.27, .045, 1.325), .012, .09, .045, DARK, 0)
    for i in range(3): cyl(M @ U @ T(.265, -.03 - i * .035, 1.31, 0, 0) @ Matrix.Rotation(math.pi / 2, 4, "Y"), .011, .022, STRIPE if i == 0 else GREY, seg=10, bevel=0)
    for sd in (-1, 1):
        path = [up((.24, sd * .09, 1.27)), up((.235, sd * .17, 1.20)), up((.12, sd * .235, 1.18)), up((-.08, sd * .225, 1.21)), up((-.2, sd * .16, 1.24))]
        for p, q in zip(path, path[1:]): rod(M @ p, M @ q, .014 * s, DARK, 8)
        for p, q in (((.19, sd * .1, 1.42), (.06, sd * .125, 1.555)), ((.06, sd * .125, 1.555), (-.13, sd * .13, 1.53))): rod(M @ up(p), M @ up(q), .016 * s, GREY, 6)
    # life-support pack
    box(M @ U @ T(-.27, 0, 1.32), .17, .41, .60, SHELL, .035); box(M @ U @ T(-.365, 0, 1.24), .03, .30, .30, HULL2, .012); box(M @ U @ T(-.36, 0, 1.50), .02, .22, .06, STRIPE, 0)
    for sd in (-1, 1): cyl(M @ U @ T(-.27, sd * .215, 1.10), .042, .36, HULL2, seg=16)
    rod(M @ up((-.3, .15, 1.6)), M @ up((-.31, .15, 1.88)), .006 * s, DARK, 6); box(M @ U @ T(-.3, -.12, 1.635), .05, .05, .035, WHITE, 0)
    # helmet: shell behind, gold visor in front, lamps at the temples
    H = M @ U @ T(.03, 0, 1.725); ball(H, .168, SHELL); ball(H @ T(.040, 0, -.006), .1515, VISOR); torus(H @ T(.087, 0, -.013) @ Matrix.Rotation(math.pi / 2 + .15, 4, "Y"), .1435, .008, GREY, 44)
    for sd in (-1, 1): box(H @ T(.055, sd * .165, .085), .07, .035, .042, HULL2, .008); box(H @ T(.093, sd * .165, .085), .008, .026, .03, WHITE, 0)
    # gloves, cuffs, boots
    for arm in (P["A"], P["B"]):
        e, w = up(arm[1]), up(arm[2]); W = M @ aim(w, w + (w - e)); torus(W @ T(0, 0, -.015), .056, .012, GREY, 24)
        ball(W @ T(0, 0, .065), .052, GREY, .72, 1.0, 1.15)
        for i in range(4): limb(W, (0, -.036 + i * .024, .10), (.018, -.034 + i * .023, .165), .0135, GREY)
        limb(W, (.02, .035, .05), (.055, .05, .105), .0145, GREY)
        t = e.lerp(up(arm[0]), .45); torus(M @ aim(t, e), .078, .012, STRIPE, 24)
    for leg in (P["L"], P["R"]):
        k, f = Vector(leg[1]), Vector(leg[2]); toe = max(-.9, min(.9, (f.x - k.x) * -1.1)) if pose.startswith("walk") else 0
        if pose == "kneel" and f.x < 0: toe = 1.1
        B = M @ Matrix.Translation(f) @ Matrix.Rotation(-toe * .5 if toe < 0 else toe * .8, 4, "Y"); torus(B @ T(0, 0, .09), .076, .014, GREY, 24)
        ball(B @ T(.005, 0, .0), .092, HULL2, 1.05, .92, 1.0); ball(B @ T(.095, 0, -.045), .078, HULL2, 1.35, .93, .72); box(B @ T(.055, 0, -.098), .33, .165, .04, DARK, .014)


def limb(M, a, b, r, mat):
    a, b = M @ Vector(a), M @ Vector(b); k = M.to_scale().x
    rod(a, b, r * k, mat, 10)
    for p in (a, b): bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r * k); obj("tip", bm, mat, Matrix.Translation(p), smooth=True)

