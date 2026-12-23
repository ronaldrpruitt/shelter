"""
Exports the hi-fi kit as compact real-time models for the browser game.

    Blender -b --factory-startup -P art/blender/export_web.py -- OUTDIR [Name Name...]

One file per model, web/public/models/<Name>.bin, holding an indexed triangle mesh whose
look is baked into the vertices (colour x ambient occlusion, metalness, roughness, glow),
so a whole building is two draw calls: solid and glass. Layout, little endian:
    u32 magic 'SHL1', u32 vertices, u32 solidIndices, u32 glassIndices, f32 scale
    i16x4 position/scale (w unused), i8x4 normal, u8x4 rgb+ao, u8x4 metal rough glow kind, u8x4 uv+0
    u32 indices, solid then glass
Axes are three.js axes: x right, y up, z toward the viewer.
"""
import os, random, sys
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
OUT, ONLY = args[0], set(",".join(args[1:]).split(",")) if len(args) > 1 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import hifi_kit as K
from hifi_kit import *

RAYS = 26
#        colour     metal rough glow kind      (kind 1 = solar cells, 2 = foliage, 3 = ice/ore, 4 = seamless, 5 = fabric)
LOOK = {
    "hull": ("#dcd8d0", 0, .5, 0, 0), "hull2": ("#a3a29e", .1, .5, 0, 0), "grey": ("#7b8086", 1, .42, 0, 0),
    "dark": ("#2a2d31", 0, .55, 0, 0), "frame": ("#dfe2e2", 1, .3, 0, 0), "orange": ("#c05f2c", 0, .55, 0, 0),
    "foil": ("#e6ab4a", 1, .28, 0, 0), "deck": ("#75685d", 0, .8, 0, 0), "rubber": ("#1f1d1c", 0, .85, 0, 0),
    "soil": ("#452c1c", 0, .95, 0, 0), "berm": ("#9a5f41", 0, .97, 0, 0), "warm": ("#ffb25c", 0, .5, .42, 0),
    "warmdim": ("#ffa552", 0, .5, .2, 0), "white": ("#fff0d8", 0, .5, .8, 0), "cyan": ("#6fdcff", 0, .5, .5, 0),
    "paver": ("#b3866a", 0, .62, 0, 0), "brass": ("#caa05a", 1, .3, 0, 0), "pane": ("#23404f", .5, .1, .05, 4),
    "red": ("#ff3b1f", 0, .5, 1, 0), "cells": ("#1a3a78", .3, .2, 0, 1), "glass": ("#cfeee8", 0, .05, 0, 0),
    "ice": ("#cfe0e4", 0, .22, 0, 3), "ore": ("#6e4a34", .55, .5, 0, 3), "char": ("#2b211d", 0, .9, 0, 0), "mono": ("#0d0e12", .6, .12, 0, 4),
    "suit": ("#d9d5cb", 0, .9, 0, 5), "shell": ("#e4e1da", 0, .38, 0, 4), "visor": ("#c08a35", 1, .1, 0, 4), "stripe": ("#b0482a", 0, .7, 0, 4),
    "carbon": ("#25282d", .3, .34, 0, 4), "basalt": ("#6b584e", 0, .78, 0, 0), "print": ("#b07a56", 0, .88, 0, 0), "print2": ("#8d5d40", 0, .88, 0, 0),
    "enemy": ("#2c292c", .25, .45, 0, 0), "mark": ("#a8221a", 0, .5, 0, 0), "redlit": ("#e0301a", 0, .5, .6, 0),       # raiders; redlit is steady, red blinks
    "solar": ("#1d3570", .35, .16, 0, 4),                                             # cells too small to draw a grid on
    "leaf0": ("#5aa83c", 0, .6, 0, 2), "leaf1": ("#37893b", 0, .6, 0, 2),
    "leaf2": ("#93c544", 0, .6, 0, 2), "leaf3": ("#469a5e", 0, .6, 0, 2),
}
PAVER, BRASS, PANE = surface("paver", "#b3866a"), surface("brass", "#caa05a"), surface("pane", "#23404f")
BERM = surface("berm", "#9a5f41")
ICE, ORE, CHAR, MONO = surface("ice", "#b9e6f2"), surface("ore", "#a86a3c"), surface("char", "#2b211d"), surface("mono", "#0d0e12")
CARBON, BASALT, PRINT, PRINT2 = surface("carbon", "#25282d"), surface("basalt", "#6b584e"), surface("print", "#b07a56"), surface("print2", "#8d5d40")
ENEMY, MARK, REDLIT = surface("enemy", "#2c292c"), surface("mark", "#a8221a"), surface("redlit", "#e0301a")
SOLAR = surface("solar", "#1d3570", .35, .16)


# -------------------------------------------------------------------- models ---
def vault(x, y, rz, L=5.0, R=1.15):
    M = T(x, y, 0, rz)
    box(M @ T(0, 0, .12), 2.65, L + .3, .5, DECK); box(M @ T(0, 0, .38), 2.42, L, .22, HULL2)
    bm = bmesh.new()
    rows = [[bm.verts.new((R * math.cos(math.pi * j / 10), yy, .48 + R * math.sin(math.pi * j / 10))) for j in range(11)]
            for yy in (-L / 2, L / 2)]
    for j in range(10):
        bm.faces.new((rows[0][j], rows[0][j + 1], rows[1][j + 1], rows[1][j]))
    obj("vault", bm, GLASS, M, smooth=True)
    for i in range(7):
        P = M @ T(0, -L / 2 + L * i / 6, .48)
        pts = [P @ Vector((R * math.cos(math.pi * j / 10), 0, R * math.sin(math.pi * j / 10))) for j in range(11)]
        for p, q in zip(pts, pts[1:]):
            rod(p, q, .05, FRAME, 6)
    for k in (.25, .5, .75):
        p = Vector((R * math.cos(math.pi * k), 0, .48 + R * math.sin(math.pi * k)))
        rod(M @ (p + Vector((0, -L / 2, 0))), M @ (p + Vector((0, L / 2, 0))), .035, FRAME, 6)
    for s in (-1, 1):
        cyl(M @ T(0, s * (L / 2 + .02), .48, 0, math.pi / 2) @ T(0, 0, -.1), R + .05, .2, HULL, seg=32)
        box(M @ T(0, s * (L / 2 + .15), .95), .6, .1, .8, ORANGE if s < 0 else GREY)
        box(M @ T(s * .62, 0, .56), .75, L - .5, .16, SOIL)
        for i in range(10):
            p = M @ Vector((s * .62, -L / 2 + .55 + i * (L - 1.1) / 9, .8))
            foliage(p.x, p.y, p.z, .27)
        box(M @ T(s * .5, 0, 1.36), .06, L - .7, .04, WHITE, 0)


def habitat1():
    drum(0, 0, 2.0, 1.15, 16); shell_dome(0, 0, 1.15, 1.92, 2, .85, .1); airlock(.2, -1.85, -math.pi / 2)


def habitat2():
    drum(0, 0, 3.3, 1.35, 24); shell_dome(0, 0, 1.35, 3.18, 3, .82, .06)
    cyl(T(0, 0, 3.86), .62, .32, HULL2, seg=24); torus(T(0, 0, 4.18), .6, .05, GREY, 32); cyl(T(0, 0, 4.17), .42, .08, CYAN, seg=24)
    rod((.3, .2, 4.1), (.3, .2, 5.3), .025, GREY, 6); box(T(.3, .2, 5.3), .09, .09, .09, RED, 0)
    airlock(-1.2, -3.0, -math.pi / 2 - .35)


def greenhouse1():
    vault(-1.45, 0, 0); vault(1.45, 0, 0)
    box(T(0, 0, .75), .9, .9, .9, HULL); box(T(0, -.46, .8), .5, .04, .35, WARM, 0)


def greenhouse2():
    r = 3.05
    drum(0, 0, r, .8, 22, windows=False); glass_dome(0, 0, .8, r - .08); cyl(T(0, 0, .66), r - .2, .16, SOIL)
    for rr, n in ((2.5, 22), (1.9, 16)):
        for i in range(n):
            if i % 6:
                a = TAU * i / n; foliage(rr * math.cos(a), rr * math.sin(a), .98, .29)
    torus(T(0, 0, .84), 1.42, .1, HULL2, 40); cyl(T(0, 0, .78), 1.3, .14, DECK, seg=32)
    for a in range(5):
        tree(.8 * math.cos(a * 1.26), .8 * math.sin(a * 1.26), .86, random.uniform(.6, 1.1))
    tree(0, 0, .86, 1.5)
    for i in range(6):
        a = TAU * i / 6 + .3; box(T(2.05 * math.cos(a), 2.05 * math.sin(a), 1.85, a), .1, .7, .05, WHITE, 0)
    airlock(.3, -r + .1, -math.pi / 2)


def lifesupport(t2=False):
    cyl(T(0, 0, -.15), 2.4, .32, DECK, seg=8)
    tanks = [(-.8, .85, 2.4, .7), (.85, .75, 2.8, .7), (-.7, -.85, 1.6, .58), (.9, -.95, 2.0, .58)]
    for tx, ty, h, r in tanks:
        h *= 1.25 if t2 else 1
        cyl(T(tx, ty, .15), r, h, HULL, seg=32)
        for q in (.2, .5, .8):
            torus(T(tx, ty, .15 + h * q), r + .01, .045, GREY, 32)
        obj("cap", half_ico(r, 3, .55), HULL2, T(tx, ty, .15 + h), smooth=True)
        cyl(T(tx, ty, .15 + h * .62), r + .015, h * .1, ORANGE, seg=32, bevel=0); rod((tx, ty, h + .4), (tx, ty, h + .85), .06, GREY, 8)
    for a, b in (((-.8, .85, 3.0), (.85, .75, 3.0)), ((-.7, -.85, .5), (.9, -.95, .5)), ((-.8, .85, .6), (-.7, -.85, .6)), ((.85, .75, 1.2), (.9, -.95, 1.2))):
        rod(a, b, .08, FOIL, 8)
    box(T(.1, -.3, .8), .5, .5, 1.2, GREY); box(T(.1, -.57, 1.05), .32, .04, .32, CYAN, 0)


def generator(t2=False):
    for i, (x, y) in enumerate(((-1.95, 1.45), (1.95, 1.45), (-1.95, -1.45), (1.95, -1.45))):
        M = T(x, y, 1.15, 0, math.radians(30))
        box(M, 3.5, 2.1, .07, GREY); box(M @ T(0, 0, .045), 3.36, 1.98, .03, CELLS, 0); box(M @ T(0, 0, .065), .06, 2.05, .03, FRAME, 0)
        rod((x, y, -.1), (x, y, 1.1), .09, GREY, 10); box(T(x, y, .05), .7, .7, .2, DECK)
    box(T(0, 0, .35), .6, .5, .7, HULL2); box(T(0, -.26, .45), .3, .03, .12, WARM, 0)
    if t2:
        for x in (-.9, .9):
            box(T(x, 0, .3), .55, .55, .6, DARK); box(T(x, -.29, .4), .3, .03, .1, CYAN, 0)


def workshop():
    box(T(0, 0, .0), 5.2, 4.4, .24, DECK); box(T(0, 0, .95), 4.7, 3.9, 1.7, HULL2, .06)
    for i in range(8):
        for s in (-1, 1):
            box(T(-2.05 + i * .585, s * 1.96, .95), .5, .07, 1.5, HULL if i % 3 else GREY)
    for i in range(4):                                         # north-light roof: the maker's hall
        x = -1.76 + i * 1.175
        bm = bmesh.new()
        v = [bm.verts.new(p) for p in ((-.58, -1.95, 0), (.58, -1.95, 0), (.58, -1.95, .75), (-.58, 1.95, 0), (.58, 1.95, 0), (.58, 1.95, .75))]
        for f in ((0, 1, 2), (3, 5, 4), (0, 2, 5, 3), (1, 4, 5, 2), (0, 3, 4, 1)):
            bm.faces.new([v[k] for k in f])
        obj("saw", bm, HULL, T(x, 0, 1.8), .03); box(T(x + .6, 0, 2.15), .04, 3.5, .45, WARM, 0)
    box(T(-.3, -2.0, .78), 1.9, .1, 1.35, DARK); box(T(-.3, -2.06, .72), 1.7, .04, 1.1, WARM, 0)
    for k in range(5):
        box(T(-1.0 + k * .36, -2.09, .3 + .0 * k), .16, .04, .18, ORANGE, 0)
    box(T(-.3, -2.65, .1), 2.1, 1.0, .1, GREY); box(T(1.7, -2.4, .4), .7, .6, .6, ORANGE); cyl(T(2.0, .9, 2.3), .2, 1.2, GREY, seg=16)
    rod((-2.0, -2.6, .1), (-2.0, -2.6, 3.4), .07, ORANGE, 8); rod((-2.0, -2.6, 3.3), (.4, -2.6, 3.3), .06, ORANGE, 8); rod((.1, -2.6, 3.3), (.1, -2.6, 2.4), .015, DARK, 5)


def laboratory():
    drum(0, 0, 2.2, 1.2, 18); cyl(T(0, 0, 1.2), 2.15, .15, HULL2); drum(0, 0, 1.45, 1.0, 12, z=1.4, lit=1)
    cyl(T(0, 0, 2.4), 1.5, .12, HULL2, seg=32); obj("obs", half_ico(1.05, 3, .8), HULL, T(0, 0, 2.5), smooth=True)
    box(T(0, -.5, 3.05, 0, -.7), .34, 1.1, .1, DARK, 0); cyl(T(0, -.35, 2.9, 0, .75), .2, 1.3, FOIL, seg=16)
    for a in (.6, 2.4):
        box(T(1.75 * math.cos(a), 1.75 * math.sin(a), 1.5, a), .5, .7, .4, GREY)
    airlock(.1, -2.05, -math.pi / 2)


def fuelplant():
    box(T(0, 0, .02), 5.0, 4.0, .26, DECK)
    for y in (.75, -.75):
        M = T(-1.0, y, 1.0, 0, 0, math.pi / 2)
        cyl(M @ T(0, 0, -1.2), .62, 2.4, HULL, seg=32)
        for q in (-1.2, 1.2):
            bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=.62)
            bmesh.ops.scale(bm, vec=(1, 1, .5), verts=bm.verts); obj("e", bm, HULL2, M @ T(0, 0, q), smooth=True)
        cyl(M @ T(0, 0, -.2), .635, .4, ORANGE, seg=32, bevel=0)
        for q in (-.8, .8):
            box(T(-1.0 + q, y, .35), .18, 1.0, .6, GREY)
    for x, y, h, r in ((1.1, .9, 3.2, .4), (1.95, .5, 2.5, .3), (1.2, -.6, 2.1, .46)):
        cyl(T(x, y, .1), r, h, FOIL if r < .45 else HULL2, seg=24); obj("c", half_ico(r, 3, .6), GREY, T(x, y, .1 + h), smooth=True)
        for q in range(1, 5):
            torus(T(x, y, .1 + h * q / 5), r + .02, .035, GREY, 24)
    for p in (((-.0, .75, 1.6), (1.1, .9, 1.6)), ((1.1, .9, 2.6), (1.95, .5, 2.2)), ((1.95, .5, 1.0), (1.2, -.6, 1.0)), ((0, -.75, .6), (1.2, -.6, .6))):
        rod(*p, .08, FRAME, 8)
    rod((2.1, 1.5, .1), (2.1, 1.5, 4.3), .07, GREY, 8); box(T(2.1, 1.5, 4.35), .14, .14, .16, RED, 0)
    box(T(2.0, -1.2, .7), .8, .9, 1.2, HULL); box(T(2.0, -1.67, .85), .5, .04, .5, CYAN, 0)


def comms(t2=False):
    s = 1.25 if t2 else 1
    cyl(T(0, 0, -.1), 1.2, .35, DECK, seg=24); box(T(1.2, -.5, .45), .8, .7, .9, HULL); box(T(1.2, -.87, .5), .4, .03, .3, WARM, 0)
    P = lambda t, h: ((.6 - .33 * h / 3.4) * math.cos(t), (.6 - .33 * h / 3.4) * math.sin(t), h)
    for a in range(3):
        p, q = TAU * a / 3, TAU * (a + 1) / 3
        rod(P(p, 0), P(p, 3.4), .055, FRAME, 8)
        for k in range(5):
            rod(P(p, k * .68), P(q, k * .68 + .68), .028, FRAME, 5)
    bm = bmesh.new(); prev = None
    for k in range(8):
        r = 1.8 * s * k / 7 + .01
        ring = [bm.verts.new((r * math.cos(TAU * j / 40), r * math.sin(TAU * j / 40), .19 / s * r * r)) for j in range(40)]
        if prev:
            for j in range(40):
                bm.faces.new((prev[j], prev[(j + 1) % 40], ring[(j + 1) % 40], ring[j]))
        prev = ring
    D = T(0, 0, 3.7, math.radians(-22), math.radians(46))
    obj("dish", bm, HULL, D, smooth=True).modifiers.new("s", "SOLIDIFY").thickness = .05
    torus(D @ T(0, 0, .6 * s), 1.8 * s, .05, GREY, 40)
    for a in range(3):
        rod(D @ Vector((1.2 * math.cos(a * 2.09), 1.2 * math.sin(a * 2.09), .28)), D @ Vector((0, 0, 1.5)), .028, GREY, 5)
    box(D @ T(0, 0, 1.5), .2, .2, .25, ORANGE); box(T(0, 0, 3.75), .5, .5, .5, GREY); box(D @ T(0, 0, 1.68), .1, .1, .1, RED, 0)


def infirmary():
    box(T(0, 0, 0), 4.4, 3.6, .26, DECK); box(T(0, 0, 1.0), 3.8, 3.0, 1.75, HULL, .3); box(T(0, 0, 1.95), 3.2, 2.4, .25, HULL2, .1)
    for s in (-1, 1):
        box(T(s * 1.92, 0, 1.15), .06, 2.1, .5, WARM, .02)
        for x in (-1.25, 1.25):
            box(T(x, s * 1.52, 1.15), .8, .06, .5, WARM, .02)
    box(T(0, 0, 2.1), .42, 1.3, .08, RED, 0); box(T(0, 0, 2.1), 1.3, .42, .08, RED, 0)   # reads from above
    airlock(0, -1.35, -math.pi / 2); box(T(1.3, .7, 2.2), .7, .6, .4, GREY)


def radiationshelter():
    bm = half_ico(2.9, 4, .55)
    for v in bm.verts:
        v.co += v.co.normalized() * noise.fractal(v.co * .9, 1, 2, 4) * .16
    obj("berm", bm, BERM, T(0, 0, -.05), smooth=True)
    drum(0, 0, 1.0, .4, 10, z=1.42, lit=1); cyl(T(0, 0, 1.82), 1.0, .14, HULL2, seg=24); rod((.3, .3, 1.9), (.3, .3, 3.0), .05, GREY, 8)
    airlock(0, -2.2, -math.pi / 2)
    for s in (-1, 1):
        box(T(s * .95, -2.5, .6), .3, 1.3, 1.2, HULL2)


def storagedepot():
    box(T(0, 0, 0), 4.6, 3.8, .24, DECK)
    mats = [HULL, ORANGE, HULL2, GREY, HULL, FOIL]
    for i in range(3):
        for j in range(2):
            for k in range(2 if (i + j) % 3 else 1):
                m = mats[(i * 2 + j + k * 3) % 6]; M = T(-1.35 + i * 1.35, -.8 + j * 1.6, .55 + k * .82)
                box(M, 1.18, 1.4, .76, m, .04)
                for q in (-.45, 0, .45):
                    box(M @ T(q, 0, 0), .07, 1.44, .8, DARK, 0)
    for x in (-2.15, 2.15):
        for y in (-1.75, 1.75):
            rod((x, y, .1), (x, y, 2.7), .07, FRAME, 8)
    for y in (-1.75, 1.75):
        rod((-2.15, y, 2.7), (2.15, y, 2.7), .07, FRAME, 8)
    rod((-.2, -1.75, 2.75), (-.2, 1.75, 2.75), .1, ORANGE, 8); box(T(-.2, .3, 2.6), .4, .4, .3, DARK)
    for x in (-2.15, 2.15):
        box(T(x, -1.75, 2.8), .3, .14, .1, WHITE, 0)


def vehiclebay():
    box(T(0, 0, 0), 4.6, 5.0, .24, DECK); L, R = 3.9, 1.95
    for i in range(7):
        y = .35 - L / 2 + L * (i + .5) / 7
        bm = bmesh.new()
        A = [[bm.verts.new((r * math.cos(math.pi * j / 16), yy, .1 + r * math.sin(math.pi * j / 16))) for j in range(17)] for r, yy in ((R, y - .25), (R, y + .25), (R - .1, y + .25), (R - .1, y - .25))]
        for q in range(4):
            for j in range(16):
                bm.faces.new((A[q][j], A[(q + 1) % 4][j], A[(q + 1) % 4][j + 1], A[q][j + 1]))
        obj("rib", bm, HULL if i % 2 else HULL2, None)
        P = [Vector((( R - .04) * math.cos(math.pi * j / 12), y + .28, .1 + (R - .04) * math.sin(math.pi * j / 12))) for j in range(13)]
        for a, b in zip(P, P[1:]):
            rod(a, b, .06, GREY, 5)
    cyl(T(0, 2.3, .1, 0, math.pi / 2), R - .05, .1, HULL2, seg=32)
    for x in (-1, 0, 1):
        box(T(x * .9, .3, 1.55 - .2 * abs(x)), .1, 3.2, .05, WHITE, 0)
    for k in range(6):
        box(T(-1.25 + .5 * k, -2.2, .14), .22, .45, .03, ORANGE, 0)
    box(T(1.35, 1.6, .5), .6, .8, .8, ORANGE); box(T(-1.4, 1.5, .4), .5, .9, .6, GREY)


def pad():
    cyl(T(0, 0, -.2), 4.3, .42, DECK, seg=8, bevel=.06); cyl(T(0, 0, .2), 4.0, .05, DARK, seg=8)
    torus(T(0, 0, .25), 2.75, .045, ORANGE, 56); torus(T(0, 0, .25), 2.45, .025, HULL, 56)
    for i in range(24):
        M = T(0, 0, 0, TAU * i / 24)
        if i % 2:
            box(M @ T(3.35, 0, .255), .55, .16, .02, ORANGE, 0)
        if i % 3 == 0:
            cyl(M @ T(3.78, 0, .22), .1, .12, DARK, seg=10); cyl(M @ T(3.78, 0, .33), .075, .06, WHITE if i % 2 else RED, seg=10, bevel=0)


def hopper():
    cyl(T(0, 0, 1.05), .42, .5, DARK, r2=.25, seg=24); cyl(T(0, 0, .75), .6, .4, GREY, r2=.3, seg=24)
    cyl(T(0, 0, 1.45), 1.2, 1.1, FOIL, seg=16, bevel=.06); cyl(T(0, 0, 2.55), 1.3, 1.5, HULL, r2=1.12, seg=40)
    for q in (2.6, 3.3, 4.02):
        torus(T(0, 0, q), 1.31 - (q - 2.55) * .12, .05, GREY, 40)
    obj("nose", half_ico(1.12, 4, .85), HULL, T(0, 0, 4.05), smooth=True); cyl(T(0, 0, 3.56), 1.235, .22, ORANGE, r2=1.215, seg=40, bevel=0)
    for a in (-2.3, -1.57, -.84):
        M = T(0, 0, 3.0, a) @ T(1.24, 0, 0); box(M, .1, .5, .38, DARK, .08); box(M @ T(.04, 0, 0), .06, .38, .27, WARM, .06)
    for i in range(4):
        q = T(0, 0, 0, TAU * i / 4 + .5); foot = q @ Vector((2.25, 0, .3))
        rod(q @ Vector((1.15, 0, 2.3)), foot, .085, GREY, 8)
        for s in (.4, -.4):
            rod(q @ Vector((1.1, s, 1.5)), foot, .045, FRAME, 6)
        cyl(q @ T(2.25, 0, .24), .33, .1, GREY, seg=16); box(q @ T(1.3, 0, 3.75), .25, .3, .3, DARK)
    rod((.4, .3, 4.8), (.4, .3, 5.7), .02, GREY, 5); box(T(.4, .3, 5.7), .09, .09, .09, RED, 0)


def tube(window):
    """One corridor bay along +x, unit length: instanced and stretched slightly to fit."""
    r = .62
    M = T(0, 0, .72, 0, 0, math.pi / 2)
    cyl(M, r - .05, 1.0, DARK, seg=20, bevel=0)
    if window:
        for s in (-1, 1):
            box(T(.5, s * (r - .05), .84), .72, .07, .3, WARM, .01)
        box(T(.5, 0, 1.22), .86, r * 1.25, .2, HULL); box(T(.5, 0, .1), .35, 1.25, .5, GREY)
    else:
        cyl(M @ T(0, 0, .07), r, .86, HULL, seg=16)
    torus(M, r + .02, .055, GREY, 24)


def rocks(seed):
    rnd = random.Random(seed); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)
    planes = [(Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized(), rnd.uniform(.5, .85)) for _ in range(11)]
    for v in bm.verts:
        for n, d in planes:
            e = v.co.dot(n) - d
            if e > 0:
                v.co -= n * e * .93
        v.co += v.co.normalized() * noise.fractal(v.co * 2.2 + Vector((seed * 13, 5, 2)), 1, 2, 4) * .1
        v.co.z = v.co.z * .7 + .25
    obj("rock", bm, BERM, smooth=True)


# --------------------------------------------- places the crew drives out to ---
def stone(M, seed, mat=BERM, sub=4, cuts=13, rough=.1):
    """A cut boulder with real facets and broken edges."""
    rnd = random.Random(seed); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
    planes = [(Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, .7))).normalized(), rnd.uniform(.45, .85)) for _ in range(cuts)]
    off = Vector((seed * 13, 5, 2))
    for v in bm.verts:
        for n, d in planes:
            e = v.co.dot(n) - d
            if e > 0:
                v.co -= n * e * .95
        v.co += v.co.normalized() * (noise.fractal(v.co * 1.8 + off, 1, 2, 5) * rough + abs(noise.noise(v.co * 5 + off)) * rough * .5)
    return obj("stone", bm, mat, M, smooth=sub > 2)


def crag(seed):
    """A tilted shelf of bedrock with broken slabs shed around it."""
    rnd = random.Random(seed)
    for i in range(4):
        s = 2.5 - i * .42
        stone(T(i * .5 + rnd.uniform(-.2, .2), rnd.uniform(-.35, .35), .15 + i * .42, rnd.uniform(-.5, .5), .06, -.2) @ Matrix.Diagonal((s * 1.15, s * .8, .55, 1)), seed * 9 + i, sub=4, rough=.12)
    for i in range(3):
        stone(T(2.2 - i * 1.9, 1.5 - i * 1.4, .1, rnd.uniform(0, 6)) @ Matrix.Diagonal((.95, .75, .8, 1)), seed * 17 + i, sub=3, rough=.13)
    for i in range(9):
        a, d = rnd.uniform(0, 6.28), rnd.uniform(2.3, 3.7); q = rnd.uniform(.15, .42)
        stone(T(d * math.cos(a), d * math.sin(a), q * .3, a) @ Matrix.Scale(q, 4), seed * 31 + i, sub=2)


def ice_field():
    """Buried ice in a broken scarp: dirty slabs, clean where they have just cracked."""
    rnd = random.Random(4)
    for i in range(5):
        stone(T(-3 + i * 1.5, .9 + .3 * (i % 2), .5, rnd.uniform(0, 6)) @ Matrix.Diagonal((1.5, 1.1, 1.5 + .4 * (i % 3), 1)), 60 + i, sub=4)
    for i in range(13):
        x = -3 + i * .5
        o = stone(T(x, -.35 - .3 * (i % 3), .45 + .3 * (i % 2), rnd.uniform(-.4, .4), rnd.uniform(-.5, .2), rnd.uniform(-.3, .3)) @ Matrix.Diagonal((.55, .3, .75 + .5 * rnd.random(), 1)), 80 + i, ICE, 3, 8, .06)
    for i in range(14):
        a, q = rnd.uniform(3.3, 6.1), rnd.uniform(.08, .3); d = rnd.uniform(1.3, 3.2)
        stone(T(d * math.cos(a), d * math.sin(a), q * .3, a) @ Matrix.Scale(q, 4), 100 + i, ICE if i % 3 else BERM, 2, 8)


def ore_vein():
    """A dark mineral seam running through a tilted shelf, with pieces broken out of it at the foot."""
    crag(12); rnd = random.Random(8)
    for i in range(9):
        t = i / 8 - .5
        stone(T(t * 3.6, -1.0 + rnd.uniform(-.12, .12), .62 + t * .7, rnd.uniform(-.2, .2), 0, -.2) @ Matrix.Diagonal((.42, .5, .2, 1)), 90 + i, ORE, 3, 9, .2)
    for i in range(12):
        q = rnd.uniform(.08, .26)
        stone(T(rnd.uniform(-2.2, 2.2), -rnd.uniform(1.7, 2.9), q * .35, rnd.uniform(0, 6)) @ Matrix.Scale(q, 4), 120 + i, ORE, 2, 9, .15)


def pod():
    """An automated cargo lander, sitting on crushed legs with its chute behind it."""
    cyl(T(0, 0, .55), 1.15, .3, DARK, r2=1.3, seg=24); cyl(T(0, 0, .85), 1.3, 1.25, HULL, r2=.95, seg=24); cyl(T(0, 0, 1.3), 1.19, .26, ORANGE, r2=1.11, seg=24, bevel=0)
    cyl(T(0, 0, 2.1), .95, .35, HULL2, r2=.5, seg=24); cyl(T(0, 0, 2.45), .3, .2, GREY, seg=16)
    for i in range(4):
        q = T(0, 0, 0, TAU * i / 4 + .6); rod(q @ Vector((1.1, 0, 1.0)), q @ Vector((1.8, 0, .08)), .07, GREY, 8); cyl(q @ T(1.8, 0, 0), .28, .08, GREY, seg=12)
    box(T(0, -1.13, 1.35, 0, -.26), .8, .1, .75, DARK); box(T(0, -1.2, 1.35, 0, -.26), .3, .05, .12, CYAN, 0); rod((.2, .1, 2.6), (.2, .1, 3.5), .02, GREY, 5); box(T(.2, .1, 3.5), .1, .1, .1, RED, 0)
    bm = bmesh.new(); prev = None                                  # the parachute, collapsed on the ground
    for k in range(9):
        r = 2.3 * k / 8 + .01
        ring = [bm.verts.new((r * math.cos(TAU * j / 32) * 1.25, r * math.sin(TAU * j / 32), .06 + (1 - k / 8) * .4 * abs(noise.noise(Vector((j * .35, k * .4, 3)))) + .14 * abs(math.sin(j * .98)) * (k / 8))) for j in range(32)]
        if prev:
            for j in range(32):
                f = bm.faces.new((prev[j], ring[j], ring[(j + 1) % 32], prev[(j + 1) % 32])); f.material_index = (j // 4) % 2
        prev = ring
    obj("chute", bm, [ORANGE, HULL], T(3.4, 1.7, 0, .4))
    for j in range(5):
        rod((.2, .3, 2.3), (2.0 + j * .3, 1.0 + j * .5, .1), .012, HULL2, 4)


def wreck():
    """A ship that did not make it: broken in two, nose dug in, ribs showing."""
    M = T(-1.3, 0, .55, .25, 0, math.pi / 2 + .2)
    cyl(M @ T(0, 0, -1.7), 1.25, 2.7, HULL2, seg=28); cyl(M @ T(0, 0, -.2), 1.27, .4, ORANGE, seg=28, bevel=0); cyl(M @ T(0, 0, -2.7), .8, 1.0, CHAR, r2=1.25, seg=28)
    cyl(M @ T(0, 0, .98), 1.12, .06, CHAR, seg=28)
    for i in range(6):
        P = M @ T(0, 0, 1.0 + i * .38); n = 13 - i
        pts = [P @ Vector((1.22 * math.cos(q * .4 + .8), 1.22 * math.sin(q * .4 + .8), 0)) for q in range(n)]
        for a, b in zip(pts, pts[1:]):
            rod(a, b, .05, GREY, 6)
    N = T(3.6, -.5, .35, -.5, 0, math.pi / 2 + .35)
    cyl(N, 1.2, 1.1, HULL, r2=1.0, seg=28); obj("nose", half_ico(1.0, 4, 1.1), HULL2, N @ T(0, 0, 1.1), smooth=True); cyl(N @ T(0, 0, -.05), 1.05, .1, CHAR, seg=28)
    rnd = random.Random(2)
    for i in range(22):
        a, d = rnd.uniform(0, 6.28), rnd.uniform(1.6, 4.4)
        box(T(1 + d * math.cos(a), d * math.sin(a) * .8, .1, a, rnd.uniform(-.7, .7), rnd.uniform(-.5, .5)), rnd.uniform(.15, .8), rnd.uniform(.15, .6), .04, rnd.choice([HULL, HULL2, GREY, CHAR, FOIL]), 0)
    box(T(-2.2, -1.2, .9), .16, .16, .16, RED, 0)


def lava_tube():
    """A black opening under a fallen roof."""
    for i in range(11):
        a = math.pi * i / 10
        stone(T(2.5 * math.cos(a), .15 * (i % 3), 1.9 * math.sin(a) + .1, i, 0, 0) @ Matrix.Diagonal((.95, 1.3, .85, 1)), 140 + i, sub=3)
    for i in range(9):
        a = math.pi * i / 8
        stone(T(2.6 * math.cos(a), 1.7, 2.1 * math.sin(a) + .3, i * 2) @ Matrix.Diagonal((1.3, 1.5, 1.1, 1)), 170 + i, sub=3)
    box(T(0, 1.4, .9), 4.6, .2, 2.6, MONO, 0)
    for i in range(6):
        stone(T(-2.2 + i * .85, -1.7 + .4 * (i % 2), .1, i) @ Matrix.Scale(.24 + .12 * (i % 3), 4), 200 + i, sub=2)


def monolith():
    """Nobody put this here. Too straight, too clean."""
    box(T(0, 0, 2.1, .3, .05), 1.25, .3, 4.6, MONO, .015)
    box(T(0, 0, 2.1, .3, .05) @ T(0, -.155, .9), .9, .01, .035, CYAN, 0); box(T(0, 0, 2.1, .3, .05) @ T(0, -.155, .6), .5, .01, .035, CYAN, 0)
    for i in range(12):
        a = TAU * i / 12; stone(T(2.4 * math.cos(a), 2.4 * math.sin(a), .1, a) @ Matrix.Scale(.24, 4), 220 + i, sub=2)


def beacon():
    """An old transmitter, still calling."""
    for i in range(3):
        a = TAU * i / 3 + .5; rod((1.1 * math.cos(a), 1.1 * math.sin(a), 0), (.1 * math.cos(a), .1 * math.sin(a), 2.6), .055, GREY, 8)
    rod((0, 0, 1.2), (0, 0, 4.6), .05, FRAME, 8); box(T(0, 0, 4.65), .16, .16, .16, RED, 0); box(T(0, 0, 1.5), .7, .6, .7, FOIL); box(T(0, -.32, 1.55), .3, .03, .2, CYAN, 0)
    for s in (-1, 1):
        box(T(s * 1.15, 0, 1.6, 0, .4), 1.4, .8, .05, CELLS, 0)
    for i in range(3):
        box(T(0, 0, 3.0 + i * .5), 1.3 - i * .3, .04, .04, FRAME, 0)


def clutter(k):
    rnd = random.Random(k)
    for i in range(5):
        m = [ORANGE, HULL, GREY, FOIL, HULL2][(i + k) % 5]; q = rnd.uniform(.45, .8)
        M = T(rnd.uniform(-1.0, 1.0), rnd.uniform(-.7, .7), q * .32, rnd.uniform(-.5, .5)); box(M, q * 1.3, q, q * .64, m, .03); box(M, .07, q * 1.03, q * .68, DARK, 0)
    for i in range(3):
        cyl(T(-1.5 + k * 3, -.5 + i * .5, 0), .2, .75, HULL if i % 2 else ORANGE, seg=14)
    rod((-1.9, .8, .12), (1.9, 1.05, .12), .1, FRAME, 8); rod((-1.9, 1.05, .12), (1.9, 1.3, .12), .1, FRAME, 8)


def rival():
    """Somebody else's base: dark plates, red lights, a mast and a wall."""
    obj("keep", half_ico(1.7, 3, .8), [CHAR], T(0, 0, 0)); cyl(T(0, 0, 0), 1.85, .5, GREY, seg=20)
    for i in range(4):
        a = TAU * i / 4 + .5; M = T(2.9 * math.cos(a), 2.9 * math.sin(a), 0, a); box(M @ T(0, 0, .5), 1.7, 1.2, 1.0, CHAR, .08); box(M @ T(.87, 0, .6), .04, .6, .16, RED, 0); box(M @ T(-1.1, 0, .35), .8, .5, .5, GREY)
    for i in range(8):
        a = TAU * i / 8; box(T(4.3 * math.cos(a), 4.3 * math.sin(a), .4, a + 1.57), 2.4, .22, .8, GREY, .04)
    rod((.3, 0, 1.2), (.3, 0, 4.8), .06, GREY, 8); box(T(.3, 0, 4.85), .22, .22, .22, RED, 0); box(T(.95, 0, 4.2), 1.2, .03, .7, RED, 0)


# ------------------------------------------------- frontier hardware: defences ---
# Printed regolith, pressure hulls, truss and foil. Nothing here has a foundation, a brick or a pitched roof.
def loft(rings, mats, M=None, smooth=False, pick=None, caps=True, bevel=0.):
    """A skin over rings of equal length. pick(ring, side) chooses the material slot."""
    bm = bmesh.new(); V = [[bm.verts.new(p) for p in r] for r in rings]; n = len(rings[0])
    for i in range(len(V) - 1):
        for j in range(n):
            f = bm.faces.new((V[i][j], V[i][(j + 1) % n], V[i + 1][(j + 1) % n], V[i + 1][j])); f.material_index = pick(i, j) if pick else 0
    if caps:
        bm.faces.new(V[0]); bm.faces.new(V[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj("loft", bm, mats, M, bevel, smooth)


def oval(x, w, h, z, n=16, p=2.4):
    """A soft-cornered cross-section at x, for hulls that run along x. Side 0 starts at the right (-y) going up."""
    out = []
    for j in range(n):
        a = TAU * j / n - math.pi / 2; c, s = math.sin(a), -math.cos(a)
        out.append(Vector((x, w * math.copysign(abs(c) ** (2 / p), c), z - h * math.copysign(abs(s) ** (2 / p), s) * -1)))
    return out


def arc(r, a0, a1, n, cx=0., cy=0.):
    return [Vector((cx + r * math.cos(a0 + (a1 - a0) * i / n), cy + r * math.sin(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def sweep(path, sec, mats, pick=None, M=None, wobble=0., smooth=False):
    """Sweeps a section of (offset to the left, height) along a path on the ground."""
    rings = []
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); s = sec(i) if callable(sec) else sec
        r = []
        for o, z in s:
            q = Vector((p.x - d.y * o, p.y + d.x * o, z))
            if wobble and z > .02:
                q += Vector((1, 1, .8)) * noise.fractal(q * 1.3, 1, 2, 4) * wobble
            r.append(q)
        rings.append(r)
    return loft(rings, mats, M, pick=pick, smooth=smooth)


def printed(path, h, t0, t1, layers, z0=0., bulge=.022, mats=None, M=None):
    """A wall laid down bead by bead by a printer: every layer bulges a little."""
    mats = mats or [PRINT, PRINT2]; L, R = [], []
    for k in range(layers):
        for q in (0, .5):
            z = (k + q) / layers; t = (t0 + (t1 - t0) * z) / 2 + (bulge if q else 0); L.append((t, z0 + z * h)); R.append((-t, z0 + z * h))
    L.append((t1 / 2, z0 + h)); R.append((-t1 / 2, z0 + h)); sec = L + R[::-1]; m = len(sec)
    return sweep(path, sec, mats, lambda i, j: 1 if (min(j, m - 2 - j) // 2) % 3 == 1 and j != m - 1 else 0, M)


def orb(M, r, mat, sx=1., sy=1., sz=1.):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=r); return obj("orb", bm, mat, M @ Matrix.Diagonal((sx, sy, sz, 1)), smooth=True)


def smoothed(P, n=3):
    """More points through the same corners (Catmull-Rom), so heaped ground does not look folded."""
    out = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for k in range(n):
            t = k / n; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-1]]


def foot(x, y, z=0., r=.16):
    cyl(T(x, y, z), r, .05, GREY, r2=r * .8, seg=14, bevel=0); cyl(T(x, y, z + .05), r * .45, .06, DARK, seg=10, bevel=0)


def chevrons(M, s, n=2, mat=None):
    """The guard's badge: chevrons of light on a dark plate, facing -y."""
    for k in range(n):
        for d in (-1, 1):
            box(M @ T(d * s * .27, -.03, s * (.26 - .34 * k)) @ Matrix.Rotation(d * .62, 4, "Y"), s * .66, .03, s * .15, mat or WARM, 0)


def wheel(x, y, r, w, hub=GREY, lugs=10):
    """A sprung metal wheel, axle along y."""
    W = T(x, y, r, 0, math.pi / 2) @ T(0, 0, -w / 2); cyl(W, r * .94, w, RUBBER, seg=20, bevel=r * .09); s = 1 if y > 0 else -1
    cyl(W @ T(0, 0, -.02), r * .55, w + .04, hub, seg=14, bevel=0); cyl(W @ T(0, 0, -.035), r * .22, w + .07, DARK, seg=8, bevel=0)
    for i in range(lugs):
        a = TAU * i / lugs; box(W @ T(r * .95 * math.cos(a), r * .95 * math.sin(a), w / 2, a), r * .1, r * .13, w * .98, DARK, 0)


def beacon_light(x, y, z, h=.0, s=.08):
    if h:
        rod((x, y, z), (x, y, z + h), .014, GREY, 5)
    box(T(x, y, z + h), s, s, s, RED, 0)


# ---- the drone ----
def rotor(M, R, phase, glassy=True):
    """Two pairs of long thin blades turning against each other, and the haze they make."""
    cyl(M @ T(0, 0, -.06), .014, .18, FRAME, seg=10, bevel=0); cyl(M @ T(0, 0, .11), .024, .03, STRIPE, r2=.006, seg=10, bevel=0)
    for k, z in enumerate((.015, .095)):
        cyl(M @ T(0, 0, z - .012), .032, .024, CARBON, seg=12, bevel=0)
        for s in (0, 1):
            B = M @ T(0, 0, z, phase + (1.15 if k else 0) + s * math.pi); rings = []
            for i, (t, c, tw) in enumerate(((.05, .022, .5), (.14, .04, .5), (.26, .095, .38), (.42, .105, .27), (.62, .085, .18), (.82, .062, .11), (.95, .044, .07), (1., .016, .05))):
                q = Matrix.Rotation(tw * (-1 if k else 1), 3, "X"); y0 = R * t; droop = .05 * t * t * R; f = -1 if k else 1
                rings.append([Vector((y0, 0, droop)) + q @ Vector((0, c * u * f, c * v)) for u, v in ((-.68, -.02), (-.2, .06), (.32, .02), (-.2, -.05))])
            loft(rings, [CARBON, STRIPE], B, smooth=False, pick=lambda i, j: 1 if i == 5 else 0)
        if glassy:
            bm = bmesh.new(); n = 40; A = [[bm.verts.new((r * math.cos(TAU * j / n), r * math.sin(TAU * j / n), z + .05 * R * (r / R) ** 2)) for j in range(n)] for r in ((R * .34, R * .995) if k else (R * .94, R))]
            for j in range(n):
                bm.faces.new((A[0][j], A[0][(j + 1) % n], A[1][(j + 1) % n], A[1][j]))
            obj("haze", bm, GLASS, M)


def drone():
    """Ingenuity's grandchild: a slim carbon hull under a solar wing, with a pair of counter-turning rotors at each tip."""
    S = Matrix.Scale(1., 4)
    # hull: white upper shell, dark belly, orange cheat line
    prof = ((.50, .020, .018, .335), (.485, .052, .045, .337), (.43, .088, .074, .345), (.32, .115, .098, .36), (.14, .125, .108, .37), (-.08, .112, .1, .377), (-.26, .078, .074, .388), (-.42, .046, .045, .398), (-.52, .03, .03, .402))
    n = 20; loft([oval(x, w, h, z, n) for x, w, h, z in prof], [SHELL, CARBON, STRIPE, VISOR], S, smooth=True, pick=lambda i, j: 3 if 1 <= i <= 3 and 12 <= j <= 17 else 1 if j < 10 or i == 7 else 2 if j in (10, 19) and i > 1 else 0)
    for a, b in (((.434, .075, .377), (.2, .098, .443)), ((.434, -.075, .377), (.2, -.098, .443))):
        rod(a, b, .005, CARBON, 5)                           # canopy rails
    for s in (-1, 1):                                        # status strips along the flank
        for a, b in (((.36, .117, .335), (.12, .131, .345)), ((.09, .131, .345), (-.1, .117, .352))):
            p, q = Vector((a[0], s * a[1], a[2])), Vector((b[0], s * b[1], b[2])); rod(p, q, .0075, CYAN, 5)
    # gimbal under the chin
    cyl(T(.37, 0, .235), .04, .05, DARK, seg=14, bevel=0); G = T(.385, 0, .205, 0, 0, .25)
    for s in (-1, 1):
        box(G @ T(0, s * .062, .012), .034, .012, .085, GREY, .004)
    ball(G, .052, CARBON); cyl(G @ T(.03, 0, 0, 0, 0, math.pi / 2), .033, .03, GREY, seg=16, bevel=0); cyl(G @ T(.055, 0, 0, 0, 0, math.pi / 2), .024, .009, PANE, seg=16, bevel=0); torus(G @ T(.06, 0, 0, 0, 0, math.pi / 2), .029, .0045, CYAN, 20)
    # belly: gold-wrapped battery, radar altimeter
    box(T(-.02, 0, .262), .3, .135, .05, FOIL, .014); box(T(-.02, 0, .235), .1, .08, .014, DARK, 0)
    # solar wing: gull-bent, swept, with a carbon leading edge
    def section(y, x, c, z, th):
        return [Vector((x + c * u, y, z + th * v)) for u, v in ((.5, 0), (.36, .62), (.05, 1.), (-.5, .12), (-.5, -.08), (.1, -.5), (.4, -.4))]
    span = ((.0, .03, .34, .478, .026), (.12, .03, .33, .482, .024), (.34, .015, .27, .505, .018), (.56, -.005, .205, .515, .014), (.66, -.015, .175, .515, .012))
    for s in (-1, 1):
        loft([section(s * y, x, c, z, th) for y, x, c, z, th in span], [CARBON, SHELL], S, pick=lambda i, j: 1 if j in (3,) else 0)
        for a, b in zip(span, span[1:]):                      # cells: separate panes with a gap at each rib
            bm = bmesh.new(); g = .006; q = []
            for (y, x, c, z, th), yy in ((a, a[0] + g), (b, b[0] - g)):
                if yy < .1:
                    yy = .1
                q += [Vector((x + c * .30, s * yy, z + th * .88 + .003)), Vector((x + c * .05, s * yy, z + th * 1.02 + .003)), Vector((x - c * .45, s * yy, z + th * .25 + .003))]
            if b[0] < .13:
                bm.free(); continue
            v = [bm.verts.new(p) for p in q]; bm.faces.new((v[0], v[3], v[4], v[1])); bm.faces.new((v[1], v[4], v[5], v[2])); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            for f in bm.faces:
                if f.normal.z < 0:
                    f.normal_flip()
            obj("cells", bm, SOLAR)
        # nacelle: motor pod at the tip, lit ring behind, lamp on the outside
        y = s * .67; loft([oval(x, w, w * .95, .505, 12, 2.) for x, w in ((.13, .008), (.115, .026), (.06, .042), (-.05, .044), (-.13, .03), (-.17, .02))], [CARBON, SHELL, STRIPE], T(0, y, 0), smooth=True, pick=lambda i, j: 2 if i == 0 else 1 if i == 1 or i == 2 and 3 <= j <= 8 else 0)
        torus(T(-.172, y, .505, 0, 0, math.pi / 2), .017, .008, WARM, 16)
        box(T(.03, y + s * .046, .505), .07, .014, .026, RED if s > 0 else CYAN, 0)
        cyl(T(0, y, .535), .036, .04, CARBON, r2=.02, seg=14, bevel=0); rotor(T(0, y, .62), .56, .75 if s > 0 else 2.0)
        # legs: knee, shin, sprung foot
        for x0, x1, sx in ((.17, .27, 1), (-.12, -.27, -1)):
            hip, knee, toe = Vector((x0, s * .1, .325)), Vector((x1, s * .265, .29)), Vector((x1 + sx * .055, s * .33, .018))
            rod(hip, knee, .0125, CARBON, 6); rod(knee, toe, .0095, FRAME, 6); ball(Matrix.Translation(knee), .02, STRIPE); cyl(T(toe.x, toe.y, 0), .034, .014, DARK, seg=10, bevel=0)
        # tail fins, canted out
        F = T(-.66, s * .012, .412, 0, -s * .72); loft([[Vector((x + c * u, th * v, h)) for u, v in ((.5, 0), (.1, 1), (-.5, 0), (.1, -1))] for h, x, c, th in ((0, 0, .2, .009), (.14, -.045, .15, .007), (.235, -.085, .1, .005), (.29, -.105, .07, .003))], [CARBON, STRIPE], F, pick=lambda i, j: 1 if i == 2 else 0)
        rod(F @ Vector((-.1, 0, .03)), F @ Vector((-.118, 0, .2)), .0055, WARM, 5)
    rod((-.5, 0, .402), (-.74, 0, .412), .02, CARBON, 10); ball(T(-.745, 0, .412), .022, WHITE)
    rod((-.2, 0, .46), (-.27, 0, .62), .004, FRAME, 5); cyl(T(.0, 0, .497), .042, .016, SHELL, seg=16, bevel=0)


def landing_deck(r=1.62):
    """A decking table on short legs, level however rough the ground is."""
    cyl(T(0, 0, .09), r, .07, GREY, seg=8, bevel=.02); cyl(T(0, 0, .16), r - .1, .025, DARK, seg=8, bevel=0)
    for i in range(8):
        a = TAU * i / 8; foot((r - .12) * math.cos(a), (r - .12) * math.sin(a), 0, .13); box(T(0, 0, .13, a + TAU / 16) @ T(r * .925, 0, 0), .05, .5, .1, ORANGE if i % 2 else HULL, .01)
        cyl(T((r - .2) * math.cos(a), (r - .2) * math.sin(a), .185), .035, .03, WHITE if i % 2 else CYAN, seg=8, bevel=0)
    torus(T(0, 0, .186), 1.0, .018, WARM, 44)
    for i in range(3):
        a = TAU * i / 3; box(T(0, 0, .189, a) @ T(.55, 0, 0), .5, .05, .012, HULL, 0)
        for s in (-1, 1):
            box(T(0, 0, .189, a) @ T(.72, s * .1, 0, s * .9), .3, .05, .012, HULL, 0)


def pod_can(M, r, L, mat=None, band=ORANGE):
    """A small pressure can lying on its side along x, on cradle legs."""
    H = M @ T(-L / 2, 0, 0, 0, 0, math.pi / 2); cyl(H, r, L, mat or HULL, seg=20, bevel=0)
    for q in (-1, 1):
        orb(M @ T(q * L / 2, 0, 0), r, HULL2, .45, 1, 1); torus(M @ T(q * L * .42, 0, 0, 0, 0, math.pi / 2), r + .005, .028, GREY, 24)
    cyl(M @ T(-L * .1, 0, 0, 0, 0, math.pi / 2), r + .008, L * .16, band, seg=20, bevel=0)


def dronepad():
    """Landing table, a battery can beside it, and a wind mast."""
    landing_deck(); M = T(-1.6, 1.25, .62, .68)
    pod_can(M, .34, .85); box(M @ T(0, -.33, -.02), .34, .06, .2, DARK, .01); box(M @ T(0, -.365, 0), .26, .01, .1, CYAN, 0)
    for x in (-.3, .3):
        for s in (-1, 1):
            p = M @ Vector((x, s * .16, -.24)); q = M @ Vector((x * 1.25, s * .36, -.6)); rod(p, q, .026, FRAME, 6); foot(q.x, q.y, 0, .09)
    box(M @ T(.0, .08, .4, 0, .35), .8, .5, .03, CELLS, 0); box(M @ T(0, .08, .385, 0, .35), .84, .54, .02, GREY, 0)
    # the arm that swaps batteries
    p = M @ Vector((.42, -.3, .05)); k = Vector((-1.2, .72, 1.12)); e = Vector((-.72, .42, .72)); rod(p, k, .035, ORANGE, 8); rod(k, e, .028, HULL2, 8); ball(Matrix.Translation(k), .055, DARK); box(Matrix.Translation(e), .14, .14, .08, DARK, .02)
    x, y = -1.95, .72; rod((x, y, 0), (x, y, 1.9), .024, GREY, 6); foot(x, y, 0, .12)
    for i in range(3):
        a = TAU * i / 3 + .4; rod((x, y, 1.82), (x + .2 * math.cos(a), y + .2 * math.sin(a), 1.82), .009, FRAME, 5); ball(T(x + .2 * math.cos(a), y + .2 * math.sin(a), 1.82), .042, ORANGE)
    beacon_light(x, y, 1.95, 0, .07)


def dronepad2():
    """The same table inside a clamshell hangar that folds down over it in a storm."""
    landing_deck(); R, n = 2.0, 5
    printed(arc(1.98, -.12, math.pi + .12, 22), .34, .34, .26, 3)
    for i in range(n):                                       # petals, each lapped over the last, open toward -y
        a0, a1 = math.pi * i / n + .015, math.pi * (i + 1) / n - .015; m = 5; r = R + (.035 if i % 2 else 0); bm = bmesh.new(); A = []
        for rr in (r, r - .06):
            A.append([[bm.verts.new((rr * math.cos(e) * math.cos(a0 + (a1 - a0) * j / m), rr * math.cos(e) * math.sin(a0 + (a1 - a0) * j / m), .3 + rr * 1.02 * math.sin(e))) for j in range(m + 1)] for e in (0, .2, .4, .6, .8, .97)])
        for q, g in enumerate(A):
            for k in range(5):
                for j in range(m):
                    f = bm.faces.new((g[k][j], g[k][j + 1], g[k + 1][j + 1], g[k + 1][j])); f.material_index = 1 if q else 2 if k == 1 and i % 2 == 0 else 3 if i % 2 else 0
        for k in range(5):
            for j in (0, m):
                bm.faces.new((A[0][k][j], A[0][k + 1][j], A[1][k + 1][j], A[1][k][j])).material_index = 1
        for j in range(m):
            for k in (0, 5):
                bm.faces.new((A[0][k][j], A[0][k][j + 1], A[1][k][j + 1], A[1][k][j])).material_index = 1
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); obj("petal", bm, [HULL, DARK, ORANGE, HULL2])
        am = (a0 + a1) / 2; P = [Vector(((R - .09) * math.cos(e) * math.cos(am), (R - .09) * math.cos(e) * math.sin(am), .3 + (R - .09) * 1.02 * math.sin(e))) for e in (.25, .45, .65, .85)]
        for p, q in zip(P, P[1:]):
            rod(p, q, .022, WARM, 5)
    for i in range(n + 1):
        a = math.pi * i / n; P = [Vector(((R + .05) * math.cos(e) * math.cos(a), (R + .05) * math.cos(e) * math.sin(a), .3 + (R + .05) * 1.02 * math.sin(e))) for e in (0, .25, .5, .75, .99)]
        for p, q in zip(P, P[1:]):
            rod(p, q, .045, GREY, 6)
    for s in (-1, 1):                                        # hinge motors
        cyl(T(s * 2.02, -.16, .2, 0, math.pi / 2) @ T(0, 0, -.2), .2, .4, ORANGE, seg=16); cyl(T(s * 2.02, -.16, .2, 0, math.pi / 2) @ T(0, 0, -.24), .1, .48, DARK, seg=12, bevel=0)
    C = T(0, .98, 2.02); cyl(C, .22, .16, GREY, seg=16); obj("radome", half_ico(.3, 3, 1), HULL, C @ T(0, 0, .16), smooth=True); torus(C @ T(0, 0, .17), .3, .02, CYAN, 24); beacon_light(.42, 1.1, 1.95, .55)


# ---- guns ----
def turret():
    """A light sentry gun on three sprung legs, fed from a gold-wrapped power cell."""
    for i in range(3):
        a = TAU * i / 3 + math.pi; c, s = math.cos(a), math.sin(a); hip, knee, toe = Vector((.2 * c, .2 * s, .82)), Vector((.72 * c, .72 * s, .66)), Vector((1.18 * c, 1.18 * s, .06))
        rod(hip, knee, .075, HULL2, 8); rod(knee, toe, .05, FRAME, 8); ball(Matrix.Translation(knee), .095, ORANGE); foot(toe.x, toe.y, 0, .24); rod((.16 * c, .16 * s, .45), knee.lerp(toe, .35), .028, GREY, 6)
    cyl(T(0, 0, .32), .2, .66, DARK, r2=.26, seg=16); box(T(0, 0, .42, .5), .5, .42, .34, FOIL, .05); torus(T(0, 0, 1.0), .29, .05, GREY, 28); cyl(T(0, 0, 1.0), .28, .09, DARK, seg=20, bevel=0); torus(T(0, 0, 1.075), .25, .018, CYAN, 28)
    M = T(0, 0, 1.45)
    for s in (-1, 1):                                        # fork
        loft([[Vector((x, s * y, z)) for x, z in ((-.17 * k, h), (.17 * k, h), (.17 * k, h + .001), (-.17 * k, h + .001))][:2] + [Vector((.17 * k, s * (y + .07), h)), Vector((-.17 * k, s * (y + .07), h))] for h, k, y in ((-.4, 1.2, .16), (-.22, 1.1, .3), (.08, .7, .3))], [HULL2], M)
        cyl(M @ T(0, s * .38, 0, 0, math.pi / 2) @ T(0, 0, -.06), .1, .12, ORANGE, seg=14, bevel=0)
    # the head: a faceted armoured wedge
    loft([[Vector((x, y * w, z)) for y, z in ((-.6, lo), (.6, lo), (1, mid), (.62, hi), (-.62, hi), (-1, mid))] for x, w, lo, mid, hi in ((-.5, .2, -.13, .0, .14), (-.36, .27, -.2, .0, .23), (.18, .27, -.2, -.01, .22), (.5, .17, -.14, -.02, .08))], [HULL, DARK, ORANGE], M, pick=lambda i, j: 1 if j == 0 else 2 if i == 0 else 0, bevel=.012)
    cyl(M @ T(.42, 0, 0, 0, 0, math.pi / 2), .1, .62, DARK, r2=.075, seg=14, bevel=0)
    for q in range(5):
        torus(M @ T(.55 + q * .1, 0, 0, 0, 0, math.pi / 2), .098 - q * .004, .016, GREY, 14)
    rod((.9, 0, 1.45), (1.72, 0, 1.45), .036, CHAR, 10); cyl(T(1.64, 0, 1.45, 0, 0, math.pi / 2), .062, .18, GREY, seg=10, bevel=0)
    cyl(M @ T(-.12, -.56, -.05, 0, math.pi / 2) @ T(0, 0, -.12), .19, .24, GREY, seg=18); torus(M @ T(-.12, -.69, -.05, 0, math.pi / 2), .12, .016, ORANGE, 18)       # ammunition drum
    box(M @ T(.1, -.42, .1, .5), .3, .1, .08, DARK, .01)
    H = M @ T(-.08, 0, .23); cyl(H, .1, .08, DARK, seg=12, bevel=0); box(H @ T(.02, 0, .17), .24, .32, .17, HULL, .035); box(H @ T(.145, 0, .17), .02, .26, .1, PANE, 0); box(H @ T(.16, .06, .17), .012, .07, .05, RED, 0); box(H @ T(.16, -.06, .17), .012, .07, .035, CYAN, 0)
    rod((-.3, .1, 1.68), (-.36, .1, 2.3), .009, FRAME, 5)


def cannon():
    """The 50mm: a long tube in a recoil cradle, a shell drum behind it, and four feet bolted into bedrock."""
    for i in range(4):
        a = TAU * i / 4 + TAU / 8; Q = T(0, 0, 0, a); loft([[Q @ Vector((x, y * w, z)) for y, z in ((-1, lo), (1, lo), (.7, hi), (-.7, hi))] for x, w, lo, hi in ((.3, .2, .2, .62), (.95, .15, .1, .36), (1.4, .13, .06, .2))], [HULL2], None, bevel=.015)
        cyl(Q @ T(1.45, 0, 0), .27, .1, GREY, seg=8); stone(Q @ T(1.62, .16, .0, i) @ Matrix.Diagonal((.36, .3, .17, 1)), 510 + i, sub=2, cuts=6)
        for s in (-1, 1):
            cyl(Q @ T(1.45, s * .14, .08), .035, .1, FRAME, seg=6, bevel=0)
        rod(Q @ Vector((.42, 0, .66)), Q @ Vector((1.1, 0, .33)), .045, FRAME, 8)
    cyl(T(0, 0, .15), .56, .5, DARK, r2=.5, seg=12); cyl(T(0, 0, .65), .62, .14, GREY, seg=28); torus(T(0, 0, .82), .52, .022, WARM, 36); cyl(T(0, 0, .79), .5, .12, DARK, seg=20, bevel=0)
    M = T(-.05, 0, 1.58)
    for s in (-1, 1):                                        # cradle cheeks
        loft([[Vector((x, s * y, z)) for x, z in ((-.62, -.72), (.42, -.72), (.62, -.2), (.34, .22), (-.3, .22), (-.7, -.3))] for y in (.3, .42)], [HULL], M, bevel=.02)
        cyl(M @ T(0, s * .42, 0, 0, math.pi / 2) @ T(0, 0, -.05), .17, .1, ORANGE, seg=18, bevel=0); cyl(M @ T(0, s * .47, 0, 0, math.pi / 2) @ T(0, 0, -.04), .08, .08, DARK, seg=10, bevel=0)
        # gun shield, swept back
        loft([[Vector((x + d, s * y, z)) for d, y, z in ((0, .16, -.42), (-.24, .78, -.34), (-.26, .72, .34), (-.02, .16, .46))] for x in (.66, .73)], [HULL], M); box(M @ T(.6, s * .52, .1, -s * .38), .05, .3, .05, WARM, 0)
        rod(M @ Vector((-.35, s * .15, .24)), M @ Vector((1.25, s * .15, .24)), .062, FRAME, 10); cyl(M @ T(.62, s * .15, .24, 0, 0, math.pi / 2), .085, .36, GREY, seg=12, bevel=0)          # recoil rams
    box(M @ T(-.25, 0, 0), .95, .46, .44, DARK, .05); box(M @ T(1.2, 0, .1), .13, .46, .38, GREY, .03)
    cyl(M @ T(.2, 0, 0, 0, 0, math.pi / 2), .16, 1.1, GREY, r2=.12, seg=16, bevel=0); rod((1.2, 0, 1.58), (2.85, 0, 1.58), .078, CHAR, 14)
    for q in (.0, .13, .26):
        cyl(T(2.72 + q, 0, 1.58, 0, 0, math.pi / 2), .135, .075, GREY, seg=12, bevel=0)
    cyl(T(1.9, 0, 1.58, 0, 0, math.pi / 2), .11, .3, HULL2, seg=12, bevel=0)
    D = M @ T(-.92, 0, -.12, 0, math.pi / 2) @ T(0, 0, -.36); cyl(D, .4, .72, HULL2, seg=24); cyl(D @ T(0, 0, .2), .41, .12, ORANGE, seg=24, bevel=0); cyl(D @ T(0, 0, -.03), .2, .78, DARK, seg=16, bevel=0)
    for i in range(8):
        a = TAU * i / 8
        for z in (-.012, .722):
            cyl(D @ T(.29 * math.cos(a), .29 * math.sin(a), z), .05, .012, BRASS, seg=8, bevel=0)
    H = M @ T(-.32, .1, .3); cyl(H @ T(0, 0, -.1), .07, .22, DARK, seg=10, bevel=0); box(H @ T(.04, 0, .24), .3, .44, .24, HULL, .05); box(H @ T(.2, 0, .24), .02, .36, .14, PANE, 0); box(H @ T(.215, .1, .24), .012, .1, .07, RED, 0); box(H @ T(.215, -.08, .24), .012, .14, .03, CYAN, 0); rod((-.5, -.2, 1.8), (-.58, -.2, 2.75), .011, FRAME, 5)


# ---- eyes ----
def watchtower():
    """Nobody up there: a telescopic mast with cameras, a lidar puck and whip aerials."""
    for i in range(3):
        a = TAU * i / 3 + math.pi; c, s = math.cos(a), math.sin(a); rod((.12 * c, .12 * s, 1.35), (1.05 * c, 1.05 * s, .06), .042, FRAME, 8); rod((.1 * c, .1 * s, .42), (.72 * c, .72 * s, .54), .024, GREY, 6); foot(1.05 * c, 1.05 * s, 0, .22)
    z = .1
    for r, h, m in ((.17, 1.65, HULL), (.125, 1.4, HULL2), (.085, 1.25, FRAME)):
        cyl(T(0, 0, z), r, h, m, seg=14, bevel=0); z += h; cyl(T(0, 0, z - .07), r + .035, .13, DARK, seg=14, bevel=0); torus(T(0, 0, z - .1), r + .03, .014, WARM if r > .1 else CYAN, 18)
    cyl(T(0, 0, 1.05), .178, .22, ORANGE, seg=14, bevel=0); rod((.19, .05, .3), (.12, .05, 4.3), .014, DARK, 5)
    box(T(-.36, 0, .5), .4, .5, .52, FOIL, .05); box(T(-.57, 0, .55), .02, .28, .12, CYAN, 0)
    P = T(-.52, 0, 1.62, 0, 0, -.62); box(P, .7, 1.25, .035, GREY, 0); box(P @ T(0, 0, .024), .65, 1.19, .015, CELLS, 0); rod((-.1, 0, 1.4), (-.48, 0, 1.58), .03, GREY, 6)
    # the head
    H = T(0, 0, z); box(H @ T(0, 0, .06), .2, 1.5, .1, GREY, .02)
    for s, w, f in ((1, .36, .1), (-1, .3, .075)):           # camera barrels either side
        C = H @ T(0, s * .56, .08); box(C @ T(0, 0, .17), .46, w, .27, HULL, .05); box(C @ T(-.12, 0, .17), .12, w + .02, .28, ORANGE, .04); cyl(C @ T(.21, 0, .17, 0, 0, math.pi / 2), f, .12, DARK, seg=16, bevel=0); cyl(C @ T(.325, 0, .17, 0, 0, math.pi / 2), f * .8, .012, PANE, seg=16, bevel=0); torus(C @ T(.335, 0, .17, 0, 0, math.pi / 2), f * .9, .012, CYAN, 18)
    cyl(H @ T(0, 0, .1), .13, .22, DARK, seg=14, bevel=0); cyl(H @ T(0, 0, .32), .23, .07, HULL, seg=22, bevel=.015); cyl(H @ T(0, 0, .39), .2, .12, PANE, seg=22, bevel=0); torus(H @ T(0, 0, .45), .202, .014, CYAN, 26); cyl(H @ T(0, 0, .51), .23, .06, HULL, r2=.17, seg=22, bevel=0)
    for y, h in ((.72, 1.0), (-.72, .75), (-.36, .5)):
        rod(H @ Vector((-.06, y, .08)), H @ Vector((-.1, y * 1.03, h)), .009, FRAME, 5)
    box(H @ T(.0, 0, -.42, 0), .1, .34, .42, HULL2, .02); box(H @ T(.055, 0, -.42), .015, .26, .34, DARK, 0); beacon_light(0, 0, z + .57, .35, .09)


def array_panel(M, w, h, cols, rows):
    """A phased-array face looking along +x: tiles in a clipped frame."""
    c = .2; P = ((-w / 2 + c, -h / 2), (w / 2 - c, -h / 2), (w / 2, -h / 2 + c), (w / 2, h / 2 - c), (w / 2 - c, h / 2), (-w / 2 + c, h / 2), (-w / 2, h / 2 - c), (-w / 2, -h / 2 + c))
    loft([[Vector((x, y * k, z * k)) for y, z in P] for x, k in ((-.16, .72), (-.05, 1), (.03, 1))], [HULL], M, bevel=.0); loft([[Vector((x, y * .93, z * .93)) for y, z in P] for x in (.0, .035)], [DARK], M)
    for i in range(cols):
        for j in range(rows):
            y, z = -w / 2 + w * (i + .5) / cols, -h / 2 + h * (j + .5) / rows
            if abs(y) + abs(z) < w / 2 + h / 2 - c - .16:
                box(M @ T(.045, y * .92, z * .92), .022, w / cols * .74, h / rows * .74, PANE if (i + j) % 5 else GREY, 0)
    for z in (-1, 1):
        box(M @ T(.04, 0, z * h * .478), .02, w * .62, .03, CYAN, 0)


def watchtower2():
    """Radar: three phased-array faces leaning out from the head of a truss."""
    P = lambda i, z: Vector(((.92 - .42 * z / 3.5) * math.cos(TAU * i / 3 + math.pi), (.92 - .42 * z / 3.5) * math.sin(TAU * i / 3 + math.pi), z))
    for i in range(3):
        rod(P(i, .05), P(i, 3.6), .062, HULL2, 8); q = P(i, 0); foot(q.x, q.y, 0, .27)
        for k in range(4):
            z0, z1 = .15 + k * .85, .15 + (k + 1) * .85; rod(P(i, z0), P(i + 1, z1), .026, FRAME, 5); rod(P(i + 1, z0), P(i, z1), .026, FRAME, 5); rod(P(i, z1), P(i + 1, z1), .03, GREY, 5)
    cyl(T(0, 0, .1), .1, 3.4, DARK, seg=10, bevel=0); pod_can(T(0, 0, .5, .5), .3, .75, FOIL, GREY); box(T(.62, -.52, .42, -.7), .36, .5, .72, HULL, .04); box(T(.62, -.52, .42, -.7) @ T(.185, 0, .12), .015, .3, .16, CYAN, 0)
    cyl(T(0, 0, 3.55), .62, .12, GREY, seg=18); torus(T(0, 0, 3.7), .56, .028, WARM, 36); cyl(T(0, 0, 3.67), .42, 1.25, DARK, r2=.3, seg=12, bevel=0)
    for i in range(3):
        M = T(0, 0, 4.42, TAU * i / 3) @ T(.6, 0, 0, 0, 0, .24 - .48); array_panel(M, 1.45, 1.35, 7, 6)
        for s in (-1, 1):
            rod(M @ Vector((-.1, s * .4, -.35)), Vector((0, 0, 3.75)) + (T(0, 0, 0, TAU * i / 3) @ Vector((.3, s * .2, 0))), .03, FRAME, 6)
    cyl(T(0, 0, 4.9), .24, .22, HULL, seg=18); cyl(T(0, 0, 5.12), .18, .12, PANE, seg=18, bevel=0); torus(T(0, 0, 5.18), .19, .015, CYAN, 24); cyl(T(0, 0, 5.24), .22, .06, HULL, r2=.1, seg=18, bevel=0); beacon_light(0, 0, 5.28, .75, .1)
    for a in (.9, 3.0, 5.1):
        rod((.2 * math.cos(a), .2 * math.sin(a), 5.0), (.34 * math.cos(a), .34 * math.sin(a), 5.9), .009, FRAME, 5)


# ---- cover ----
def barricade():
    """Low cover, printed on the spot from the ground it stands on: bowed toward the enemy (+x), notched to shoot through."""
    cx = -1.75; printed(arc(2.0, -.82, .82, 22, cx), .5, .62, .4, 5, bulge=.03)
    for a0, a1 in ((-.82, -.56), (-.37, -.12), (.12, .37), (.56, .82)):
        printed(arc(2.0, a0, a1, 5, cx), .3, .39, .27, 3, .5, .026)
    sweep(arc(2.0, -.86, .86, 26, cx), lambda i: [(o * (.35 + .65 * q) if o < -.1 else o, z * q if z > 0 else z) for q in (min(1, (min(i, 26 - i) + .4) / 6) ** .6,) for o, z in ((0, .3), (-.3, .32), (-.42, .24), (-.56, .1), (-.74, -.05), (0, -.05))], [BERM], wobble=.09, smooth=True)          # loose spoil banked on the outside
    for a in (-.465, 0, .465):
        box(T(cx + 2.0 * math.cos(a), 2.0 * math.sin(a), .51, a), .42, .24, .03, GREY, 0)
    for s in (-1, 1):
        a = s * .86; x, y = cx + 2.0 * math.cos(a), 2.0 * math.sin(a); cyl(T(x, y, 0), .1, .98, DARK, r2=.075, seg=8, bevel=0); cyl(T(x, y, .82), .092, .07, WARM, seg=8, bevel=0); foot(x, y, 0, .19)
    box(T(-.15, .78, .13, .5), .42, .3, .26, HULL2, .03); box(T(-.15, .78, .13, .5), .06, .32, .27, ORANGE, 0)


def barricade2():
    """The same bow in fused basalt behind one long armoured glacis, with a lit firing step."""
    cx = -1.75; R = 2.0; printed(arc(R, -.86, .86, 22, cx), .74, .6, .5, 6, bulge=.015, mats=[BASALT, BASALT]); printed(arc(R - .55, -.8, .8, 14, cx), .16, .5, .46, 2)
    n = 5
    for i in range(n):                                       # glacis plates, leaning back from the enemy
        a0, a1 = -.86 + 1.72 * i / n + .012, -.86 + 1.72 * (i + 1) / n - .012
        sweep(arc(R, a0, a1, 4, cx), [(-.62, -.02), (-.66, .1), (-.36, .7), (-.26, .78), (-.2, .74), (-.45, .0)], [HULL2 if i % 2 else HULL])
        am = (a0 + a1) / 2; box(T(cx, 0, .52, am) @ T(R + .467, 0, 0, 0, 0, -.464), .02, .42, .05, WARM, 0)
        for s in (-1, 1):
            cyl(T(cx, 0, .2, am + s * .13) @ T(R + .62, 0, 0, 0, 0, math.pi / 2 - .464), .035, .03, DARK, seg=6, bevel=0)
    for a0, a1 in ((-.86, -.58), (-.36, -.12), (.12, .36), (.58, .86)):
        k = lambda d: [(d, .72), (d * .82, 1.16), (d * .5, 1.24), (-d * .5, 1.24), (-d * .82, 1.16), (-d, .72)]
        sweep(arc(R, a0, a1, 5, cx), k(.24), [BASALT]); sweep(arc(R, a0 + .03, a1 - .03, 5, cx), [(-.235, .84), (-.255, .84), (-.215, 1.12), (-.195, 1.12)], [GREY])
    for a in (-.47, 0, .47):
        box(T(cx + R * math.cos(a), R * math.sin(a), .755, a), .46, .3, .035, GREY, 0)
    for s in (-1, 1):
        a = s * .93; x, y = cx + R * math.cos(a), R * math.sin(a); cyl(T(x, y, 0), .17, 1.5, HULL, r2=.1, seg=6, bevel=0); cyl(T(x, y, 1.5), .085, .1, CYAN, seg=6, bevel=0); cyl(T(x, y, 1.6), .11, .05, DARK, seg=6, bevel=0); foot(x, y, 0, .26)


# ---- barracks ----
def pressure_hull(y, z, r, L, ribs, mat=None):
    """A long pressure vessel along x with armour hoops and domed ends."""
    cyl(T(-L / 2, y, z, 0, 0, math.pi / 2), r, L, mat or HULL, seg=28, bevel=0)
    for s in (-1, 1):
        orb(T(s * L / 2, y, z), r, HULL2, .5, 1, 1); torus(T(s * L / 2, y, z, 0, 0, math.pi / 2), r + .02, .07, GREY, 36)
    for i in range(ribs):
        x = -L / 2 + L * (i + .5) / ribs; cyl(T(x - .11, y, z, 0, 0, math.pi / 2), r + .06, .22, GREY if i % 2 else HULL2, seg=28, bevel=.015)


def hull_plate(y, z, r, x0, x1, e0, e1, mat, n=6):
    """An armour plate bent to the hull, from angle e0 to e1 (0 is toward -y, pi/2 is the crown)."""
    P = lambda x, rr, e: Vector((x, y - rr * math.cos(e), z + rr * math.sin(e))); E = [e0 + (e1 - e0) * i / n for i in range(n + 1)]
    loft([[P(x, r + .1, e) for e in E] + [P(x, r, e) for e in E[::-1]] for x in (x0, x1)], [mat], bevel=.02)


def rack(M, n=4):
    """Rifles standing in a rack, muzzles up."""
    w = .22 * n
    for s in (-1, 1):
        rod(M @ Vector((s * w / 2, 0, 0)), M @ Vector((s * w / 2, 0, .72)), .025, GREY, 6); rod(M @ Vector((s * w / 2, .22, 0)), M @ Vector((s * w / 2, 0, .6)), .02, GREY, 6)
    for z in (.2, .62):
        box(M @ T(0, 0, z), w, .05, .05, ORANGE if z > .5 else GREY, 0)
    for i in range(n):
        R = M @ T((i - (n - 1) / 2) * .2, -.05, .42, 0, -.1); box(R @ T(0, 0, -.04), .05, .08, .42, DARK, .01); rod(R @ Vector((0, 0, .15)), R @ Vector((0, 0, .46)), .012, CHAR, 6); box(R @ T(0, -.05, .02), .02, .03, .1, CYAN, 0)


def target(x, y, a=0.):
    """A holo-target for the training yard."""
    M = T(x, y, 0, a); cyl(M, .15, .07, DARK, seg=10, bevel=0); rod((x, y, 0), (x, y, .52), .018, GREY, 6); D = M @ T(0, 0, .72, 0, math.pi / 2); cyl(D @ T(0, 0, -.02), .24, .035, HULL2, seg=18, bevel=0); torus(D @ T(0, 0, .02), .2, .014, WARM, 20); torus(D @ T(0, 0, .02), .1, .014, WARM, 14); cyl(D @ T(0, 0, .0), .035, .03, RED, seg=8, bevel=0)


def bank(path, h, w, lip=.35):
    sweep(smoothed(path), [(.1, 0), (0, h), (-lip * .5, h * .98), (-lip, h * .82), (-(lip + w) * .42, h * .58), (-w * .72, h * .3), (-w * .9, h * .08), (-w * 1.08, -.06)], [BERM], wobble=.2, smooth=True)


def barracks():
    """A pressure hull sunk to its waist, with the spoil heaped back over its flanks."""
    y0, r = .35, 1.22; pressure_hull(y0, .52, r, 3.9, 5)
    U = [Vector((-.75, -.62)), Vector((-1.2, -.7)), Vector((-1.9, -.66)), Vector((-2.35, -.35)), Vector((-2.55, .35)), Vector((-2.3, 1.05)), Vector((-1.6, 1.32)), Vector((-.8, 1.38)), Vector((0, 1.4))]
    U += [Vector((-p.x, p.y)) for p in U[-2::-1]]; bank(U[::-1], .98, 1.05)
    for s in (-1, 1):                                        # printed cheeks holding the spoil off the door
        printed([Vector((s * .82, -.5)), Vector((s * .86, -1.2)), Vector((s * 1.05, -1.75))], .78, .24, .18, 5)
        e = .72; box(T(s * 1.28, y0 - (r + .02) * math.cos(e), .52 + (r + .02) * math.sin(e), 0, -e), .95, .06, .2, DARK, .01); box(T(s * 1.28, y0 - (r + .05) * math.cos(e), .52 + (r + .05) * math.sin(e), 0, -e), .8, .05, .085, WARM, 0)
        hull_plate(y0, .52, r + .05, s * 1.28 - .46, s * 1.28 + .46, 1.02, 2.1, HULL)
    airlock(0, -.55, -math.pi / 2)
    B = T(0, -1.12, 2.02); loft([[Vector((x * k, y, z * k)) for x, z in ((-.3, -.42), (.3, -.42), (.46, .05), (.46, .4), (-.46, .4), (-.46, .05))] for y, k in ((.05, 1), (-.03, 1))], [DARK], B); chevrons(B @ T(0, -.02, .02), .72)
    for s in (-1, 1):
        rod((s * .28, -1.05, 1.5), (s * .34, -1.06, 2.0), .03, GREY, 6)
    cyl(T(0, y0, 1.7), .34, .16, GREY, seg=16); cyl(T(0, y0, 1.86), .28, .06, ORANGE, seg=16, bevel=0); rod((-1.0, .6, 1.7), (-1.0, .6, 3.0), .02, GREY, 6); beacon_light(-1.0, .6, 3.0); cyl(T(1.0, .5, 1.75), .14, .28, FOIL, seg=12, bevel=0)
    rack(T(1.72, -2.0, 0, -.15)); target(-1.55, -2.15, .2); target(-2.25, -1.85, .35)


def barracks2():
    """Two hulls under angled armour, a command drum between them, and terraces printed where the spoil was."""
    pressure_hull(.62, .62, 1.3, 4.1, 5); pressure_hull(-.55, .42, .95, 3.7, 4, HULL2)
    P = [Vector((-.85, -1.5)), Vector((-1.9, -1.45)), Vector((-2.5, -1.0)), Vector((-2.78, .1)), Vector((-2.6, 1.3)), Vector((-1.7, 1.9)), Vector((0, 2.0))]; P += [Vector((-p.x, p.y)) for p in P[-2::-1]]
    printed(P, .62, .42, .3, 4); bank(P[::-1], .5, .55, .2)
    for q in (-1, 1):
        x = q * 1.5; hull_plate(.62, .62, 1.35, x - .5, x + .5, .85, 1.5, HULL); hull_plate(.62, .62, 1.35, x - .5, x + .5, 1.58, 2.4, HULL); box(T(x, .62, 2.09), .6, .05, .02, ORANGE, 0)
        e = .55; box(T(x, -.55 - 1.03 * math.cos(e), .42 + 1.03 * math.sin(e), 0, -e), .95, .06, .22, DARK, .01); box(T(x, -.55 - 1.065 * math.cos(e), .42 + 1.065 * math.sin(e), 0, -e), .8, .05, .09, WARM, 0)
    D = T(0, .5, 1.5); cyl(D, 1.02, .55, HULL2, r2=.9, seg=12, bevel=.03); cyl(D @ T(0, 0, .55), .8, .2, WARM, seg=12, bevel=0)
    for i in range(12):
        a = TAU * (i + .5) / 12; box(D @ T(.8 * math.cos(a), .8 * math.sin(a), .65, a), .07, .09, .22, DARK, 0)
    cyl(D @ T(0, 0, .74), .98, .12, HULL, r2=.8, seg=12, bevel=.02); torus(D @ T(0, 0, .5), .94, .025, ORANGE, 36)
    cyl(D @ T(0, 0, .86), .12, .3, DARK, seg=10, bevel=0); array_panel(D @ T(.0, 0, 1.4, -math.pi / 2 - .5, 0, -.15), .95, .62, 5, 3); rod((-.5, .7, 2.3), (-.5, .7, 3.75), .022, GREY, 6); beacon_light(-.5, .7, 3.75, 0, .1)
    airlock(0, -.95, -math.pi / 2)
    B = T(0, -1.5, 2.02); loft([[Vector((x, y, z)) for x, z in ((-.34, -.46), (.34, -.46), (.54, .05), (.54, .5), (-.54, .5), (-.54, .05))] for y in (.05, -.03)], [DARK], B); chevrons(B @ T(0, -.02, .14), .78, 3)
    for s in (-1, 1):
        rod((s * .34, -1.42, 1.5), (s * .4, -1.45, 2.0), .035, GREY, 6)
        x, y = s * 2.35, -1.75; rod((x, y, 0), (x, y, 1.75), .04, GREY, 8); foot(x, y, 0, .18); box(T(x, y, 1.78, 0, .35), .42, .16, .14, DARK, .02); box(T(x, y - .06, 1.74, 0, .35), .36, .06, .08, WHITE, 0)
    rack(T(1.45, -2.05, 0, -.1), 5); target(-1.35, -2.2, .1); target(-1.95, -2.1, .2)


# ---- the wall ----
WALL = 5.2


def wall():
    """One bay of cut rock: great irregular stones sawn to fit each other and stapled, capped by the printer. Outside is -y here (+z in the game)."""
    rnd = random.Random(21); H = WALL / 2; top = 1.5
    box(T(0, 0, -.72), WALL, .56, 1.6, BERM, 0); box(T(0, 0, .74), WALL - .02, .46, 1.48, CHAR, 0)
    for s in (-1, 1):                                        # round noses close the wedge where two bays meet at an angle
        cyl(T(s * H, 0, -1.5), .28, 3.04, BASALT, seg=12, bevel=0)
    # the joint between the courses wanders; every joint leans
    lo = [(-H, -H), (-1.62, -1.44), (-.42, -.66), (.52, .74), (1.72, 1.5), (H, H)]; hi = [(-H, -H), (-2.02, -1.86), (-1.0, -1.16), (.1, -.1), (1.12, 1.3), (H, H)]
    mid = sorted([(b, .62 if i % 2 else .98) for i, (a, b) in enumerate(lo)] + [(a, .98 if i % 2 else .7) for i, (a, b) in enumerate(hi[1:-1])]); mid[0] = (-H, .8); mid[-1] = (H, .8)
    def z_at(x):
        for (x0, z0), (x1, z1) in zip(mid, mid[1:]):
            if x0 <= x <= x1:
                return z0 + (z1 - z0) * (x - x0) / (x1 - x0)
        return .8
    def slab_of(P, d, mat):
        c = sum((Vector(p) for p in P), Vector((0, 0))) / len(P); g = .016; Q = []
        for p in P:
            v = Vector(p) - c; Q.append(Vector((p[0] if abs(p[0]) > H - .001 else p[0] - math.copysign(g, v.x), p[1] - math.copysign(g, v.y))))
        e = [abs(q.x) > H - .001 for q in Q]; rings = []
        for y, k in ((-d, .05), (-d + .05, 0), (d - .05, 0), (d, .05)):
            rings.append([Vector((q.x if e[i] else q.x - math.copysign(k, q.x - c.x), y, q.y - math.copysign(k, q.y - c.y))) for i, q in enumerate(Q)])
        loft(rings, [mat])
    for i in range(5):
        (a0, a1), (b0, b1) = lo[i], lo[i + 1]; slab_of([(a0, 0), (b0, 0), (b1, z_at(b1))] + [m for m in mid[::-1] if a1 + .001 < m[0] < b1 - .001] + [(a1, z_at(a1))], .345 if i in (0, 4) else .345 + rnd.uniform(-.02, .05), BASALT if i == 3 else BERM)
        (a0, a1), (b0, b1) = hi[i], hi[i + 1]; slab_of([(a0, z_at(a0))] + [m for m in mid if a0 + .001 < m[0] < b0 - .001] + [(b0, z_at(b0)), (b1, top), (a1, top)], .31 if i in (0, 4) else .31 + rnd.uniform(-.02, .05), BASALT if i == 1 else BERM)
    for x, z, a in ((-1.5, .42, .2), (.64, .45, .1), (-1.1, 1.24, 0), (1.22, 1.24, .1)):       # steel cramps across the joints
        for y in (-.375, .375):
            box(T(x, y, z, 0, 0, a), .34, .035, .07, GREY, 0)
            for s in (-1, 1):
                box(T(x, y, z, 0, 0, a) @ T(s * .16, 0, 0), .07, .05, .16, GREY, 0)
    printed([Vector((-H, 0)), Vector((H, 0))], .2, .62, .44, 2, 1.49, .03)
    box(T(0, -.31, 1.6), .3, .06, .06, WARM, 0)
    stone(T(-.9, -.44, .02, 1) @ Matrix.Diagonal((.26, .2, .15, 1)), 540, sub=2, cuts=5)


def wall2():
    """The same bay fused smooth, buttressed, with a line of light and something watching."""
    W = [Vector((-WALL / 2, 0)), Vector((WALL / 2, 0))]
    box(T(0, 0, -.72), WALL, .8, 1.56, BASALT, 0); printed(W, 2.32, .84, .5, 9, 0., .012, [BASALT, BASALT])
    for s in (-1, 1):
        cyl(T(s * WALL / 2, 0, -1.5), .4, 1.5, BASALT, seg=12, bevel=0); cyl(T(s * WALL / 2, 0, 0), .41, 2.32, BASALT, r2=.24, seg=12, bevel=0); cyl(T(s * WALL / 2, 0, 2.32), .29, .25, HULL2, seg=12, bevel=0)
    sweep(W, [(-.36, 2.34), (-.36, 2.5), (-.22, 2.6), (.22, 2.6), (.3, 2.5), (.3, 2.34)], [HULL2])
    box(T(0, -.33, 2.27), WALL, .06, .055, WARM, 0)
    for x in (-1.73, 0, 1.73):                               # buttresses, thirds of a bay so the rhythm carries on
        for s in (-1, 1):
            loft([[Vector((x + u * w, s * y, z)) for u, y in ((-1, .2), (1, .2), (1, d), (-1, d))] for w, d, z in ((.27, .86, -1.3), (.25, .74, .0), (.2, .52, 1.35), (.15, .33, 2.2))], [BASALT, PRINT], None, pick=lambda i, j: 0, bevel=.02)
        box(T(x, -.55, 1.18, 0, -.16), .24, .03, .34, GREY, 0)
    for x in (-.865, .865):
        box(T(x, -.395, 1.1, 0, -.073), 1.1, .03, .75, GREY, .012); box(T(x, -.41, 1.1, 0, -.073), .05, .03, .75, DARK, 0)
    rod((0, 0, 2.55), (0, 0, 3.12), .032, GREY, 6); box(T(0, 0, 3.16), .16, .26, .13, HULL, .025); box(T(0, -.135, 3.16), .1, .015, .05, CYAN, 0); rod((0, .08, 3.2), (0, .08, 3.5), .007, FRAME, 4)
    for x in (-1.73, 1.73):
        rod((x, 0, 2.55), (x, 0, 2.82), .022, GREY, 5); cyl(T(x, 0, 2.8), .05, .07, CYAN, seg=8, bevel=0)


def wallgate():
    """Two leaning stone pylons and a pair of armoured leaves that lock along a stepped seam and slide back behind them."""
    box(T(0, 0, -.74), WALL, .8, 1.52, BASALT, 0); box(T(0, 0, .02), 3.7, .95, .07, GREY, .01); box(T(0, 0, .06), 3.6, .1, .03, DARK, 0)
    for s in (-1, 1):
        X = lambda x: s * x                                  # pylon: fused stone, battered, the inner face straight
        sec = lambda i, o, d, z, c: [Vector((X(a), b, z)) for a, b in ((i, -d + c), (i + c, -d), (o - c, -d), (o, -d + c), (o, d - c), (o - c, d), (i + c, d), (i, d - c))]
        loft([sec(1.78, 2.6, .68, 0, .1), sec(1.78, 2.6, .62, 1.5, .1), sec(1.78, 2.52, .5, 3.2, .1)], [BERM], bevel=.0); loft([sec(1.74, 2.55, .56, 3.16, .1), sec(1.74, 2.55, .56, 3.42, .1), sec(1.82, 2.4, .4, 3.62, .08)], [HULL2])
        for z, d in ((.78, .665), (1.95, .605)):
            loft([sec(1.76, 2.6, d, z, .1), sec(1.76, 2.6, d - .01, z + .13, .1)], [GREY])
        cyl(T(s * WALL / 2, 0, -1.5), .28, 3.05, BASALT, seg=12, bevel=0); box(T(X(2.17), -.66, 1.42, 0, -.045), .1, .05, .95, WARM, 0); box(T(X(2.17), .66, 1.42, 0, .045), .1, .05, .95, WARM, 0)
        cyl(T(X(2.1), 0, 3.6), .15, .08, DARK, seg=12, bevel=0); cyl(T(X(2.1), 0, 3.68), .11, .2, RED, seg=10, bevel=0); cyl(T(X(2.1), 0, 3.88), .13, .04, DARK, seg=10, bevel=0)
        # leaf outline: left takes the upper step, right the lower
        o = s * 1.8; m = [(-.3, .08), (-.3, 1.2), (.3, 1.85), (.3, 3.08)]; g = s * .012; P = [(o, .08)] + [(x + g, z) for x, z in m] + [(o, 3.08)]
        c = Vector((s * 1.0, 1.55)); inn = lambda k: [((x - s * k) if abs(x) > 1.7 else x + s * k, min(max(z, .08 + k), 3.08 - k)) for x, z in P]
        loft([[Vector((x, y, z)) for x, z in P] for y in (-.09, .09)], [DARK])
        for f in (-1, 1):
            loft([[Vector((x, f * y, z)) for x, z in inn(k)] for y, k in ((.08, .13), (.15, .16))], [HULL2 if s < 0 else HULL])
            for (x0, z0), (x1, z1) in zip(m, m[1:]):         # hazard edge along the seam
                L = math.hypot(x1 - x0, z1 - z0); box(T((x0 + x1) / 2 + s * .075, f * .1, (z0 + z1) / 2, 0, 0, math.atan2(x1 - x0, z1 - z0)), .07, .05, L * .97, ORANGE, 0)
            for z in (.62, 1.5, 2.55):
                x0 = -.3 if z < 1.2 else .3 if z > 1.85 else -.02; w = abs(o - x0) - .42; box(T(o - s * (w / 2 + .14), f * .16, z), w, .05, .13, GREY, .01)
            box(T(s * 1.2, f * .165, 2.1), .62, .03, .09, WARM, 0)
        box(T(s * 1.35, -.36, 3.2), .34, .1, .14, WHITE, 0)
    for f in (-1, 1):
        C = T(0, f * .13, 1.52, 0, -f * math.pi / 2); cyl(C @ T(0, 0, -.03), .3, .09, GREY, seg=8, bevel=0); torus(C @ T(0, 0, .06), .2, .03, WARM, 20); cyl(C @ T(0, 0, .02), .1, .07, DARK, seg=8, bevel=0)
    loft([[Vector((x, y, z)) for y, z in ((-.34, 3.12), (.34, 3.12), (.34, 3.36), (.2, 3.5), (-.2, 3.5), (-.34, 3.36))] for x in (-1.85, 1.85)], [DARK])
    for k in range(9):
        box(T(-.8 + k * .2, -.35, 3.24) @ Matrix.Rotation(.6, 4, "Y"), .08, .02, .17, ORANGE, 0)
    box(T(0, 0, 3.58), .3, .4, .18, HULL, .03); box(T(0, -.21, 3.58), .2, .02, .07, CYAN, 0)


# ---- the quarry ----
def quarry(t2=False):
    """Benches sawn into a rock shoulder, block by block, and the machine that does it."""
    rnd = random.Random(5)
    for k, (r, h, d, n) in enumerate(((2.62, 1.35, .74, 11), (1.98, .88, .66, 9), (1.4, .44, .56, 7))):   # tallest at the back, stepping down to the floor
        a0, a1 = (-.12 + k * .08, math.pi + .12 - k * .08)
        for i in range(n):
            if rnd.random() < .1 and 0 < i < n - 1:
                continue
            a = a0 + (a1 - a0) * (i + .5) / n; drop = .78 if i in (0, n - 1) else 1; hh = h * drop * rnd.uniform(.94, 1.08); w = 2 * (r + d / 2) * math.tan((a1 - a0) / n / 2) * .99
            box(T(0, 0, 0, a) @ T(r + rnd.uniform(-.04, .04), 0, hh / 2 - .05), d, w, hh + .1, (PRINT if i % 3 else PRINT2) if k == 2 else PRINT2 if k == 1 and i % 3 == 0 else BERM if rnd.random() < .85 else BASALT, .035)
    cyl(T(0, 0, -.06), 1.45, .1, BASALT, seg=20, bevel=0)
    for i in range(9):
        a = -.15 + (math.pi + .3) * i / 8; q = rnd.uniform(.2, .42); stone(T(2.98 * math.cos(a), 2.98 * math.sin(a), q * .2, i) @ Matrix.Diagonal((q * 1.2, q, q * .8, 1)), 560 + i, sub=2, cuts=6)
    # the block on the bed, and the gantry saw half way through it
    for x in (-.41, .41):
        box(T(x, -.1, .33), .74, .95, .62, PRINT, .02)
    for s in (-1, 1):
        x = s * 1.18; box(T(x, -.15, .06), .14, 2.3, .1, GREY, .01)
        for y in (-.42, .22):
            rod((x, y, .15), (x, -.1, 1.85), .055, ORANGE, 8); wy = T(x, y, .16, 0, 0, math.pi / 2) @ T(0, 0, -.06); cyl(wy, .1, .12, DARK, seg=10, bevel=0)
        rod((x, -.28, .85), (x, .08, .85), .035, ORANGE, 6)
    box(T(0, -.1, 1.9), 2.6, .22, .2, ORANGE, .02); box(T(.0, -.1, 1.88), .44, .42, .4, HULL, .05); box(T(0, -.32, 1.92), .26, .02, .1, CYAN, 0); box(T(0, -.1, 1.45), .14, .16, .6, GREY, .01)
    B = T(0, -.1, 1.02, 0, 0, math.pi / 2) @ T(0, 0, -.015); cyl(B, .6, .03, FRAME, seg=30, bevel=0); cyl(B @ T(0, 0, -.05), .16, .13, DARK, seg=12, bevel=0)
    for i in range(15):
        a = TAU * i / 15; box(B @ T(.61 * math.cos(a), .61 * math.sin(a), .015, a), .07, .06, .045, DARK, 0)
    box(T(1.18, -.1, 2.06), .3, .1, .1, WHITE, 0); beacon_light(-1.18, -.1, 2.0, .3)
    # sawn blocks, stacked for the wall
    for x, y, z, a in ((-1.75, -1.5, 0, .1), (-1.12, -1.55, 0, .05), (-1.8, -2.1, 0, .12), (-1.15, -2.12, 0, .02), (-1.5, -1.72, .43, .2), (-1.42, -2.2, .43, -.1)) + (() if t2 else ((1.5, -1.6, 0, -.3), (2.05, -1.35, 0, -.2), (1.72, -1.5, .43, -.05))):
        box(T(x, y, z + .21, a), .58, .46, .4, PRINT if (x * 7 + y * 3) % 2 > .8 else BASALT, .025)
    if not t2:
        return
    # crusher, belt and the heap it makes
    C = T(1.95, -1.05, 0, -.35)
    for sx in (-1, 1):
        for sy in (-1, 1):
            p, q = C @ Vector((sx * .38, sy * .34, 1.0)), C @ Vector((sx * .52, sy * .46, .04)); rod(p, q, .05, FRAME, 8); foot(q.x, q.y, 0, .14)
    box(C @ T(0, 0, .95), .82, .72, .5, HULL, .05); box(C @ T(0, -.37, .95), .5, .02, .16, ORANGE, 0); cyl(C @ T(-.44, 0, .95, 0, 0, math.pi / 2) @ T(0, 0, -.05), .27, .08, DARK, seg=18, bevel=0); cyl(C @ T(.4, 0, .95, 0, 0, math.pi / 2), .27, .08, DARK, seg=18, bevel=0)
    hop = [[Vector((sx * w, sy * d, z)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for w, d, z in ((.3, .26, 1.2), (.66, .56, 1.75), (.6, .5, 1.75), (.25, .2, 1.3))]; loft(hop, [ORANGE, DARK], C, pick=lambda i, j: 1 if i == 2 else 0)
    for i in range(5):
        stone(C @ T(-.28 + .16 * i, .12 * (-1) ** i, 1.66, i) @ Matrix.Scale(.2, 4), 590 + i, sub=2, cuts=6)
    a, b = Vector((1.7, -1.35, .42)), Vector((-.15, -2.35, 1.5)); d = (b - a); M = aim(a, b); ln = d.length; X = M.to_3x3().inverted() @ Vector((0, 0, 1))
    up = (Vector((0, 0, 1)) - d.normalized() * d.normalized().z).normalized(); side = d.normalized().cross(up); F = Matrix((side, d.normalized(), up)).transposed().to_4x4(); F.translation = a
    box(F @ T(0, ln / 2, .06), .34, ln, .03, RUBBER, 0)
    for s in (-1, 1):
        rod(F @ Vector((s * .2, 0, .05)), F @ Vector((s * .2, ln, .05)), .026, HULL2, 6); rod(F @ Vector((s * .2, 0, -.18)), F @ Vector((s * .2, ln, -.18)), .02, FRAME, 5)
        for i in range(7):
            rod(F @ Vector((s * .2, ln * i / 7, .05 if i % 2 else -.18)), F @ Vector((s * .2, ln * (i + 1) / 7, -.18 if i % 2 else .05)), .014, FRAME, 4)
        p = F @ Vector((s * .2, ln * .72, -.15)); rod(p, (p.x + s * .12, p.y - s * .1, .03), .032, FRAME, 6)
    for i in range(9):
        stone(F @ T(.04 * (-1) ** i, .2 + i * ln / 9.5, .12, i) @ Matrix.Scale(.075 + .02 * (i % 3), 4), 600 + i, sub=1, cuts=5)
    for y in (0, ln):
        cyl(F @ T(-.2, y, .03, 0, 0, math.pi / 2), .075, .4, DARK, seg=10, bevel=0)
    box(F @ T(0, ln, .32), .1, .06, .06, WHITE, 0)
    bm = half_ico(.72, 3, .95)
    for v in bm.verts:
        q = Vector((v.co.x, v.co.y)).length; v.co.z = max(0, (.72 - q) * 1.15) + noise.noise(v.co * 6) * .05 * (q < .68)
    obj("heap", bm, BERM, T(-.35, -2.45, 0))


# ---- guard robots ----
def berth(x):
    """Where one robot parks, nose out (-y): lit guides, contact arm, a charging post at the back."""
    for s in (-1, 1):
        box(T(x + s * .56, -.25, .15), .05, 1.55, .03, CYAN, 0); box(T(x + s * .62, -.25, .15), .07, 1.65, .05, GREY, .01)
    for k in range(3):
        for s in (-1, 1):
            box(T(x + s * .1, -.7 + k * .28, .135, s * .75), .28, .05, .012, ORANGE, 0)
    M = T(x, .82, 0); loft([[Vector((u * w, y0 + v * d, z)) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for w, d, y0, z in ((.34, .2, 0, .1), (.32, .18, .0, .85), (.22, .12, .08, 1.3))], [HULL], M, bevel=.02)
    box(M @ T(0, -.2, .62), .36, .03, .2, PANE, 0); box(M @ T(0, -.215, .62), .26, .02, .06, CYAN, 0); box(M @ T(0, -.21, .98, 0, .08), .07, .03, .22, WARM, 0)
    rod(M @ Vector((.0, -.16, .36)), M @ Vector((0, -.36, .36)), .045, GREY, 8); box(M @ T(0, -.4, .36), .3, .07, .12, ORANGE, .015)
    for s in (-1, 1):
        rod(M @ Vector((s * .2, .2, .3)), M @ Vector((s * .42, .34, .08)), .035, FOIL, 6)


def robotbay(n=1):
    """A charging dock under a solar sail."""
    w = 1.05 if n == 1 else 1.72; xs = [0] if n == 1 else [-.78, .78]
    pts = [(-w, -1.35), (w, -1.35), (w + .3, -.9), (w + .3, .95), (w - .1, 1.35), (-w + .1, 1.35), (-w - .3, .95), (-w - .3, -.9)]
    loft([[Vector((x, y, z)) for x, y in pts] for z in (.03, .12)], [GREY]); loft([[Vector((x * .95, y * .95, z)) for x, y in pts] for z in (.1, .132)], [DARK])
    for x, y in (pts[0], pts[1], pts[3], pts[6]):
        foot(x * .97, y * .97, 0, .15)
    for x in xs:
        berth(x)
    # canopy: a curved blade held from behind on raking struts
    W = w + .35; prof = [(1.5, 1.35), (1.25, 1.78), (.75, 2.0), (.1, 2.06), (-.6, 2.0), (-1.2, 1.86)]
    m = 6; loft([[Vector((x, y, z)) for y, z in prof] + [Vector((x, y, z - .07)) for y, z in prof[::-1]] for x in (-W, -W * .96, W * .96, W)], [HULL, ORANGE, HULL2], pick=lambda i, j: 1 if i != 1 or j == 5 else 2 if j > 5 else 0)
    for (y0, z0), (y1, z1) in zip(prof[1:], prof[2:]):
        c = 2 if n == 1 else 4
        for i in range(c):
            x = -W * .9 + W * 1.8 * (i + .5) / c; L = math.hypot(y1 - y0, z1 - z0); box(T(x, (y0 + y1) / 2, (z0 + z1) / 2 + .022, 0, math.atan2(z1 - z0, y1 - y0) + (math.pi if y1 < y0 else 0)), W * 1.8 / c * .94, L * .92, .02, CELLS, 0)
    for s in (-1, 1):
        x = s * (W - .14); rod((x, 1.2, .12), (x, 1.36, 1.5), .07, GREY, 8); rod((x, 1.2, .12), (x, -.35, 1.95), .045, FRAME, 8); rod((x, 1.32, 1.1), (x, .42, 1.96), .035, FRAME, 6); box(T(x * .55, -1.02, 1.82), W * .5, .06, .035, WHITE, 0)
        box(T(s * (w + .12), -1.1, .19), .1, .1, .12, WARM, 0)
    if n > 1:
        rod((0, 1.25, .12), (0, 1.36, 1.6), .06, GREY, 8); pod_can(T(0, 1.5, .42), .24, .9, FOIL, GREY)
        cyl(T(1.2, 1.1, 1.85), .16, .2, HULL, seg=14, bevel=0); torus(T(1.2, 1.1, 2.06), .16, .014, CYAN, 18)
    x = -W + .3; rod((x, 1.25, 1.75), (x, 1.25, 2.9), .016, GREY, 5); beacon_light(x, 1.25, 2.9)
    M = T(w + .1, .72, .44) if n == 1 else T(w + .1, .6, .44); box(M, .3, .55, .62, FOIL if n == 1 else HULL2, .04); box(M @ T(.155, 0, .1), .02, .3, .12, CYAN, 0)


def robot():
    """Six wheels, a wedge of armour, and a head that never blinks. Faces +x."""
    for s in (-1, 1):
        for x in (-.46, 0, .46):
            wheel(x, s * .34, .17, .13, FRAME, 9)
        P = (Vector((-.46, s * .25, .17)), Vector((-.2, s * .27, .36)), Vector((.0, s * .25, .17)), Vector((.24, s * .27, .38)), Vector((.46, s * .25, .17)))
        for a, b in zip(P, P[1:]):
            rod(a, b, .026, GREY, 6)
        box(T(-.02, s * .283, .44), .62, .012, .022, CYAN, 0)
    hull = [[Vector((x, y * w, z)) for y, z in ((-.7, lo), (.7, lo), (1, mid), (.72, hi), (-.72, hi), (-1, mid))] for x, w, lo, mid, hi in ((-.6, .2, .3, .42, .5), (-.5, .27, .24, .42, .57), (.22, .28, .23, .41, .56), (.5, .23, .25, .37, .44), (.65, .15, .29, .34, .37))]
    loft(hull, [HULL, DARK, ORANGE], pick=lambda i, j: 1 if j == 0 or i == 0 else 2 if i == 1 and j in (1, 5) and False else 0, bevel=.012)
    box(T(-.42, 0, .572), .12, .42, .02, ORANGE, 0); box(T(-.18, 0, .572), .28, .34, .02, SOLAR, 0); box(T(.6, 0, .36, 0, 0, .5), .02, .2, .03, WHITE, 0)
    cyl(T(.14, 0, .55), .13, .06, DARK, seg=16, bevel=0); cyl(T(.14, 0, .6), .06, .06, GREY, seg=10, bevel=0)
    H = T(.14, 0, .74); loft([[H @ Vector((x, y * w, z)) for y, z in ((-.7, lo), (.7, lo), (1, .0), (.66, hi), (-.66, hi), (-1, .0))] for x, w, lo, hi in ((-.17, .09, -.05, .05), (-.1, .13, -.085, .09), (.08, .13, -.085, .085), (.17, .09, -.055, .04))], [HULL, PANE], pick=lambda i, j: 0, bevel=.008)
    box(H @ T(.172, 0, 0), .014, .13, .05, PANE, 0); box(H @ T(.18, .0, .004), .01, .1, .016, CYAN, 0)
    rod(H @ Vector((.02, -.18, -.01)), H @ Vector((.42, -.18, -.01)), .015, CHAR, 8); box(H @ T(.02, -.17, -.01), .24, .07, .09, DARK, .012); cyl(H @ T(.36, -.18, -.01, 0, 0, math.pi / 2), .024, .08, GREY, seg=8, bevel=0)
    cyl(H @ T(-.03, .02, .085), .045, .05, DARK, seg=12, bevel=0); torus(H @ T(-.03, .02, .11), .045, .007, CYAN, 14); rod((-.5, .16, .55), (-.56, .16, .9), .006, FRAME, 4); beacon_light(-.5, -.16, .57, .1, .035)


# ---- theirs ----
def raidrover():
    """Not one of ours: black, low-browed, a ram on the front and a hold full of people."""
    for s in (-1, 1):
        for x in (-1.5, .02, 1.5):
            wheel(x, s * .98, .54, .42, MARK, 12); rod((x, s * .7, .54), (x * .8, s * .45, .95), .07, GREY, 8)
        loft([[Vector((x, s * y, z)) for x, z in ((-2.05, zz), (2.0, zz), (1.75, zz + .1), (-1.95, zz + .1))] for y, zz in ((.72, 1.12), (1.22, 1.04))], [ENEMY], None)                                   # mudguard
        box(T(-.1, s * 1.215, 1.1), 3.4, .02, .05, MARK, 0)
    S = lambda x, w, lo, mid, hi, k=.62: [Vector((x, y * w, z)) for y, z in ((-.72, lo), (.72, lo), (1, mid), (k, hi), (-k, hi), (-1, mid))]
    loft([S(-2.2, .7, .75, 1.2, 1.95), S(-2.0, .98, .62, 1.18, 2.2), S(.35, .98, .6, 1.16, 2.2), S(.62, .95, .6, 1.14, 2.08)], [ENEMY, MARK, DARK], pick=lambda i, j: 2 if j == 0 or i == 0 else 0, bevel=.025)                         # the hold
    loft([S(.6, .84, .6, 1.12, 1.98), S(1.15, .84, .6, 1.1, 1.9), S(1.85, .7, .62, 1.02, 1.32), S(2.2, .52, .68, .9, 1.02)], [ENEMY, DARK], pick=lambda i, j: 1 if j == 0 else 0, bevel=.02)                   # the cab
    M = T(1.53, 0, 1.655, 0, 0, .69); box(M, .5, .82, .03, DARK, 0); box(M @ T(.0, 0, .02), .16, .72, .02, REDLIT, 0)
    for s in (-1, 1):
        for k in range(3):                                   # slashes of red paint
            box(T(-1.45 + k * .34, s * .8, 1.71) @ Matrix.Rotation(.0, 4, "X") @ T(0, 0, 0, 0, s * .345, .42), .15, .02, .98, MARK, 0)
        box(T(-.05, s * .81, 1.68, 0, s * .345), .62, .03, .12, REDLIT, 0); box(T(2.17, s * .36, .8), .1, .2, .09, REDLIT, 0); box(T(1.0, s * .69, 1.5, 0, s * .38), .5, .03, .16, REDLIT, 0)
        rod((2.0, s * .5, .72), (2.42, s * .62, .62), .06, GREY, 8); box(T(-2.12, s * .5, 1.75), .12, .16, .1, RED, 0)
        cyl(T(-1.8, s * .62, 2.05), .1, .5, CHAR, seg=10, bevel=0)
    loft([[Vector((x, y * 1.12, z)) for x, z in ((2.3, .28), (2.42, .32), (2.36, .86), (2.24, .82))] for y in (-1, 1)], [GREY, MARK], pick=lambda i, j: 0, bevel=.01)                                                               # ram
    for k in range(5):
        box(T(2.4, -.88 + k * .44, .6, 0, 0, -.1) @ Matrix.Rotation(.6, 4, "X"), .03, .13, .56, MARK, 0)
    box(T(-2.24, 0, 1.18), .06, 1.0, .95, DARK, .02); box(T(-2.28, 0, 1.18), .03, .8, .06, REDLIT, 0); box(T(-2.3, 0, .62, 0, 0, .3), .5, 1.0, .05, GREY, 0)
    cyl(T(-.25, 0, 2.2), .36, .12, GREY, seg=14, bevel=0); loft([[Vector((x, y * w, z)) for y, z in ((-1, 2.32), (1, 2.32), (.6, h), (-.6, h))] for x, w, h in ((-.6, .24, 2.5), (-.1, .28, 2.64), (.2, .16, 2.44))], [ENEMY]); rod((.1, 0, 2.43), (1.05, 0, 2.47), .04, CHAR, 8); cyl(T(.95, 0, 2.466, 0, 0, math.pi / 2), .065, .16, GREY, seg=8, bevel=0)
    for x, y in ((-1.3, .3), (-1.3, -.3), (-.95, 0)):
        box(T(x, y, 2.3, x + y), .42, .32, .22, (CHAR, GREY, DARK)[int(y * 3) % 3], .03)
    rod((-1.9, .3, 2.1), (-2.05, .3, 3.3), .016, GREY, 5); box(T(-2.02, .3, 3.05), .015, .5, .26, MARK, 0); beacon_light(-2.05, .3, 3.32, 0, .09)


def raidhopper():
    """A flying cage: four engines, a deck with seats and no walls, a blind black cockpit on top."""
    pts = lambda r, z, k=.0: [Vector((r * math.cos(TAU * i / 8 + TAU / 16), r * math.sin(TAU * i / 8 + TAU / 16), z)) for i in range(8)]
    loft([pts(1.1, 1.25), pts(1.62, 1.5), pts(1.62, 1.72), pts(1.5, 1.78)], [ENEMY, MARK], pick=lambda i, j: 1 if i == 1 and j % 2 else 0, bevel=.02)
    for i in range(4):
        a = TAU * i / 4 + TAU / 8; c, s = math.cos(a), math.sin(a); orb(T(.62 * c, .62 * s, 1.16), .42, GREY if i % 2 else CHAR)
        q = T(1.42 * c, 1.42 * s, 0, a); cyl(q @ T(0, 0, .62), .3, .42, CHAR, r2=.12, seg=16, bevel=0); cyl(q @ T(0, 0, 1.0), .22, .75, ENEMY, seg=12); torus(q @ T(0, 0, 1.32), .225, .03, REDLIT, 18)
        b = a + TAU / 8; Q = T(0, 0, 0, b); k = Q @ Vector((1.95, 0, 1.25)); t = Q @ Vector((2.22, 0, .1)); rod(Q @ Vector((1.35, 0, 1.6)), k, .085, GREY, 8); rod(k, t, .065, FRAME, 8); cyl(Matrix.Translation((t.x, t.y, 0)), .34, .09, DARK, r2=.27, seg=12, bevel=0)
        for e in (-.35, .35):
            rod(Q @ Vector((1.2, e, 1.3)), Q @ Vector((2.08, 0, .72)), .035, GREY, 6)
        # cage
        p0, p1, p2 = Q @ Vector((1.45, 0, 1.75)), Q @ Vector((1.38, 0, 2.9)), Q @ Vector((.72, 0, 3.5)); rod(p0, p1, .06, MARK, 8); rod(p1, p2, .06, MARK, 8)
    for z, r in ((2.25, 1.44), (2.9, 1.39)):
        P = [Vector((r * math.cos(TAU * i / 8), r * math.sin(TAU * i / 8), z)) for i in range(8)]
        for i in range(8):
            if z > 2.5 or i not in (5, 6):                   # a gap in the rail where they jump off (-y)
                rod(P[i], P[(i + 1) % 8], .032, GREY, 6)
    cyl(T(0, 0, 1.75), .34, 1.8, DARK, r2=.26, seg=12, bevel=0)
    for i in range(6):                                       # jump seats round the spine
        M = T(0, 0, 1.78, TAU * i / 6 + .52) @ T(.55, 0, 0); box(M @ T(0, 0, .22), .32, .34, .08, CHAR, .02); box(M @ T(-.14, 0, .52), .07, .34, .56, MARK if i % 2 else CHAR, .02)
    R = [Vector((0, 0, 0))]; box(T(0, -1.85, 1.38, 0, .62), .85, .95, .06, GREY, .01); box(T(0, -1.86, 1.42, 0, .62), .06, .85, .02, REDLIT, 0)
    # cockpit
    C = lambda x, w, lo, mid, hi: [Vector((x, y * w, z)) for y, z in ((-.7, lo), (.7, lo), (1, mid), (.55, hi), (-.55, hi), (-1, mid))]
    loft([C(-.95, .45, 3.5, 3.8, 4.15), C(-.6, .85, 3.42, 3.85, 4.55), C(.35, .85, 3.42, 3.82, 4.5), C(.95, .55, 3.46, 3.7, 3.95), C(1.2, .3, 3.52, 3.62, 3.72)], [ENEMY, DARK, MARK], pick=lambda i, j: 1 if j == 0 else 2 if i == 1 and j in (1, 5) else 0, bevel=.02)
    M = T(.67, 0, 4.24, 0, 0, .742); box(M, .5, .62, .03, DARK, 0); box(M @ T(0, 0, .02), .16, .54, .02, REDLIT, 0)
    for s in (-1, 1):
        box(T(-.1, s * .672, 4.2, 0, s * .5), .6, .03, .1, REDLIT, 0); rod((.5, s * .72, 3.5), (1.45, s * .72, 3.45), .035, CHAR, 8); box(T(.55, s * .7, 3.5), .4, .13, .16, GREY, .02)
        loft([[Vector((x, s * y, z)) for x, z in q] for q, y in ((((-1.0, 4.05), (-.4, 4.1), (-.4, 4.16), (-1.0, 4.11)), .6), (((-1.35, 4.75), (-1.0, 4.8), (-1.0, 4.84), (-1.35, 4.79)), 1.25))], [MARK])
    rod((-.4, 0, 4.5), (-.45, 0, 5.6), .02, GREY, 5); beacon_light(-.45, 0, 5.62, 0, .11)


# ---------------------------------------------------------------- permanent ---
# What each building becomes: sintered stone, tall glass and brass where there was canvas and crates.
def apron(r, n=8):
    cyl(T(0, 0, -.15), r, .26, PAVER, seg=n, bevel=.05); cyl(T(0, 0, .11), r - .22, .03, HULL2, seg=n, bevel=.01)
    for i in range(n):
        a = TAU * (i + .5) / n; q = (r - .12) * math.cos(math.pi / n); cyl(T(q * math.cos(a), q * math.sin(a), .1), .06, .1, WHITE, seg=8, bevel=0)


def plate(w, d):
    box(T(0, 0, -.02), w, d, .3, PAVER, .05); box(T(0, 0, .13), w - .5, d - .5, .04, HULL2, .01)


def storey(r, z, h, n=20, lit=.6, x=0, y=0):
    """A round floor: glass behind stone fins, brass at the edge."""
    cyl(T(x, y, z), r - .1, h, PANE, seg=48)
    for i in range(n):
        a = TAU * i / n; M = T(x, y, z + h / 2, a); box(M @ T(r - .03, 0, 0), .2, .1, h, HULL, .02)
        if random.random() < lit:
            box(T(x, y, z + h * .48, a + math.pi / n) @ T(r - .1, 0, 0), .03, TAU * r / n * .62, h * .6, WARM, 0)
    cyl(T(x, y, z + h), r + .14, .16, HULL, seg=48); torus(T(x, y, z + h + .08), r + .15, .035, BRASS, 48)


def slab(w, d, h, z=0, x=0, y=0, bays=5, lit=.6):
    """The same idea with corners: a stone-framed glass block."""
    box(T(x, y, z + h / 2), w - .16, d - .16, h, PANE, .02)
    for s in (-1, 1):
        for i in range(bays + 1):
            q = -w / 2 + w * i / bays; box(T(x + q * .985, y + s * d / 2, z + h / 2), .14, .16, h, HULL, .02)
            if i < bays and random.random() < lit:
                box(T(x + q + w / bays / 2, y + s * (d / 2 - .07), z + h * .5), w / bays * .66, .03, h * .55, WARM, 0)
        for i in range(1, 4):
            q = -d / 2 + d * i / 4; box(T(x + s * w / 2, y + q, z + h / 2), .16, .14, h, HULL, .02)
    box(T(x, y, z + h + .07), w + .24, d + .24, .16, HULL, .03); box(T(x, y, z + h + .16), w + .1, d + .1, .03, BRASS, 0)


def habitat3():
    apron(3.95, 12); cyl(T(0, 0, 0), 3.2, .45, PAVER, seg=48)
    storey(3.05, .4, 1.15, 24); storey(2.35, 1.75, 1.05, 18); storey(1.6, 2.95, 1.05, 12, .8)
    for r, z, n in ((2.72, 1.74, 14), (1.98, 2.94, 10)):
        for i in range(n):
            if i % 3:
                a = TAU * i / n; foliage(r * math.cos(a), r * math.sin(a), z + .12, .2)
    glass_dome(0, 0, 4.15, 1.35); tree(0, 0, 4.15, .5); rod((0, 0, 5.2), (0, 0, 6.3), .03, BRASS, 6); box(T(0, 0, 6.3), .09, .09, .09, RED, 0)
    airlock(-1.2, -2.85, -math.pi / 2 - .35)


def greenhouse3():
    r = 3.1; apron(3.7, 16); cyl(T(0, 0, 0), r + .1, .5, PAVER, seg=64); storey(r, .45, .75, 28, .8)
    cyl(T(0, 0, 1.3), r - .15, .2, SOIL); glass_dome(0, 0, 1.36, r - .05, 1.05)
    for rr, n in ((2.5, 24), (1.8, 16)):
        for i in range(n):
            if i % 5:
                a = TAU * i / n; foliage(rr * math.cos(a), rr * math.sin(a), 1.6, .32)
    for a in range(7):
        tree(1.35 * math.cos(a * .9), 1.35 * math.sin(a * .9), 1.45, random.uniform(.8, 1.5))
    tree(0, 0, 1.45, 2.3); tree(.4, .3, 1.45, 1.9)
    torus(T(0, 0, 2.75), 2.0, .05, BRASS, 48); torus(T(0, 0, 1.4), r + .02, .07, BRASS, 64)
    for i in range(8):
        a = TAU * i / 8 + .2; box(T(2.1 * math.cos(a), 2.1 * math.sin(a), 2.65, a), .1, .6, .05, WHITE, 0)
    airlock(.3, -r + .1, -math.pi / 2)


def workshop2():
    plate(5.6, 4.8); slab(4.9, 3.9, 1.9, .1, bays=6); slab(2.4, 3.2, 1.3, 2.2, -1.1, .2, 3)
    for i in range(3):
        x = .75 + i * .8; box(T(x, .1, 2.55, 0, 0, .5), .75, 3.3, .07, PANE, 0); box(T(x + .3, .1, 2.42), .07, 3.4, .5, HULL)
    for x in (1.7, 2.15):
        cyl(T(x, 1.4, 2.1), .19, 2.2, HULL, seg=20); torus(T(x, 1.4, 4.2), .2, .04, BRASS, 20)
    box(T(-.3, -2.0, .85), 2.1, .12, 1.5, DARK); box(T(-.3, -2.07, .8), 1.85, .04, 1.25, WARM, 0); box(T(-.3, -2.35, 1.72), 2.4, .8, .09, BRASS)
    box(T(1.75, -2.25, .45), .7, .55, .6, ORANGE); rod((-2.3, -2.1, .1), (-2.3, -2.1, 4.4), .08, ORANGE, 8); rod((-2.3, -2.1, 4.3), (.6, -2.1, 4.3), .07, ORANGE, 8); rod((.3, -2.1, 4.3), (.3, -2.1, 3.1), .018, DARK, 5)


def laboratory2():
    apron(2.75, 12); storey(2.2, .1, 1.3, 18); storey(1.6, 1.6, 1.0, 14, .8); storey(1.15, 2.8, .7, 10, .9)
    obj("obs", half_ico(1.05, 3, .9), HULL, T(0, 0, 3.6), smooth=True); box(T(0, -.45, 4.2, 0, -.7), .3, 1.0, .1, DARK, 0); cyl(T(0, -.35, 4.05, 0, .75), .2, 1.2, BRASS, seg=16)
    airlock(.1, -2.05, -math.pi / 2)


def fuelplant2():
    plate(5.2, 4.2)
    for x, y in ((-1.55, .8), (-1.55, -.8), (-.05, .8)):
        M = T(x, y, 1.15); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=18, radius=.72); obj("sph", bm, HULL, M, smooth=True); torus(M, .73, .05, BRASS, 32)
        for i in range(5):
            a = TAU * i / 5; rod((x + .62 * math.cos(a), y + .62 * math.sin(a), .1), (x + .62 * math.cos(a), y + .62 * math.sin(a), 1.1), .05, GREY, 6)
    for x, y, h, r in ((1.2, .9, 4.4, .42), (2.0, .4, 3.5, .32), (1.25, -.45, 2.8, .46)):
        cyl(T(x, y, .1), r, h, HULL if r > .4 else FOIL, seg=28); obj("c", half_ico(r, 3, .6), BRASS, T(x, y, .1 + h), smooth=True)
        for q in range(1, 6):
            torus(T(x, y, .1 + h * q / 6), r + .02, .035, GREY, 24)
    for p in (((-1.55, .8, 1.95), (1.2, .9, 1.95)), ((1.2, .9, 3.4), (2.0, .4, 3.0)), ((2.0, .4, 1.2), (1.25, -.45, 1.2)), ((-1.55, -.8, .6), (1.25, -.45, .6))):
        rod(*p, .09, BRASS, 8)
    slab(1.5, 1.0, 1.1, .1, 1.7, -1.45, 3, 1); rod((-2.2, 1.7, .1), (-2.2, 1.7, 5.2), .07, GREY, 8); box(T(-2.2, 1.7, 5.25), .14, .14, .16, RED, 0)


def infirmary2():
    plate(4.8, 4.0); slab(4.1, 3.0, 1.35, .1, bays=6, lit=.9); slab(2.6, 2.3, 1.1, 1.65, .2, .1, 4, .9)
    box(T(.2, .1, 2.98), 1.5, .44, .1, RED, 0); box(T(.2, .1, 2.98), .44, 1.5, .1, RED, 0)
    for x in (-1.6, 1.75):
        foliage(x, -.6, 1.8, .24); foliage(x, .5, 1.8, .24)
    airlock(0, -1.35, -math.pi / 2)


def radiationshelter2():
    apron(3.2, 8)
    for r, z, h in ((2.75, 0, .75), (2.15, .75, .65), (1.5, 1.4, .6)):
        cyl(T(0, 0, z + .1), r, h, HULL2, r2=r - .32, seg=8, bevel=.05); torus(T(0, 0, z + h + .06), r - .3, .035, BRASS, 8)
        for i in range(8):
            a = TAU * (i + .5) / 8
            if i != 5 and i != 6:
                box(T((r - .2) * .93 * math.cos(a), (r - .2) * .93 * math.sin(a), z + .1 + h * .55, a), .12, .7, .11, WARM, 0)
    cyl(T(0, 0, 2.0), .8, .35, DARK, seg=8); rod((.3, .3, 2.2), (.3, .3, 3.8), .05, GREY, 8)
    airlock(0, -2.2, -math.pi / 2)
    for s in (-1, 1):
        box(T(s * .95, -2.5, .65), .34, 1.3, 1.3, HULL2, .06)


def storagedepot2():
    plate(4.9, 4.1); box(T(0, 0, 1.0), 4.3, 3.5, 1.8, HULL, .05)
    for i in range(7):
        for s in (-1, 1):
            box(T(-1.95 + i * .65, s * 1.78, 1.0), .12, .12, 1.8, HULL2, .02)
    for i in range(4):
        x = -1.6 + i * 1.07; bm = bmesh.new(); A = [[bm.verts.new((x + .53 * math.cos(math.pi * j / 10), yy, 1.9 + .42 * math.sin(math.pi * j / 10))) for j in range(11)] for yy in (-1.8, 1.8)]
        for j in range(10):
            bm.faces.new((A[0][j], A[0][j + 1], A[1][j + 1], A[1][j]))
        bm.faces.new(A[0]); bm.faces.new(A[1][::-1]); obj("barrel", bm, HULL2 if i % 2 else HULL, None); box(T(x, 0, 2.33), .3, 2.6, .05, PANE, 0)
    for x in (-1.3, .1, 1.5):
        box(T(x, -1.82, .75), .95, .08, 1.15, ORANGE, .01); box(T(x, -1.9, 1.5), 1.0, .3, .05, BRASS, 0); box(T(x, -1.87, 1.42), .5, .05, .06, WHITE, 0)


def vehiclebay2():
    vehiclebay(); plate(5.0, 5.4)
    for s in (-1, 1):
        slab(.9, 3.4, 1.3, .1, s * 2.05, .4, 2); torus(T(0, .4 + s * 1.9, .1, 0, math.pi / 2), 2.0, .07, BRASS, 48)
    storey(.7, 1.6, .7, 10, 1, 2.0, 1.4); rod((2.0, 1.4, 2.4), (2.0, 1.4, 3.8), .03, GREY, 6); box(T(2.0, 1.4, 3.8), .1, .1, .1, RED, 0)


def garden():
    """A little glass-roofed park. They turn up once the place is worth walking around."""
    cyl(T(0, 0, -.1), 1.25, .3, PAVER, seg=12, bevel=.04); cyl(T(0, 0, .2), 1.0, .12, SOIL, seg=24); torus(T(0, 0, .3), 1.05, .05, BRASS, 32); glass_dome(0, 0, .28, 1.05, 1.15)
    tree(0, 0, .3, .55)
    for i in range(6):
        a = TAU * i / 6; foliage(.65 * math.cos(a), .65 * math.sin(a), .4, .2)


def portal(z=0, lit=WARM):
    """The way down: a round door in a concrete collar, set into a bank of regolith."""
    M = T(0, -1.75, 1.05 + z) @ Matrix.Rotation(math.pi / 2, 4, 'X')
    cyl(M @ T(0, 0, -.5), 1.12, .62, HULL2, seg=28, bevel=.05); torus(M @ T(0, 0, .13), .98, .07, ORANGE, 40); cyl(M @ T(0, 0, .02), .9, .1, DARK, seg=28); cyl(M @ T(0, 0, .1), .62, .05, GREY, seg=24); torus(M @ T(0, 0, .17), .3, .04, HULL, 24)
    for i in range(6):
        a = TAU * i / 6; rod(M @ Vector((.1 * math.cos(a), .1 * math.sin(a), .17)), M @ Vector((.58 * math.cos(a), .58 * math.sin(a), .17)), .025, HULL, 6)
    for s in (-1, 1):
        box(T(s * 1.35, -2.25, .5), .22, 1.5, 1.0, HULL2, .04); box(T(s * 1.35, -2.98, .85), .1, .04, .14, lit, 0)
    box(T(0, -2.4, .06), 2.4, 1.7, .12, DECK, .02)


def tunnels():
    bm = half_ico(2.5, 4, .66)
    for v in bm.verts:
        v.co += v.co.normalized() * noise.fractal(v.co * .8, 1, 2, 4) * .2
    obj("bank", bm, BERM, T(0, .35, -.05), smooth=True); portal()
    for x, y, h in ((-.9, .5, 2.5), (.9, .9, 2.3)):
        cyl(T(x, y, 0), .2, h, GREY, seg=14); cyl(T(x, y, h), .3, .12, ORANGE, seg=14)
    for i in range(7):
        a = 1.0 + i * .33; stone(T(2.6 * math.cos(a), .4 + 2.5 * math.sin(a), .1, i) @ Matrix.Scale(.24 + .1 * (i % 3), 4), 410 + i, sub=2, cuts=5)
    # the cutting head that dug it, parked beside the door
    M = T(2.15, -1.3, .62, .5); cyl(M @ Matrix.Rotation(math.pi / 2, 4, 'Y') @ T(0, 0, -.55), .5, .9, HULL, seg=20); cyl(M @ Matrix.Rotation(math.pi / 2, 4, 'Y') @ T(0, 0, .35), .56, .14, DARK, r2=.3, seg=20)
    for i in range(7):
        a = TAU * i / 7; box(M @ T(.5, .36 * math.cos(a), .36 * math.sin(a)), .12, .1, .1, ORANGE, 0)
    for s in (-1, 1):
        box(M @ T(0, s * .42, -.48), 1.1, .2, .26, DARK, .04)


def tunnels2():
    apron(3.1, 10); bm = half_ico(2.4, 4, .8)
    for v in bm.verts:
        v.co += v.co.normalized() * noise.fractal(v.co * .8, 1, 2, 4) * .12
    obj("bank", bm, BERM, T(0, .35, .02), smooth=True); portal(.08)
    # light wells: glass eyes over the streets below
    for x, y, r in ((0, .5, .8), (-1.35, .9, .42), (1.35, .9, .42)):
        z = 1.75 if r > .5 else 1.15; cyl(T(x, y, z - .3), r + .1, .4, HULL2, seg=18, bevel=.04); torus(T(x, y, z + .1), r + .04, .04, BRASS, 32); glass_dome(x, y, z + .1, r, .9); foliage(x, y, z + .25, r * .4)
    for i in range(8):
        a = TAU * (i + .5) / 8
        if not 4 < i < 7:
            box(T(2.42 * math.cos(a), .35 + 2.42 * math.sin(a), .62, a), .12, .5, .2, WARM, 0)


def box_found():
    """Somebody's sealed container: plain, black, humming."""
    box(T(0, 0, .75), 1.5, 1.5, 1.5, MONO, .07)
    for z in (.25, .75, 1.25):
        box(T(0, 0, z), 1.53, 1.53, .05, GREY, 0)
    for s in (-1, 1):
        box(T(s * .765, 0, .98), .02, .5, .07, CYAN, 0); box(T(0, s * .765, .98), .5, .02, .07, CYAN, 0)
        for q in (-1, 1):
            box(T(s * .74, q * .74, .75), .12, .12, 1.56, GREY, .02)
    for i in range(9):
        a = TAU * i / 9 + .3; stone(T(1.35 * math.cos(a), 1.35 * math.sin(a), .02, i) @ Matrix.Scale(.12 + .05 * (i % 3), 4), 430 + i, sub=2, cuts=5)


def flag():
    """A marker the drone drops: weight, pole, bright cloth, a light on top."""
    cyl(T(0, 0, 0), .4, .16, DARK, r2=.3, seg=16); rod((0, 0, .1), (0, 0, 3.2), .035, HULL, 8); box(T(.62, 0, 2.7), 1.2, .025, .75, ORANGE, 0); box(T(.62, 0, 2.7), .5, .035, .3, HULL, 0); obj("lamp", half_ico(.1, 2, 1), CYAN, T(0, 0, 3.2))
    torus(T(0, 0, .04), 1.6, .04, ORANGE, 48)


def lost_colony():
    """Two old domes that outlived their mission, patched and half buried."""
    for x, y, r in ((-1.3, 0, 1.5), (1.5, .5, 1.1)):
        obj("dome", half_ico(r, 3, .85), HULL2, T(x, y, 0)); cyl(T(x, y, 0), r + .12, .3, GREY, seg=24); torus(T(x, y, r * .5), r * .87, .05, ORANGE, 32)
    box(T(.25, .2, .4), 1.6, .7, .8, HULL2, .08); box(T(-1.3, -1.42, .55), .7, .2, 1.0, DARK, .04); box(T(-1.3, -1.53, .8), .3, .03, .25, WARM, 0); box(T(1.5, -.5, .5), .4, .06, .2, WARM, 0)
    rod((2.6, -.9, 0), (3.0, -.6, 2.2), .05, GREY, 8); box(T(3.05, -.58, 2.2, .5), .8, .05, .5, CELLS, 0)
    for i in range(3):
        box(T(-2.6 + i * .7, -2.0 - .2 * (i % 2), .25, i), .5, .5, .5, (ORANGE, HULL, GREY)[i], .04)
    bm = half_ico(1.4, 3, .3); obj("drift", bm, BERM, T(-2.4, .9, -.05), smooth=True)


def reactor():
    """Fusion: a ring of hot gas held by eighteen magnets, open to the thin air because the thin air is free cooling."""
    apron(3.0, 8); cyl(T(0, 0, .1), 2.45, .34, HULL2, seg=32); torus(T(0, 0, .46), 2.42, .03, BRASS, 48)
    torus(T(0, 0, 1.42), 1.5, .5, GREY, 72); torus(T(0, 0, 1.42), 1.99, .035, CYAN, 72); torus(T(0, 0, 1.92), 1.5, .03, CYAN, 72)
    for i in range(18):
        a = TAU * i / 18; C = T(1.5 * math.cos(a), 1.5 * math.sin(a), 1.42, a)
        torus(C @ T(0, 0, 0, 0, math.pi / 2), .66, .085, BRASS if i % 3 == 0 else HULL, 22)
        if i % 3 == 0:
            box(C @ T(.3, 0, -.72), .42, .2, .6, HULL2, .03); box(C @ T(.74, 0, 0), .12, .3, .5, DARK, .03)
    cyl(T(0, 0, .4), .5, 2.5, HULL, seg=28); cyl(T(0, 0, 2.9), .56, .16, GREY, seg=28)                      # the column in the middle
    for z in (.9, 1.5, 2.1, 2.62):
        torus(T(0, 0, z), .51, .035, CYAN, 28)
    obj("cap", half_ico(.46, 3, .5), HULL2, T(0, 0, 3.04), smooth=True); rod((0, 0, 3.1), (0, 0, 4.1), .02, FRAME, 6); box(T(0, 0, 4.12), .1, .1, .1, RED, 0)
    for s in (-1, 1):                                                          # radiators: heat has to go somewhere
        for k in range(5):
            box(T(s * (2.72 + k * .11), .1, 1.15), .035, 2.3, 1.7, HULL if k % 2 else GREY, .01)
        rod((s * 1.9, -.9, .55), (s * 3.2, -.9, .55), .09, BRASS, 10); rod((s * 1.9, 1.1, .55), (s * 3.2, 1.1, .55), .09, BRASS, 10)
        box(T(s * 2.95, .1, .22), .75, 2.5, .24, DARK, .03)
    box(T(0, -2.62, .62), 1.7, .8, 1.05, HULL, .06); box(T(0, -3.03, .74), 1.2, .03, .34, WARM, 0); box(T(0, -2.62, 1.17), 1.5, .6, .08, DARK, .02)


def heatwell():
    """A shaft to warm rock: a stubby derrick over the wellhead, lagged pipes, and a turbine that never stops."""
    plate(4.8, 4.0); cyl(T(-1.0, .2, .08), .85, .34, HULL2, seg=24); torus(T(-1.0, .2, .43), .78, .045, WARM, 36); cyl(T(-1.0, .2, .4), .34, .9, GREY, seg=20)
    for z in (.62, .92, 1.22):
        cyl(T(-1.0, .2, z), .44, .08, BRASS, seg=20, bevel=0)
    leg = lambda k, t: (-1.0 + (1.05 - .8 * t) * math.cos(TAU * k / 4 + TAU / 8), .2 + (1.05 - .8 * t) * math.sin(TAU * k / 4 + TAU / 8), .15 + 3.75 * t)
    for k in range(4):
        rod(leg(k, 0), leg(k, 1), .06, FRAME, 8); box(T(*leg(k, 0)[:2], .14), .3, .3, .16, DARK, .02)
        for j in range(4):
            t, u = j / 4, (j + 1) / 4
            rod(leg(k, t), leg((k + 1) % 4, u), .028, GREY, 5); rod(leg(k, u), leg((k + 1) % 4, u), .034, FRAME, 6)
    box(T(-1.0, .2, 3.95), .62, .62, .2, ORANGE, .03); rod((-1.0, .2, 3.9), (-1.0, .2, 1.3), .05, DARK, 8); box(T(-1.0, .2, 4.12), .12, .12, .14, RED, 0)
    M = T(1.15, .35, .98, 0, math.pi / 2); cyl(M @ T(0, 0, -1.25), .66, 2.5, HULL, seg=32)                 # turbine hall
    for q in (-1.05, -.35, .35, 1.05):
        cyl(M @ T(0, 0, q - .05), .7, .1, GREY, seg=32, bevel=0)
    for q in (-1.27, 1.25):
        cyl(M @ T(0, 0, q), .5, .05, DARK, seg=24, bevel=0)
    box(T(1.15, .35, .3), 1.0, 2.3, .4, DECK, .03); box(T(1.86, .35, .98), .03, 1.5, .16, WARM, 0)
    for y, z, m in ((-.05, .62, FOIL), (.45, .95, FOIL)):
        rod((-.7, y, z), (.65, y, z), .11, m, 14); cyl(T(-.1, y, z, 0, 0, math.pi / 2), .15, .07, GREY, seg=14, bevel=0)
    for k in range(3):                                                         # vents
        cyl(T(.55 + k * .6, -1.35, .1), .2, 1.0 + .18 * k, HULL2, seg=18); torus(T(.55 + k * .6, -1.35, 1.12 + .18 * k), .2, .03, BRASS, 18)
    box(T(-1.3, -1.45, .55), 1.0, .6, .8, HULL, .05); box(T(-1.3, -1.76, .66), .7, .03, .22, WARM, 0)


def shield():
    """Whatever was in the box, clamped in a frame we do understand. The ring round it touches nothing."""
    apron(2.3, 6); cyl(T(0, 0, .1), 1.55, .3, HULL2, seg=6, bevel=.05); torus(T(0, 0, .43), 1.42, .035, CYAN, 6)
    box(T(0, 0, 1.75, .5, .16), .62, .62, 1.7, MONO, .02)
    for i in range(3):
        a = TAU * i / 3 + TAU / 12; p = [(1.45, .35), (1.72, 1.0), (1.62, 1.85), (1.12, 2.55), (.62, 2.75)]
        q = [Vector((r * math.cos(a), r * math.sin(a), z)) for r, z in p]
        for u, v in zip(q, q[1:]):
            rod(u, v, .11, HULL, 10)
        for u in q[1:-1]:
            obj("k", half_ico(.14, 2, 1.), BRASS, Matrix.Translation(u), smooth=True)
        rod(q[-1], Vector((.3 * math.cos(a), .3 * math.sin(a), 2.35)), .05, BRASS, 8); rod(q[1], Vector((.32 * math.cos(a), .32 * math.sin(a), 1.2)), .045, BRASS, 8)
        box(T(1.75 * math.cos(a + 1.05), 1.75 * math.sin(a + 1.05), .5, a + 1.05), .5, .7, .75, DARK, .04); box(T(2.01 * math.cos(a + 1.05), 2.01 * math.sin(a + 1.05), .58, a + 1.05), .03, .44, .12, CYAN, 0)
    torus(T(0, 0, 1.75, 0, .22), 1.05, .045, CYAN, 64); torus(T(0, 0, 1.75, 0, .22), 1.16, .025, FRAME, 64)


def railgun():
    """No barrel: two rails with the light between them, a bank of capacitors behind, and the same four feet as the cannon."""
    for i in range(4):
        Q = T(0, 0, 0, TAU * i / 4 + TAU / 8); loft([[Q @ Vector((x, y * w, z)) for y, z in ((-1, lo), (1, lo), (.7, hi), (-.7, hi))] for x, w, lo, hi in ((.3, .22, .2, .66), (1.0, .16, .1, .38), (1.5, .14, .06, .2))], [HULL2], None, bevel=.015)
        cyl(Q @ T(1.5, 0, 0), .28, .1, GREY, seg=8); rod(Q @ Vector((.42, 0, .7)), Q @ Vector((1.15, 0, .35)), .05, BRASS, 8)
    cyl(T(0, 0, .15), .62, .55, DARK, r2=.52, seg=12); cyl(T(0, 0, .7), .66, .14, GREY, seg=28); torus(T(0, 0, .87), .56, .024, CYAN, 36)
    M = T(0, 0, 1.62)
    for s in (-1, 1):
        loft([[Vector((x, s * y, z)) for x, z in ((-.8, -.76), (.3, -.76), (.7, -.2), (.5, .3), (-.6, .3), (-.95, -.2))] for y in (.34, .46)], [HULL], M, bevel=.02)
        loft([[Vector((x, s * y, z)) for y, z in ((.05, -.17), (.2, -.17), (.24, 0), (.2, .17), (.05, .17), (.07, 0))] for x in (.1, 3.3)], [CARBON], M, bevel=.01)          # the rails
        box(M @ T(1.75, s * .235, 0), 2.7, .02, .05, BRASS, 0)
        for k in range(3):
            cyl(M @ T(-1.35 + k * .02, s * .24, -.32 + k * .3, 0, 0, math.pi / 2), .13, .9, FOIL, seg=16); cyl(M @ T(-1.38, s * .24, -.32 + k * .3, 0, 0, math.pi / 2), .09, .05, DARK, seg=12, bevel=0)
        rod(M @ Vector((-.5, s * .3, .3)), M @ Vector((.6, s * .17, .22)), .035, ORANGE, 8)
    box(M @ T(1.72, 0, 0), 3.0, .05, .04, CYAN, 0)
    for x in (.75, 1.35, 1.95, 2.55, 3.1):
        box(M @ T(x, 0, .21), .13, .52, .07, GREY, .01); box(M @ T(x, 0, -.21), .13, .52, .07, GREY, .01)
        for s in (-1, 1):
            box(M @ T(x, s * .265, 0), .13, .06, .42, GREY, .01)
    box(M @ T(-.35, 0, 0), 1.0, .6, .5, DARK, .05); box(M @ T(-.9, 0, .02), .5, .66, .95, HULL2, .05)
    H = M @ T(-.25, .1, .36); cyl(H @ T(0, 0, -.1), .07, .24, DARK, seg=10, bevel=0); box(H @ T(.04, 0, .26), .32, .46, .26, HULL, .05); box(H @ T(.21, 0, .26), .02, .38, .15, PANE, 0); box(H @ T(.225, .1, .26), .012, .1, .07, RED, 0); rod((-.6, -.2, 1.9), (-.68, -.2, 2.95), .011, FRAME, 5)


MODELS = {
    "Reactor1": reactor, "HeatWell1": heatwell, "Shield1": shield, "Turret3": railgun,
    "Tunnels1": tunnels, "Tunnels2": tunnels2, "Box": box_found, "Flag": flag, "Lost": lost_colony,
    "Habitat3": habitat3, "Greenhouse3": greenhouse3, "Workshop2": workshop2, "Laboratory2": laboratory2, "FuelPlant2": fuelplant2, "Infirmary2": infirmary2, "RadiationShelter2": radiationshelter2,
    "StorageDepot2": storagedepot2, "VehicleBay2": vehiclebay2, "Barracks2": barracks2, "Barricade2": barricade2, "Watchtower2": watchtower2, "DronePad2": dronepad2, "Garden": garden,
    "Wall1": wall, "Wall2": wall2, "WallGate": wallgate, "Quarry1": quarry, "Quarry2": lambda: quarry(True), "RobotBay1": robotbay, "RobotBay2": lambda: robotbay(2), "Robot": robot, "RaidRover": raidrover, "RaidHopper": raidhopper,
    "Turret1": turret, "Turret2": cannon, "Barracks1": barracks, "Barricade1": barricade, "Drone": drone, "DronePad1": dronepad, "Watchtower1": watchtower, "Rival": rival,
    "Habitat1": habitat1, "Habitat2": habitat2, "Greenhouse1": greenhouse1, "Greenhouse2": greenhouse2,
    "LifeSupport1": lifesupport, "LifeSupport2": lambda: lifesupport(True), "Generator1": generator, "Generator2": lambda: generator(True),
    "Workshop1": workshop, "Laboratory1": laboratory, "FuelPlant1": fuelplant, "CommsArray1": comms, "CommsArray2": lambda: comms(True),
    "Infirmary1": infirmary, "RadiationShelter1": radiationshelter, "StorageDepot1": storagedepot, "VehicleBay1": vehiclebay,
    "Pad": pad, "Hopper": hopper, "Rover": lambda: rover(0, 0, 0), "Crew": lambda: crew(0, 0, 0),
    "Mast": lambda: mast(0, 0),
    "TubeA": lambda: tube(False), "TubeB": lambda: tube(True), "Ice": ice_field, "Ore": ore_vein, "Pod": pod, "Wreck": wreck, "Cave": lava_tube, "Monolith": monolith, "Beacon": beacon,
    "Crag0": lambda: crag(3), "Crag1": lambda: crag(5), "Clutter0": lambda: clutter(0), "Clutter1": lambda: clutter(1), **{"Rock%d" % i: (lambda i=i: rocks(i)) for i in range(5)},
}


# ---------------------------------------------------------------------- bake ---
def srgb8(h):
    return [int(h[i:i + 2], 16) for i in (1, 3, 5)]


def bake(name, build):
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    random.seed(name); build()
    for o in bpy.data.objects:
        for m in o.modifiers:
            if m.type == "BEVEL":
                m.segments = 1
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    pos, nor, look, uv, glass = [], [], [], [], []
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles()
        nt = len(me.loop_triangles)
        if not nt:
            continue
        co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        vi = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("vertices", vi)
        li = np.empty(nt * 3, np.int32); me.loop_triangles.foreach_get("loops", li)
        mi = np.empty(nt, np.int32); me.loop_triangles.foreach_get("material_index", mi)
        cn = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", cn); cn = cn.reshape(-1, 3)
        W = np.array(o.matrix_world); p = co[vi] @ W[:3, :3].T + W[:3, 3]
        n = cn[li] @ np.linalg.inv(W[:3, :3]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
        names = [m.name for m in o.data.materials]
        mats = np.repeat(mi, 3)
        L = np.array([[*srgb8(LOOK[k][0]), LOOK[k][1] * 255, LOOK[k][2] * 255, LOOK[k][3] * 255, LOOK[k][4]] for k in names], np.float32)[mats]
        ext = np.maximum(np.ptp(co, axis=0), 1e-6)
        u = (co[vi] - co.min(0)) / ext
        pos.append(p); nor.append(n); look.append(L); uv.append(u[:, :2]); glass.append(np.array([k == "glass" for k in names])[mats])
        ev.to_mesh_clear()
    pos, nor, look, uv, glass = map(np.concatenate, (pos, nor, look, uv, glass))
    key = np.concatenate([np.round(pos * 2000), np.round(nor * 40), look, np.round(uv * 255), glass[:, None]], 1).astype(np.int32)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
    V, N, Lk, U = pos[first], nor[first], look[first], uv[first]
    solid = inv.reshape(-1, 3)[~glass.reshape(-1, 3)[:, 0]]; clear = inv.reshape(-1, 3)[glass.reshape(-1, 3)[:, 0]]
    # occlusion against itself and the ground; glass blocks nothing
    G = 40.
    quads = [Vector((-G, -G, 0)), Vector((G, -G, 0)), Vector((G, G, 0)), Vector((-G, G, 0))]
    ground = [] if name.startswith(("Rock", "Crag", "Wall")) else [(len(V), len(V) + 1, len(V) + 2), (len(V), len(V) + 2, len(V) + 3)]
    tree = BVHTree.FromPolygons([Vector(v) for v in V] + quads, [tuple(t) for t in solid.tolist()] + ground)
    rnd = np.random.default_rng(3); d = rnd.normal(size=(RAYS, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True)
    far, ao = 2.2, np.ones(len(V))
    cast = tree.ray_cast
    for i in range(len(V)):
        if Lk[i, 5] > 0:
            continue
        n = N[i]; o = Vector(V[i] + n * .02); lost = 0.
        dirs = d * 1.0 + n * 1.02                              # cosine weighted
        for q in dirs.tolist():
            h = cast(o, q, far)[3]
            if h is not None:
                lost += 1 - (h / far) ** .7
        ao[i] = max(.12, 1 - 1.12 * lost / RAYS)
    scale = float(np.abs(V).max()) or 1.
    P = np.zeros((len(V), 4), "<i2"); P[:, :3] = np.round(np.stack([V[:, 0], V[:, 2], -V[:, 1]], 1) / scale * 32767)
    Q = np.zeros((len(V), 4), "i1"); Q[:, :3] = np.round(np.stack([N[:, 0], N[:, 2], -N[:, 1]], 1) * 127)
    C = np.concatenate([Lk[:, :3], ao[:, None] * 255], 1).round().astype("u1"); M = Lk[:, 3:7].round().astype("u1")
    UV = np.zeros((len(V), 4), "u1"); UV[:, :2] = np.round(U * 255)
    with open(os.path.join(OUT, name + ".bin"), "wb") as f:
        f.write(np.array([0x314C4853, len(V), solid.size, clear.size], "<u4").tobytes()); f.write(np.array([scale], "<f4").tobytes())
        for a in (P, Q, C, M, UV):
            f.write(a.tobytes())
        f.write(np.concatenate([solid.ravel(), clear.ravel()]).astype("<u4").tobytes())
        size = f.tell()
    print("MODEL %-18s %6d verts %6d tris %5d KB" % (name, len(V), (solid.size + clear.size) // 3, size // 1024), flush=True)


os.makedirs(OUT, exist_ok=True)
for name, build in MODELS.items():
    if ONLY is None or name in ONLY:
        bake(name, build)
