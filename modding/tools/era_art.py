"""Tileable ground textures and backdrops for the Donut Time Warp eras (all generated here, nothing copied).

Writes Era/G_<era>_<1..3>.png (ground: base, patches, rim/paths) and Era/Sky_<era>.png.
usage: python era_art.py [out dir]
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from themes import calm  # noqa: E402

PORT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(PORT, "ripped", "ExportedProject", "Assets", "Mods", "SpaceTime", "Era")
os.makedirs(OUT, exist_ok=True)
N = 512


def noise(n=N, base=4, octaves=5, seed=0, fall=0.5):
    """Wrapping fractal noise, 0..1."""
    r = np.random.default_rng(seed)
    acc = np.zeros((n, n), np.float32)
    for o in range(octaves):
        s = base * 2 ** o
        if s > n:
            break
        small = np.tile(r.random((s, s)).astype(np.float32), (3, 3))
        img = Image.fromarray(small, "F").resize((n * 3, n * 3), Image.BICUBIC)
        acc += np.asarray(img)[n:2 * n, n:2 * n] * fall ** o
    acc -= acc.min()
    return acc / acc.max()


def cells(count, seed=0, n=N, jitter=1.0, rows=None):
    """Wrapping Voronoi: (edge distance, cell id, distance to centre), all per pixel."""
    r = np.random.default_rng(seed)
    if rows:
        g = np.stack(np.meshgrid(np.arange(rows), np.arange(rows)), -1).reshape(-1, 2).astype(np.float32)
        g[:, 0] += (g[:, 1] % 2) * 0.5
        pts = ((g + 0.5 + (r.random(g.shape) - 0.5) * jitter * 0.8) / rows * n) % n
    else:
        pts = r.random((count, 2)) * n
    yy, xx = np.mgrid[:n, :n].astype(np.float32)
    d1 = np.full((n, n), 1e9, np.float32); d2 = d1.copy(); idx = np.zeros((n, n), np.int32)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(xx - px); dx = np.minimum(dx, n - dx)
        dy = np.abs(yy - py); dy = np.minimum(dy, n - dy)
        d = np.sqrt(dx * dx + dy * dy)
        near = d < d1
        d2 = np.where(near, d1, np.minimum(d2, d)); idx = np.where(near, i, idx); d1 = np.where(near, d, d1)
    return d2 - d1, idx, d1


def C(*rgb):
    return np.array(rgb, np.float32)


def mix(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def flat(c, n=N):
    return np.ones((n, n, 1), np.float32) * C(*c)


def shade(img, v, k=0.35):
    return img * (1 - k / 2 + k * v)[..., None]


def save(img, name):
    img = calm(np.clip(img, 0, 1), lo=0.10, hi=0.80) if name.startswith("G_") else calm(np.clip(img, 0, 1), lo=0.10, hi=0.66)
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))


def stones(colour, grout, count, seed, gap=5, var=0.22, rows=None, bevel=14):
    e, i, d = cells(count, seed, rows=rows)
    tone = np.random.default_rng(seed).random(4096)[i]
    img = flat(colour) * (1 - var / 2 + var * tone)[..., None]
    img = img * (0.8 + 0.28 * np.clip(e / bevel, 0, 1))[..., None]
    img = shade(img, noise(seed=seed + 1, base=16, octaves=4), 0.22)
    return mix(img, flat(grout), 1 - np.clip((e - gap * 0.5) / (gap * 0.5), 0, 1)), e


def draw(base, fn):
    """Draw with PIL on a 3x3 tiling so shapes wrap, then crop the middle."""
    im = Image.new("RGBA", (N * 3, N * 3), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for ox in range(3):
        for oy in range(3):
            fn(d, ox * N, oy * N)
    a = np.asarray(im.crop((N, N, 2 * N, 2 * N)).filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255
    return base * (1 - a[..., 3:]) + a[..., :3] * a[..., 3:]


def rgba(r, g, b, a=1.0):
    return tuple(int(v * 255) for v in (r, g, b, a))


yy, xx = np.mgrid[:N, :N].astype(np.float32) / N
TAU = np.pi * 2

# ---------------------------------------------------------------- Stone Age: cracked clay, moss, lava rock
e, i, d = cells(46, 1)
clay = shade(flat((0.74, 0.52, 0.34)), noise(seed=2), 0.45)
clay = mix(clay, flat((0.36, 0.22, 0.15)), 1 - np.clip(e / 5, 0, 1))
save(clay, "G_stone_1")
moss = mix(flat((0.40, 0.50, 0.22)), flat((0.58, 0.62, 0.28)), noise(seed=3, base=8))
rng = np.random.default_rng(4)
prints = [(rng.integers(N), rng.integers(N), rng.integers(0, 360)) for _ in range(5)]


def paw(d, ox, oy):
    for x, y, a in prints:
        c, s = np.cos(np.radians(a)), np.sin(np.radians(a))
        for px, py, r in ((0, 0, 24), (-20, -32, 9), (0, -38, 10), (20, -32, 9)):
            qx, qy = x + ox + px * c - py * s, y + oy + px * s + py * c
            d.ellipse((qx - r, qy - r, qx + r, qy + r), fill=rgba(0.28, 0.33, 0.14, 0.75))


save(draw(moss, paw), "G_stone_2")
rock, e = stones((0.34, 0.29, 0.29), (1.0, 0.45, 0.10), 40, 5, gap=7)
rock += np.exp(-np.maximum(e - 3, 0) / 7)[..., None] * C(0.45, 0.14, 0.0)
save(rock, "G_stone_3")

# ---------------------------------------------------------------- Egypt: rippled sand, glyph tiles, limestone
w = noise(seed=11)
rip = 0.5 + 0.5 * np.sin((yy * 14 + w * 1.6 + 0.4 * np.sin(xx * TAU)) * TAU)
save(shade(mix(flat((0.88, 0.69, 0.40)), flat((0.98, 0.84, 0.55)), rip), noise(seed=12, base=32), 0.12), "G_egypt_1")
tile = shade(flat((0.85, 0.67, 0.42)), noise(seed=13, base=8), 0.25)
g = np.minimum((xx * 4) % 1, 1 - (xx * 4) % 1), np.minimum((yy * 4) % 1, 1 - (yy * 4) % 1)
tile = mix(tile, flat((0.50, 0.35, 0.20)), 1 - np.clip(np.minimum(*g) / 0.035, 0, 1))
rng = np.random.default_rng(14)
glyphs = [(a, b, rng.integers(0, 6)) for a in range(4) for b in range(4)]


def glyph(d, ox, oy):
    for a, b, k in glyphs:
        x, y, c = ox + a * 128 + 64, oy + b * 128 + 64, (rgba(0.16, 0.42, 0.55) if (a + b) % 3 == 0 else rgba(0.55, 0.28, 0.14))
        if k == 0:    # eye
            d.ellipse((x - 34, y - 16, x + 34, y + 16), outline=c, width=6); d.ellipse((x - 10, y - 10, x + 10, y + 10), fill=c)
            d.line((x, y + 16, x - 8, y + 38), fill=c, width=6)
        elif k == 1:  # ankh
            d.ellipse((x - 13, y - 40, x + 13, y - 8), outline=c, width=7); d.line((x, y - 8, x, y + 38), fill=c, width=8)
            d.line((x - 24, y + 4, x + 24, y + 4), fill=c, width=8)
        elif k == 2:  # donut
            d.ellipse((x - 30, y - 30, x + 30, y + 30), outline=c, width=17)
        elif k == 3:  # water
            for r in (-18, 0, 18):
                d.line([(x - 36 + t * 12, y + r + (6 if t % 2 else -6)) for t in range(7)], fill=c, width=6)
        elif k == 4:  # pyramid
            d.polygon((x, y - 32, x - 36, y + 28, x + 36, y + 28), outline=c); d.line((x - 36, y + 28, x, y - 32, x + 36, y + 28, x - 36, y + 28), fill=c, width=6)


save(draw(tile, glyph), "G_egypt_2")


def bricks(colour, grout, rows, cols, seed, gap=0.06, var=0.25):
    r = np.floor(yy * rows); u = (xx * cols + (r % 2) * 0.5) % cols; c = np.floor(u)
    tone = np.random.default_rng(seed).random((rows, cols))[r.astype(int) % rows, c.astype(int) % cols]
    fx, fy = u - c, yy * rows - r
    ed = np.minimum(np.minimum(fx, 1 - fx) * rows / cols * 1.0, np.minimum(fy, 1 - fy))
    img = shade(flat(colour) * (1 - var / 2 + var * tone)[..., None], noise(seed=seed, base=16), 0.22)
    img = img * (0.86 + 0.2 * np.clip(ed / 0.2, 0, 1))[..., None]
    return mix(img, flat(grout), 1 - np.clip((ed - gap * 0.4) / (gap * 0.6), 0, 1))


save(bricks((0.93, 0.82, 0.62), (0.62, 0.48, 0.30), 6, 4, 15), "G_egypt_3")

# ---------------------------------------------------------------- Medieval: cobbles, meadow, castle bricks
save(stones((0.52, 0.54, 0.60), (0.25, 0.27, 0.27), 0, 21, gap=8, rows=10, var=0.35)[0], "G_medieval_1")
grass = mix(flat((0.20, 0.42, 0.18)), flat((0.36, 0.58, 0.24)), noise(seed=22, base=8))
rng = np.random.default_rng(23)
tufts = [(rng.integers(N), rng.integers(N), rng.random()) for _ in range(150)]


def tuft(d, ox, oy):
    for x, y, k in tufts:
        if k > 0.86:
            c = rgba(*((1, 0.9, 0.35) if k > 0.93 else (0.95, 0.95, 1)))
            for dx, dy in ((-5, 0), (5, 0), (0, -5), (0, 5)):
                d.ellipse((x + ox + dx - 4, y + oy + dy - 4, x + ox + dx + 4, y + oy + dy + 4), fill=c)
        else:
            for a in (-9, 0, 9):
                d.line((x + ox, y + oy, x + ox + a, y + oy - 15), fill=rgba(0.45, 0.68, 0.28, 0.8), width=3)


save(draw(grass, tuft), "G_medieval_2")
save(bricks((0.60, 0.58, 0.56), (0.30, 0.30, 0.32), 8, 4, 24, var=0.35), "G_medieval_3")

# ---------------------------------------------------------------- Wild West: dusty street, boardwalk, red strata
dust = mix(flat((0.80, 0.56, 0.34)), flat((0.92, 0.72, 0.48)), noise(seed=31, base=6))
for tx in (0.22, 0.40, 0.72, 0.90):
    off = np.abs(xx - tx - 0.015 * np.sin(yy * TAU * 2))
    dust = mix(dust, flat((0.62, 0.40, 0.24)), (1 - np.clip(off / 0.022, 0, 1)) * 0.65)
save(dust, "G_west_1")
r = np.floor(yy * 8); u = (xx * 2 + r * 0.37) % 2
tone = np.random.default_rng(32).random((8, 2))[r.astype(int), np.floor(u).astype(int)]
grain = 0.5 + 0.5 * np.sin((yy * 60 + noise(seed=33, base=4) * 6) * TAU * 0.6)
plank = shade(flat((0.60, 0.38, 0.22)) * (0.8 + 0.4 * tone)[..., None], grain, 0.22)
fy = yy * 8 - r; fu = u - np.floor(u)
plank = mix(plank, flat((0.22, 0.12, 0.07)), 1 - np.clip(np.minimum(np.minimum(fy, 1 - fy) / 0.07, np.minimum(fu, 1 - fu) / 0.012), 0, 1))
nail = np.hypot((np.minimum(fu, 1 - fu) - 0.05) * 256, (np.abs(fy - 0.5) - 0.25) * 64) < 5
save(np.where(nail[..., None], C(0.25, 0.2, 0.2), plank), "G_west_2")
band = np.sin((yy * 6 + noise(seed=34) * 0.8) * TAU) * 0.5 + 0.5
save(shade(mix(flat((0.62, 0.27, 0.16)), flat((0.88, 0.50, 0.28)), band), noise(seed=35, base=16), 0.3), "G_west_3")

# ---------------------------------------------------------------- Future: neon grid panels, circuits, hazard plates
steel = shade(flat((0.16, 0.20, 0.32)), noise(seed=41, base=8), 0.2)
gx, gy = (xx * 4) % 1, (yy * 4) % 1
ed = np.minimum(np.minimum(gx, 1 - gx), np.minimum(gy, 1 - gy))
steel = steel * (0.85 + 0.35 * np.clip(ed / 0.12, 0, 1))[..., None]
steel += np.exp(-ed / 0.03)[..., None] * C(0.04, 0.36, 0.44)
save(steel, "G_future_1")
board = flat((0.10, 0.09, 0.22))
rng = np.random.default_rng(42)
traces = []
for _ in range(34):
    x, y = rng.integers(0, 16, 2) * 32; p = [(x, y)]
    for _ in range(4):
        dx, dy = [(1, 0), (0, 1), (1, 1), (-1, 1)][rng.integers(4)]; k = rng.integers(1, 4) * 32
        x, y = x + dx * k, y + dy * k; p.append((x, y))
    traces.append((p, rng.random() < 0.5))


def circuit(d, ox, oy):
    for p, pink in traces:
        c = rgba(0.55, 0.30, 0.52) if pink else rgba(0.24, 0.52, 0.62)
        q = [(x + ox, y + oy) for x, y in p]
        d.line(q, fill=c, width=5)
        for x, y in (q[0], q[-1]):
            d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=c)


save(draw(board, circuit), "G_future_2")
white = shade(flat((0.50, 0.56, 0.66)), noise(seed=43, base=8), 0.12)
hz = np.minimum((yy * 2) % 1, 1 - (yy * 2) % 1) < 0.10
stripe = ((xx * 8 + yy * 8) % 1) < 0.5
white = np.where(hz[..., None], np.where(stripe[..., None], C(0.70, 0.58, 0.26), C(0.22, 0.23, 0.28)), white)
save(white, "G_future_3")

# ---------------------------------------------------------------- Time Rift: starry slabs, clock faces, brass gears
slab, e = stones((0.30, 0.18, 0.46), (0.50, 0.32, 0.66), 26, 51, gap=6, var=0.4)
slab += np.exp(-np.maximum(e - 3, 0) / 10)[..., None] * C(0.14, 0.07, 0.20)
save(slab, "G_rift_1")
void = mix(flat((0.14, 0.08, 0.26)), flat((0.36, 0.16, 0.50)), noise(seed=52))


def clock(d, ox, oy):
    for x, y, r, h in ((140, 150, 105, 35), (390, 380, 90, 200), (410, 110, 55, 110), (110, 410, 60, 290)):
        x += ox; y += oy; c = rgba(0.98, 0.82, 0.40)
        d.ellipse((x - r, y - r, x + r, y + r), fill=rgba(0.20, 0.12, 0.34), outline=c, width=8)
        for t in range(12):
            a = t * TAU / 12
            d.line((x + np.cos(a) * r * 0.74, y + np.sin(a) * r * 0.74, x + np.cos(a) * r * 0.88, y + np.sin(a) * r * 0.88), fill=c, width=5)
        for a, l, wd in ((np.radians(h), 0.65, 6), (np.radians(h * 1.7 + 80), 0.42, 9)):
            d.line((x, y, x + np.cos(a) * r * l, y + np.sin(a) * r * l), fill=c, width=wd)


save(draw(void, clock), "G_rift_2")
brass = shade(flat((0.62, 0.44, 0.20)), noise(seed=53, base=8), 0.3)


def gear(d, ox, oy):
    for x, y, r, n in ((130, 130, 92, 12), (330, 260, 96, 12), (120, 385, 80, 10), (420, 450, 62, 9), (400, 70, 66, 9)):
        x += ox; y += oy; c = rgba(0.88, 0.68, 0.32)
        for t in range(n):
            a = t * TAU / n
            d.line((x, y, x + np.cos(a) * r * 1.18, y + np.sin(a) * r * 1.18), fill=c, width=int(r * 0.28))
        d.ellipse((x - r, y - r, x + r, y + r), fill=c); d.ellipse((x - r * 0.62, y - r * 0.62, x + r * 0.62, y + r * 0.62), fill=rgba(0.42, 0.28, 0.12))
        d.ellipse((x - r * 0.28, y - r * 0.28, x + r * 0.28, y + r * 0.28), fill=c)


save(draw(brass, gear), "G_rift_3")

# ---------------------------------------------------------------- backdrops (seen far below the islands; kept darker than the ground)
e, i, d = cells(30, 61)
lava = mix(flat((0.80, 0.42, 0.16)), flat((0.20, 0.13, 0.12)), np.clip((e - 4) / 16, 0, 1))
save(shade(lava, noise(seed=62), 0.5) * 0.85, "Sky_stone")
w = noise(seed=63, base=3)
dune = 0.5 + 0.5 * np.sin((yy * 3 + w * 1.2) * TAU)
save(mix(flat((0.50, 0.30, 0.15)), flat((0.82, 0.58, 0.30)), dune) * 0.8, "Sky_egypt")
e, i, d = cells(40, 64)
save(mix(flat((0.40, 0.66, 0.78)), flat((0.08, 0.26, 0.42)), np.clip(e / 16, 0, 1)) * 0.75, "Sky_medieval")
band = np.sin((yy * 5 + noise(seed=65, base=3) * 1.4) * TAU) * 0.5 + 0.5
save(mix(flat((0.36, 0.13, 0.10)), flat((0.78, 0.38, 0.20)), band) * 0.75, "Sky_west")
city = flat((0.08, 0.09, 0.17)); rng = np.random.default_rng(66)
for _ in range(120):
    x, y = rng.integers(0, 30, 2) * 16 + 18; a, b = rng.integers(10, 40, 2)
    col = [C(0.10, 0.30, 0.42), C(0.32, 0.14, 0.34), C(0.10, 0.12, 0.28)][rng.integers(3)]
    city[y:y + b, x:x + a] = col * 0.35; city[y:y + b, x:x + 2] = col; city[y:y + 2, x:x + a] = col
for k in range(4):
    city[k * 128:k * 128 + 4] = C(0.14, 0.36, 0.46); city[:, k * 128:k * 128 + 4] = C(0.36, 0.18, 0.38)
save(city * 0.9, "Sky_future")
swirl = noise(seed=67, base=3); s2 = noise(seed=68, base=5)
sky = mix(flat((0.07, 0.03, 0.18)), flat((0.55, 0.18, 0.62)), swirl ** 2) + (s2 ** 5)[..., None] * C(0.4, 0.3, 0.15)
pts = np.random.default_rng(69).integers(0, N, (260, 2)); sky[pts[:, 0], pts[:, 1]] = C(1, 0.95, 0.8)
save(sky * 0.85, "Sky_rift")
print("era art ->", OUT)
