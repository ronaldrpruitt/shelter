"""
Shared vocabulary for every exterior asset in the modular kit.

    imported by build_exterior.py and the per-module builders

WHY A SHARED MODULE. GAME-PLAN.md §4 commits to a modular kit — dome, pod,
corridor tube, greenhouse vault, landing pad — because that is what procedural
generation is best at and what the reference asset packs use. A kit only reads as
a kit if every piece is built from the SAME vocabulary, so the deco grammar
(fluting, stepped plinths, brass banding) and the palette live here rather than
being re-typed per asset and drifting apart.

PALETTE — two families, deliberately:
  * THE PLANET is sampled from the orbital reference in art/inspiration/. Mars
    separates ground by albedo inside one narrow warm band, never by hue.
  * THE COLONY is deco cream, teal and brass — human-made, and reads as warm
    against the ochre it stands on. Nothing we built should look like the ground.
"""
import bpy
import math

# --------------------------------------------------------------- the planet ---
# Sampled from the orbital Mars photograph, not chosen by eye.
MARS_DUST_BRIGHT = "#be7c44"
MARS_DUST        = "#a66f42"
MARS_MID         = "#885f3d"
MARS_ROCK        = "#694f39"
MARS_SHADOW      = "#554331"
MARS_SKY         = "#c9a074"   # butterscotch, from the rover photograph

# --------------------------------------------------------------- the colony ---
# MODERN MODULAR SPACE HARDWARE, not art deco. Superseded 2026-09-10 from the
# reference screenshots in art/reference/ (Surviving Mars, a modular hab pack, an
# isometric Mars colony): white panelled hulls, faceted domes, glazed vaults, and
# colour used ONLY as an accent — orange hazard markings and the green of plants
# under glass. The previous vocabulary (fluting, brass banding, cream and teal)
# is gone; see GAME-PLAN.md §4.
HULL        = "#e6e3dc"   # off-white panelled hull, the colony's dominant surface
HULL_SHADE  = "#b9b7b1"   # the same hull one step down, for panel breaks
STRUCTURE   = "#6f7376"   # grey structural frame, legs, trusses
DARKMET     = "#3f4346"   # charcoal: collars, seals, hardware
HAZARD      = "#d2622f"   # orange. Markings and warnings ONLY — never a surface
GLASS       = "#8fc0bb"   # glazing
PLANT       = "#4f8248"   # what is growing under the glass
LIT         = "#ffd9a0"   # warm interior light spilling out

# Kept so older scripts still import cleanly; both now resolve to hull tones.
CREAM   = HULL
TEAL    = STRUCTURE
BRASS   = HAZARD
RUST    = HAZARD
AMBER   = LIT

def hex_to_rgba(h, alpha=1.0):
    """Blender wants linear floats; the palette is written as sRGB hex."""
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]

    def to_linear(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return tuple(to_linear(c) for c in srgb) + (alpha,)


def material(name, hex_colour, roughness=0.7, metallic=0.0, emission=0.0):
    """A principled material. Reused by name so the kit shares one material set."""
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = hex_to_rgba(hex_colour)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission > 0.0:
        bsdf.inputs["Emission Color"].default_value = hex_to_rgba(hex_colour)
        bsdf.inputs["Emission Strength"].default_value = emission
    return mat


def hardware_material(name, hex_colour, roughness=0.55, metallic=0.0,
                      dust=0.60, grime=0.22, emission=0.0):
    """
    A surfaced material, as opposed to a flat colour field.

    THE FIRST SPRITE PASS LOOKED LIKE COLOURED PAPER, and the reason was that every
    material was a single Base Color with a constant roughness. Real hardware reads
    as real because of three things this builds:

      1. DUST ON UPWARD FACES. Driven by the surface normal's Z, so it accumulates
         on tops and shoulders and leaves vertical walls clean — which is exactly
         what dust does, and doubly right here because dust on the arrays is a
         mechanic the simulation already models.
      2. ROUGHNESS VARIATION. A constant roughness is what makes plastic look like
         plastic; breaking it with noise is most of what sells a used surface.
      3. GRIME IN THE BASE COLOUR. Slight tonal drift so a large panel is not one
         uniform value across its whole area.

    Everything is procedural — no texture files to import, atlas or lose.
    """
    if name in bpy.data.materials:
        return bpy.data.materials[name]

    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = nodes["Principled BSDF"]

    base = nodes.new("ShaderNodeRGB")
    base.outputs[0].default_value = hex_to_rgba(hex_colour)

    dust_rgb = nodes.new("ShaderNodeRGB")
    dust_rgb.outputs[0].default_value = hex_to_rgba(MARS_DUST)

    # --- dust mask: how far "up" does this surface face? ---
    geom = nodes.new("ShaderNodeNewGeometry")
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geom.outputs["Normal"], sep.inputs["Vector"])

    up_ramp = nodes.new("ShaderNodeValToRGB")
    up_ramp.color_ramp.elements[0].position = 0.18     # nothing clings to a wall
    up_ramp.color_ramp.elements[1].position = 0.72
    links.new(sep.outputs["Z"], up_ramp.inputs["Fac"])

    # Break the mask up, or the dust line is a perfect contour and reads as a decal.
    speck = nodes.new("ShaderNodeTexNoise")
    speck.inputs["Scale"].default_value = 14.0
    speck.inputs["Detail"].default_value = 6.0

    dust_mix = nodes.new("ShaderNodeMix")
    dust_mix.data_type = "RGBA"
    dust_mix.blend_type = "MIX"
    links.new(up_ramp.outputs["Color"], dust_mix.inputs["Factor"])

    speck_mul = nodes.new("ShaderNodeMath")
    speck_mul.operation = "MULTIPLY"
    speck_mul.inputs[1].default_value = dust
    links.new(speck.outputs["Fac"], speck_mul.inputs[0])

    dust_amount = nodes.new("ShaderNodeMath")
    dust_amount.operation = "MULTIPLY"
    links.new(up_ramp.outputs["Color"], dust_amount.inputs[0])
    links.new(speck_mul.outputs[0], dust_amount.inputs[1])
    links.new(dust_amount.outputs[0], dust_mix.inputs["Factor"])

    links.new(base.outputs[0], dust_mix.inputs[6])       # A
    links.new(dust_rgb.outputs[0], dust_mix.inputs[7])   # B

    # --- grime: slow tonal drift across large panels ---
    blotch = nodes.new("ShaderNodeTexNoise")
    blotch.inputs["Scale"].default_value = 3.4
    blotch.inputs["Detail"].default_value = 4.0

    grime_mix = nodes.new("ShaderNodeMix")
    grime_mix.data_type = "RGBA"
    grime_mix.blend_type = "MULTIPLY"
    grime_mix.inputs["Factor"].default_value = grime
    links.new(dust_mix.outputs[2], grime_mix.inputs[6])
    links.new(blotch.outputs["Color"], grime_mix.inputs[7])
    links.new(grime_mix.outputs[2], bsdf.inputs["Base Color"])

    # --- roughness variation ---
    rough_noise = nodes.new("ShaderNodeTexNoise")
    rough_noise.inputs["Scale"].default_value = 12.0
    rough_ramp = nodes.new("ShaderNodeMapRange")
    rough_ramp.inputs["To Min"].default_value = max(0.05, roughness - 0.18)
    rough_ramp.inputs["To Max"].default_value = min(1.0, roughness + 0.18)
    links.new(rough_noise.outputs["Fac"], rough_ramp.inputs["Value"])
    links.new(rough_ramp.outputs["Result"], bsdf.inputs["Roughness"])

    # Dust is never glossy, whatever it settled on.
    rough_dust = nodes.new("ShaderNodeMix")
    rough_dust.data_type = "FLOAT"
    links.new(dust_amount.outputs[0], rough_dust.inputs["Factor"])
    links.new(rough_ramp.outputs["Result"], rough_dust.inputs[2])
    rough_dust.inputs[3].default_value = 0.92
    links.new(rough_dust.outputs[0], bsdf.inputs["Roughness"])

    bsdf.inputs["Metallic"].default_value = metallic
    if emission > 0.0:
        bsdf.inputs["Emission Color"].default_value = hex_to_rgba(hex_colour)
        bsdf.inputs["Emission Strength"].default_value = emission
    return mat


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.curves):
        for item in list(block):
            if item.users == 0:
                block.remove(item)


def shade(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = False
    return obj


# --------------------------------------------------------- hardware grammar ---
#
# The vocabulary every module is built from. Modern modular spacecraft hardware:
# panel seams, faceted domes, portholes, hazard banding, airlock collars.

def panelled_drum(name, radius, height, panels=12, seam=0.018, location=(0, 0, 0)):
    """
    A cylinder broken into PANELS by recessed seams.

    Replaces the deco fluted drum. Fluting is ornament — a continuous decorative
    ripple; panelling is construction — discrete plates with joints between them.
    At sprite size that difference is most of what separates "built by engineers"
    from "built by an architect in 1930".
    """
    bpy.ops.mesh.primitive_cylinder_add(vertices=panels * 2, radius=radius,
                                        depth=height, location=location)
    drum = bpy.context.object
    drum.name = name
    for i, v in enumerate(drum.data.vertices):
        if (i % (panels * 2)) % 2 == 0:
            angle = math.atan2(v.co.y, v.co.x)
            v.co.x -= math.cos(angle) * seam
            v.co.y -= math.sin(angle) * seam
    return drum


def faceted_dome(name, radius, location, subdivisions=2, squash=1.0, bury=0.45):
    """
    A geodesic dome — the single most recognisable form in all three references.

    An icosphere left FLAT SHADED, so every triangular panel catches the light
    separately. Smooth-shading it would throw away the entire reason to use one.
    Built by burying the lower half rather than cutting it: from a fixed isometric
    camera the underside is never visible, and bisect has already silently deleted
    a whole habitat once.
    """
    x, y, z = location
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=radius,
                                          location=(x, y, z - radius * bury))
    dome = bpy.context.object
    dome.name = name
    dome.scale = (1.0, 1.0, squash)
    for poly in dome.data.polygons:
        poly.use_smooth = False
    return dome


def smooth_dome(name, radius, location, squash=1.0, bury=0.45):
    """A plain pressure dome, for hardware that is inflated rather than panelled."""
    x, y, z = location
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=radius,
                                         location=(x, y, z - radius * bury))
    dome = bpy.context.object
    dome.name = name
    dome.scale = (1.0, 1.0, squash)
    bpy.ops.object.shade_smooth()
    return dome


def barrel_vault(name, radius, length, location, rotation_z=0.0, bury=0.45):
    """A half-tube: the glazed greenhouse form, and the vehicle bay's shell."""
    x, y, z = location
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=radius, depth=length,
                                        location=(x, y, z - radius * bury))
    vault = bpy.context.object
    vault.name = name
    vault.rotation_euler = (math.radians(90), 0.0, rotation_z)
    bpy.ops.object.shade_smooth()
    return vault


def collar(name, radius, z, thickness=0.045, location=(0, 0, 0)):
    """
    A dark airlock collar. Where hardware JOINS hardware.

    This is the accent that replaced brass banding: brass said ornament, a collar
    says "this is a seal, and it opens".
    """
    bpy.ops.mesh.primitive_torus_add(
        major_radius=radius, minor_radius=thickness,
        major_segments=32, minor_segments=8,
        location=(location[0], location[1], location[2] + z))
    ring = bpy.context.object
    ring.name = name
    return ring


def porthole(name, centre, radius=0.075, normal_y=-1.0):
    """A lit window. What tells you people are inside."""
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=radius, depth=0.05,
                                        location=centre)
    win = bpy.context.object
    win.name = name
    win.rotation_euler = (math.radians(90), 0, 0)
    return win


def hazard_stripes(name, centre, half_extents, count=4, rotation=(0, 0, 0)):
    """
    Orange diagonal markings on a pale plate. Used on pads, aprons and doors —
    the only place saturated colour appears anywhere on the colony.
    """
    made = []
    for i in range(count):
        t_i = (i + 0.5) / count
        dx = (t_i - 0.5) * 2.0 * half_extents[0]
        bpy.ops.mesh.primitive_cube_add(
            size=2.0,
            location=(centre[0] + dx, centre[1], centre[2] + half_extents[2]))
        bar = bpy.context.object
        bar.name = "%s_%d" % (name, i)
        bar.scale = (half_extents[0] / (count * 2.6), half_extents[1] * 0.92, 0.012)
        bar.rotation_euler = rotation
        made.append(bar)
    return made


def legs(name, centre, spread, height, radius=0.035, count=4):
    """Short landing legs. Pods in the references sit ON the ground, not in it."""
    made = []
    for i in range(count):
        a = (i + 0.5) / count * math.tau
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=8, radius=radius, depth=height,
            location=(centre[0] + math.cos(a) * spread,
                      centre[1] + math.sin(a) * spread,
                      centre[2] + height * 0.5))
        leg = bpy.context.object
        leg.name = "%s_%d" % (name, i)
        made.append(leg)
    return made


def box(name, center, half_extents, rotation=(0.0, 0.0, 0.0)):
    """
    A box specified by its CENTRE and HALF-EXTENTS.

    Exists to kill a bug that hit twice. `primitive_cube_add(size=1.0)` makes a cube
    one unit ACROSS, so a subsequent scale of s gives a half-extent of s/2 — and
    anything positioned by treating s as the half-extent lands at double the
    distance. The infirmary's cornice and the storage depot's canopy posts both
    rendered floating in space beside their buildings for exactly this reason, and
    both looked like modelling mistakes rather than arithmetic ones.
    """
    bpy.ops.mesh.primitive_cube_add(size=2.0, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = half_extents
    obj.rotation_euler = rotation
    return obj


def deck(name, centre, radius, height=0.06):
    """A low circular base plate. Replaces the deco stepped plinth (a ziggurat)."""
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=radius, depth=height,
                                        location=(centre[0], centre[1], centre[2] + height * 0.5))
    plate = bpy.context.object
    plate.name = name
    return plate


def corridor(name, start, end, radius=0.30):
    """
    A pressurised tube between two modules. THE PIECE THAT MAKES IT A BASE rather
    than scattered buildings — connection is what the eye reads as a colony.
    """
    import mathutils
    a = mathutils.Vector(start)
    b = mathutils.Vector(end)
    mid = (a + b) * 0.5
    span = (b - a).length
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=radius, depth=span,
                                        location=mid)
    tube = bpy.context.object
    tube.name = name
    direction = (b - a).normalized()
    tube.rotation_mode = "QUATERNION"
    tube.rotation_quaternion = direction.to_track_quat("Z", "Y")
    return tube


# ------------------------------------------------------------------ staging ---

def mars_ground(size=40.0, name="Ground"):
    """
    The planet under the colony. Displaced so it is not a flat card — a base on a
    perfectly flat plane reads as a diagram, not a place.
    """
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=320, y_subdivisions=320,
                                    size=size, location=(0, 0, 0))
    ground = bpy.context.object
    ground.name = name
    # SMOOTH, and finely subdivided. At 120 segments and flat shading the displaced
    # plane read as a faceted low-poly card — every triangle visible — which is a
    # different art style, not the one chosen.
    bpy.ops.object.shade_smooth()

    tex = bpy.data.textures.new("MarsNoise", type="CLOUDS")
    tex.noise_scale = 3.2
    disp = ground.modifiers.new("Displace", type="DISPLACE")
    disp.texture = tex
    disp.strength = 0.55
    disp.mid_level = 0.5

    # A second, finer pass for surface grain.
    fine = bpy.data.textures.new("MarsGrain", type="CLOUDS")
    fine.noise_scale = 0.6
    grain = ground.modifiers.new("Grain", type="DISPLACE")
    grain.texture = fine
    grain.strength = 0.12
    grain.mid_level = 0.5
    return ground


def isometric_camera(target=(0, 0, 0.8), scale=9.0, distance=26.0):
    """
    Orthographic and locked to a true isometric angle, because the base view is a
    2D screen: every module must be rendered on the SAME projection or the kit
    will not line up when Unity composites the pieces.

    AIMED WITH A CONSTRAINT, not with hand-written Euler angles. Setting the angle
    and hoping it happened to point at the base put the whole colony in one corner
    of the first render with two thirds of the frame empty ground. Position along
    the isometric axis, then TRACK_TO the subject: the angle is then correct by
    construction and the subject is centred by construction.
    """
    import mathutils
    axis = mathutils.Vector((1.0, -1.0, 1.0)).normalized()
    origin = mathutils.Vector(target) + axis * distance

    bpy.ops.object.empty_add(location=target)
    focus = bpy.context.object
    focus.name = "CameraFocus"

    bpy.ops.object.camera_add(location=origin)
    cam = bpy.context.object
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = scale
    track = cam.constraints.new(type="TRACK_TO")
    track.target = focus
    track.track_axis = "TRACK_NEGATIVE_Z"
    track.up_axis = "UP_Y"
    bpy.context.scene.camera = cam
    return cam


def mars_light():
    """
    Mars gets about 43% of Earth's sunlight and the sky scatters it warm and dusty.
    A hard white key would read as the Moon.

    THE KEY RAKES ACROSS THE SUBJECT. This is what actually fixed "the sprites look
    flat, like one colour". The first versions put the sun up and slightly behind
    the CAMERA, so every face the camera could see was a lit face and nothing fell
    into shadow — no amount of surface texture rescues a form with no dark side.
    The sun now comes from the front-left while the camera sits front-right, so
    every module has a lit side, a shaded side and a terminator between them.

    Aimed with a constraint rather than hand-written Euler angles, for the same
    reason the camera is: an angle typed by hand is an angle nobody can verify.
    """
    import mathutils

    bpy.ops.object.empty_add(location=(0, 0, 0.4))
    aim = bpy.context.object
    aim.name = "LightAim"

    def aimed(kind, direction, distance, energy, colour, size=None, angle=None):
        pos = mathutils.Vector(direction).normalized() * distance + mathutils.Vector((0, 0, 0.4))
        bpy.ops.object.light_add(type=kind, location=pos)
        light = bpy.context.object
        light.data.energy = energy
        light.data.color = hex_to_rgba(colour)[:3]
        if size is not None:
            light.data.size = size
        if angle is not None:
            light.data.angle = angle
        track = light.constraints.new(type="TRACK_TO")
        track.target = aim
        track.track_axis = "TRACK_NEGATIVE_Z"
        track.up_axis = "UP_Y"
        return light

    # KEY: front-LEFT and fairly low, against a camera sitting front-right and high.
    # A small angular size keeps the shadow edge hard, which is most of what reads
    # as sunlight rather than as a softbox.
    # HIGHER THAN IT LOOKS IT SHOULD BE. A low raking sun gives the best form, but
    # it also throws a shadow the length of the frame — and a sprite's cast shadow
    # is part of its image, so long shadows meant every sprite's content box filled
    # its entire canvas and the buildings could not be cropped tight. Roughly 50
    # degrees keeps the light off the camera axis, so forms still have a lit and a
    # shaded side, while the shadow stays close to its building.
    sun = aimed("SUN", (-1.0, -0.75, 1.45), 20.0, 6.2, "#fff0d8",
                angle=math.radians(0.55))

    # BOUNCE off the dust, filling the shaded side without erasing it. Deliberately
    # much weaker than the key — this is the ratio that decides whether a form reads.
    bounce = aimed("AREA", (0.95, 0.75, 0.28), 9.0, 90.0, "#c08a5a", size=12.0)

    # SKY COMES FROM THE WORLD, NOT FROM A LAMP.
    #
    # It used to be a big area light directly overhead, and a glass dome is a
    # mirror: it reflected that lamp as a hard white disc sitting on top of the
    # greenhouse, obscuring the garden the dome exists to show. A world background
    # lights the scene from every direction at once, so there is nothing for the
    # glass to reflect as an object — and it is closer to the truth anyway, since
    # Mars's sky is a bright dome and not a panel hanging over the colony.
    world = bpy.context.scene.world or bpy.data.worlds.new("World")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = hex_to_rgba("#b9c6d0")
    bg.inputs[1].default_value = 0.42
    return sun, bounce


def configure_render(path, resolution=1400, samples=96, transparent=False):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x = resolution
    scene.render.resolution_y = resolution
    scene.render.film_transparent = transparent
    scene.render.filepath = path

    # A visible sky only for full scenes. Sprites are cut out over transparency, but
    # the world set up by mars_light() still LIGHTS them — film_transparent hides the
    # background from the alpha without switching off its contribution.
    if not transparent:
        world = scene.world or bpy.data.worlds.new("World")
        scene.world = world
        world.use_nodes = True
        world.node_tree.nodes["Background"].inputs[0].default_value = hex_to_rgba(MARS_SKY)
        world.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    return scene
