"""
Tiling surface textures for the browser game, made from scratch (no photos, no licences).

    python3 art/textures/make_textures.py web/public/tex

Everything is a height field first; slopes, shade and colour are derived from it, so light
and colour agree the way they do on real stone. All maps wrap: noise is filtered in the
frequency domain and stones are stamped across the edges.
    gravel.jpg / gravel_c.jpg   stones half sunk in dust: slope xy + cavity / colour
    sand.jpg                    wind-worked dust: slope xy + tone
    rock.jpg                    fractured, bedded stone: slope xy + tone
    hull.jpg                    panelled metal: slope xy + wear (dark = seams, streaks, grime)
"""
import os, sys
import numpy as np
from PIL import Image

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
N = 1024
F = np.fft.fftfreq(N) * N
FX, FY = np.meshgrid(F, F)
Y, X = np.mgrid[0:N, 0:N]


def noise(seed, beta=2.0, lo=1, hi=N, sx=1., sy=1.):
    """Periodic 1/f noise between two frequencies, stretched by sx, sy. Zero mean, unit deviation."""
    r = np.random.default_rng(seed); k = np.hypot(FX * sx, FY * sy); k[0, 0] = 1
    amp = np.where((k >= lo) & (k <= hi), k ** (-beta / 2 - .5), 0); amp[0, 0] = 0
    a = np.fft.ifft2(np.fft.fft2(r.normal(size=(N, N))) * amp).real
    return a / a.std()


def blur(h, s):
    return np.fft.ifft2(np.fft.fft2(h) * np.exp(-2 * (np.pi * s / N) ** 2 * (FX ** 2 + FY ** 2))).real


def slope(h, k):
    gx, gy = (np.roll(h, 1, 1) - np.roll(h, -1, 1)) * k, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * k
    q = np.sqrt(gx ** 2 + gy ** 2 + 1); return gx / q, gy / q


def cavity(h, sizes, k):
    return np.clip(1 + sum((h - blur(h, s)) * k / s ** .5 for s in sizes), 0, 1.6)


def norm(a, lo=2, hi=98):
    p, q = np.percentile(a, [lo, hi]); return np.clip((a - p) / (q - p), 0, 1)


def save(name, *ch, q=88):
    Image.fromarray(np.clip(np.stack(ch, -1) * 255 + .5, 0, 255).astype("u1")).save(os.path.join(OUT, name), quality=q, subsampling=0, optimize=True)
    print(name, os.path.getsize(os.path.join(OUT, name)) // 1024, "KB")


def stones(h, tone, seed, count, rmin, rmax, bury):
    """Stamps broken stones, small ones first so big ones sit on top."""
    r = np.random.default_rng(seed)
    rad = np.sort(np.minimum(rmin / (1 - r.random(count)) ** .62, rmax))
    for R in rad:
        cx, cy = r.random(2) * N; m = int(R * 1.5) + 2
        yy, xx = np.mgrid[-m:m + 1, -m:m + 1]; a = r.random() * 6.283; e = r.uniform(.62, 1)
        u, v = (xx * np.cos(a) + yy * np.sin(a)) / R, (-xx * np.sin(a) + yy * np.cos(a)) / (R * e)
        top = np.full(u.shape, r.uniform(.42, .7))
        for _ in range(9):                                   # facets
            b = r.random() * 6.283; s = r.uniform(.5, 2.2); top = np.minimum(top, (r.uniform(.72, 1.05) - (u * np.cos(b) + v * np.sin(b))) * s)
        iy, ix = (yy + int(cy)) % N, (xx + int(cx)) % N
        z = h[int(cy) % N, int(cx) % N] * .6 + (top - bury * r.uniform(.4, 1.3)) * R; cur = h[iy, ix]; on = (z > cur) & (top > 0)
        cur[on] = z[on]; h[iy, ix] = cur; t = tone[iy, ix]; t[on] = r.uniform(.0, 1); tone[iy, ix] = t


# ---- gravel: a lag of stones with dust drifted between them
base = noise(1, 2.4, 2, 60) * 3.2 + noise(2, 1.2, 40, 400) * .5
h, tone = base.copy(), np.full((N, N), -1.)
stones(h, tone, 3, 5200, 2.2, 13, .22); stones(h, tone, 4, 230, 9, 58, .3)
is_stone = tone >= 0
h += np.where(is_stone, noise(5, 1.6, 30, 500) * .55 + noise(51, 1.9, 8, 60) * .5, noise(6, .9, 120, 512) * .42)
nx, ny = slope(h, .34); cav = cavity(h, (4, 14, 40), .13)
save("gravel.jpg", nx * .5 + .5, ny * .5 + .5, cav * .62)
dust = np.array([.66, .47, .33]) + (norm(noise(7, 2, 2, 40))[..., None] - .5) * np.array([.13, .1, .075])
grey, red = np.array([.40, .335, .29]), np.array([.55, .38, .28])
st = grey + (red - grey) * np.clip(tone, 0, 1)[..., None]; st *= (.74 + .5 * ((tone * 7.3) % 1))[..., None]
settled = np.clip(norm(noise(8, 1.7, 6, 200)) * 1.5 - .62, 0, 1)[..., None] * .75       # dust lying on top of stones
c = np.where(is_stone[..., None], st * (1 - settled) + dust * settled, dust) * (.62 + .4 * cav)[..., None] * (1 + noise(9, .6, 100, 512) * .05)[..., None]
save("gravel_c.jpg", c[..., 0], c[..., 1], c[..., 2])

# ---- sand: soft ripples, crust, a few grains
warp = noise(11, 2.6, 1, 12) * 17; rip = np.sin((Y + warp + noise(12, 2.2, 3, 30) * 4) / N * 2 * np.pi * 26); rip = np.where(rip > 0, np.abs(rip) ** 1.4, rip * .45)
patch = norm(noise(13, 2.4, 1, 8)); h = rip * 2.3 * patch + noise(14, 2.3, 3, 120) * 2.0 + noise(15, .7, 120, 512) * .34; tone = np.full((N, N), -1.); stones(h, tone, 16, 700, 1.4, 7, .3)
nx, ny = slope(h, .3); save("sand.jpg", nx * .5 + .5, ny * .5 + .5, np.clip(.5 + .16 * noise(17, 1.7, 2, 200) + .12 * (cavity(h, (5, 20), .2) - 1) * 2 - np.where(tone >= 0, .16, 0), 0, 1), q=86)

# ---- rock: bedding, fractures, pits
bed = noise(21, 2.2, 1, 200, 1.0, .22); wedge = np.abs(noise(22, 2.2, 2, 40)); crack = np.minimum(np.abs(noise(23, 2.5, 2, 90)), np.abs(noise(24, 2.4, 3, 120)) * 1.2)
h = bed * 7 + np.minimum(wedge, 1.2) * 9 - np.exp(-(crack / .02) ** 2) * 6 + noise(25, 1.9, 10, 512) * 2.6 - np.clip(noise(26, 1.2, 40, 260) - 1.5, 0, 2) * 4
nx, ny = slope(h, .17); save("rock.jpg", nx * .5 + .5, ny * .5 + .5, np.clip(norm(noise(27, 2, 2, 120) * .5 + bed * .6) * .5 + .18 + (cavity(h, (3, 10, 30), .06) - 1) * .75, 0, 1))

# ---- hull: panels of different sizes, seams, fasteners, dents, streaks
h = noise(31, 3, 1, 14) * .8 + noise(32, 2.4, 6, 40) * .1; seam = np.zeros((N, N)); lev = np.zeros((N, N)); rng = np.random.default_rng(33); dots = np.zeros((N, N))
def split(x, y, w, d, n):
    if n == 0 or (n < 3 and rng.random() < .22) or min(w, d) < 90:
        lev[y:y + d, x:x + w] = rng.normal() ; seam[y:y + 3, x:x + w] = 1; seam[y:y + d, x:x + 3] = 1
        if rng.random() < .75:
            for i in range(x + 14, x + w - 8, 26):
                for j in (y + 13, y + d - 11): dots[j - 2:j + 3, i - 2:i + 3] = 1
            for j in range(y + 39, y + d - 20, 26):
                for i in (x + 13, x + w - 11): dots[j - 2:j + 3, i - 2:i + 3] = 1
        if rng.random() < .3 and min(w, d) > 120: seam[y + d // 3:y + d // 3 + 26, x + w // 3:x + w // 3 + 2] = seam[y + d // 3:y + d // 3 + 26, x + w // 3 + 40:x + w // 3 + 42] = 1
        return
    f = rng.choice([.33, .5, .5, .62])
    if w > d: k = int(w * f); split(x, y, k, d, n - 1); split(x + k, y, w - k, d, n - 1)
    else: k = int(d * f); split(x, y, w, k, n - 1); split(x, y + k, w, d - k, n - 1)
split(0, 0, N, N, 5)
sm = blur(seam, 1.1); h += lev * .5 - sm * 5 + blur(dots, 1.2) * 1.8
nx, ny = slope(h, .42)
streak = np.clip(noise(34, 1.7, 3, 400, .8, 8) * .6 + noise(35, 2, 2, 60) * .4, -2, 2); run = blur(np.roll(seam, 26, 0), 13); scr = np.clip(noise(36, .8, 60, 512, 1, 6) - 2.2, 0, 1)
wear = .8 + lev * .035 - sm * .62 - blur(dots, 1) * .16 - np.clip(streak, 0, 2) * .15 - run * np.clip(streak + .6, 0, 2) * .5 + scr * .2 - np.clip(noise(37, 1.4, 20, 300) - 1.3, 0, 2) * .11
save("hull.jpg", nx * .5 + .5, ny * .5 + .5, np.clip(wear, 0, 1))
