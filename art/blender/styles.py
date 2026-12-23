"""
Design-language variants for the module kit.

    used by build_variants.py

Each style is a complete visual position — palette AND material behaviour AND how
much of the building is glass — not a recolour. Swapping only hex codes produces
four pictures of the same building, which tells you nothing about direction.

The geometry is IDENTICAL across all four. That is deliberate: it isolates the
design language so the comparison is about the language and not about which
variant happened to get the nicer shapes.
"""
import bpy
import sys
import os

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from kit import hex_to_rgba, hardware_material, material, MARS_DUST


def glass_material(name, tint, roughness=0.05, ior=1.45, alpha_hint=1.0):
    """
    REAL transmissive glass, not a tinted emissive stand-in.

    The previous kit faked glazing with a flat teal surface at low roughness, which
    reads as painted plastic — you cannot see through it, so a greenhouse is a
    green lump rather than a building with plants inside. This transmits, so
    whatever is behind the glass is actually visible through it, which is the whole
    reason to build a glasshouse.
    """
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = hex_to_rgba(tint)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Transmission Weight"].default_value = 1.0
    bsdf.inputs["IOR"].default_value = ior
    # Thin glazing, not solid blocks of glass.
    if "Thin Film Thickness" in bsdf.inputs:
        bsdf.inputs["Thin Film Thickness"].default_value = 320.0
    mat.use_screen_refraction = True
    return mat


class Style(object):
    """One design language. Every module builder asks it for surfaces."""

    def __init__(self, key, name, blurb, palette, glass_tint,
                 hull_rough=0.5, hull_metal=0.0, dust=0.55,
                 glass_rough=0.05, accent_is_structural=False):
        self.key = key
        self.name = name
        self.blurb = blurb
        self.palette = palette
        self.glass_tint = glass_tint
        self.hull_rough = hull_rough
        self.hull_metal = hull_metal
        self.dust = dust
        self.glass_rough = glass_rough
        self.accent_is_structural = accent_is_structural

    # --- surfaces every builder uses ---
    def hull(self):
        return hardware_material("%s_hull" % self.key, self.palette["hull"],
                                 roughness=self.hull_rough, metallic=self.hull_metal,
                                 dust=self.dust)

    def hull_shade(self):
        return hardware_material("%s_hull_shade" % self.key, self.palette["hull_shade"],
                                 roughness=self.hull_rough + 0.05,
                                 metallic=self.hull_metal, dust=self.dust + 0.05)

    def structure(self):
        return hardware_material("%s_structure" % self.key, self.palette["structure"],
                                 roughness=0.42, metallic=max(self.hull_metal, 0.45),
                                 dust=self.dust * 0.7)

    def dark(self):
        return hardware_material("%s_dark" % self.key, self.palette["dark"],
                                 roughness=0.38, metallic=0.6, dust=self.dust * 0.6)

    def accent(self):
        return hardware_material("%s_accent" % self.key, self.palette["accent"],
                                 roughness=0.45, metallic=0.0, dust=self.dust * 0.35)

    def deck(self):
        return hardware_material("%s_deck" % self.key, self.palette["deck"],
                                 roughness=0.65, dust=self.dust + 0.15)

    def glass(self):
        return glass_material("%s_glass" % self.key, self.glass_tint,
                              roughness=self.glass_rough)

    def glazing(self):
        """
        The clearest glass in the kit, for the greenhouse dome.

        Every style tints its glass to sit in its palette, which is right for a
        windscreen or a cupola and wrong for a garden: the dome's whole job is to
        show what is inside it, and a tinted dome rendered the planting as dark
        shapes in a smoked bowl. This keeps a trace of the style's hue and gets out
        of the way.
        """
        return glass_material("%s_glazing" % self.key, "#eef6f6",
                              roughness=max(0.005, self.glass_rough * 0.4))

    def plant(self):
        return material("%s_plant" % self.key, self.palette["plant"], roughness=0.8)

    def lit(self):
        return material("%s_lit" % self.key, self.palette["lit"],
                        roughness=0.2, emission=1.2)


STYLES = [
    Style(
        key="crystalline",
        name="Crystalline",
        blurb="Future modernism at its lightest. Glass is the structure, not the "
              "infill — full transparent domes and vaults on the slenderest possible "
              "white frames. The colony reads as something grown rather than landed.",
        palette=dict(hull="#f2f0ec", hull_shade="#d8d6d1", structure="#b7bcc0",
                     dark="#5c6367", accent="#4fd0c0", deck="#c9c6c0",
                     plant="#579a4e", lit="#eaf6ff"),
        glass_tint="#dff2f5", hull_rough=0.28, dust=0.30, glass_rough=0.02),

    Style(
        key="monolith",
        name="Monolith",
        blurb="Brutalist future. Cast regolith concrete in heavy masses, glazing set "
              "deep in thick walls. Built FROM Mars rather than shipped to it — the "
              "shielding is the architecture.",
        palette=dict(hull="#b0a396", hull_shade="#8f8375", structure="#6d6459",
                     dark="#3b3530", accent="#c8552f", deck="#8a7d70",
                     plant="#4a7a42", lit="#ffcf94"),
        glass_tint="#9fb2ae", hull_rough=0.82, dust=0.72, glass_rough=0.10),

    Style(
        key="alloy",
        name="Alloy",
        blurb="Polished metal and mirrored glass. Cool, precise and expensive — "
              "hardware that arrived complete and has never been improvised on. The "
              "sharpest read against Mars ochre of the four.",
        palette=dict(hull="#d5dadd", hull_shade="#a9b1b6", structure="#7f8a92",
                     dark="#2f363b", accent="#f0b429", deck="#9aa3a9",
                     plant="#48864a", lit="#dceaff"),
        glass_tint="#bcd6e6", hull_rough=0.16, hull_metal=0.55, dust=0.34,
        glass_rough=0.01),

    Style(
        key="signal",
        name="Signal",
        blurb="Colour-blocked utility modernism. White planes with saturated "
              "structural colour — the frame, the collars and the ribs are the "
              "palette. Bauhaus by way of a launch pad, and the most legible at a "
              "glance.",
        palette=dict(hull="#f4f1ea", hull_shade="#dcd7cc", structure="#e2573f",
                     dark="#2b3138", accent="#f2b53c", deck="#c4bfb5",
                     plant="#3f8f4a", lit="#fff2cf"),
        glass_tint="#cfe6df", hull_rough=0.38, dust=0.38, glass_rough=0.04,
        accent_is_structural=True),
]

# ALLOY is the chosen direction (2026-09-10). Polished metal and mirrored glass
# read sharpest against Mars ochre, which is the contrast the whole base view
# depends on.
CHOSEN = "alloy"

_current = [s for s in STYLES if s.key == CHOSEN][0]


def use(style):
    global _current
    _current = style


def current():
    return _current
