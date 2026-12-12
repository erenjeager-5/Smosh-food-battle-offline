"""Procedural space art for the mod: a starfield, three planets and a planet ring (all original)."""
import os
import sys
import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from themes import calm  # noqa: E402

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def noise(n, octaves=5, seed=0):
    r = np.random.default_rng(seed)
    acc = np.zeros((n, n), np.float32)
    for o in range(octaves):
        s = 4 * 2 ** o
        small = r.random((s, s)).astype(np.float32)
        img = Image.fromarray((small * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        acc += np.asarray(img, np.float32) / 255 / 2 ** o
    acc -= acc.min(); acc /= acc.max()
    return acc


def save(a, name, mode="RGB"):
    a = np.clip(a, 0, 1)
    a = np.concatenate([calm(a[..., :3], lo=0.12, hi=0.74), a[..., 3:]], -1)
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), mode).save(os.path.join(OUT, name))


# Starfield with soft purple/teal nebula
N = 1024
n1, n2 = noise(N, seed=1), noise(N, seed=2)
sky = np.zeros((N, N, 3), np.float32)
sky += np.array([0.07, 0.07, 0.14])
sky += (n1[..., None] ** 3) * np.array([0.20, 0.10, 0.26])
sky += (n2[..., None] ** 4) * np.array([0.05, 0.18, 0.22])
img = Image.fromarray((np.clip(sky, 0, 1) * 255).astype(np.uint8))
px = np.asarray(img).copy()
for _ in range(2600):
    x, y = rng.integers(0, N, 2)
    b = rng.random() ** 3
    c = np.array([1, 1, 1]) * (0.5 + 0.5 * b)
    tintc = rng.choice([[1, 1, 1], [1, .9, .7], [.7, .85, 1]])
    px[y, x] = np.clip(c * tintc * 190, 0, 255)
    if b > 0.6:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            px[(y + dy) % N, (x + dx) % N] = np.clip(c * tintc * 110, 0, 255)
Image.fromarray(px).save(os.path.join(OUT, "ST_Stars.png"))

# Planets (equirectangular-ish maps for a UV sphere)
W, H = 512, 256
v = np.linspace(0, 1, H)[:, None] * np.ones((1, W))
nz = np.asarray(Image.fromarray((noise(512, seed=3) * 255).astype(np.uint8)).resize((W, H)), np.float32) / 255

# 1: pastel gas giant with bands
bands = 0.5 + 0.5 * np.sin(v * 40 + nz * 6)
gas = np.stack([0.95 - 0.25 * bands, 0.65 + 0.15 * bands, 0.45 + 0.35 * bands], -1)
save(gas, "ST_Planet_Gas.png")

# 2: red cratered planet
red = np.stack([0.75 + 0.2 * nz, 0.30 + 0.15 * nz, 0.20 + 0.1 * nz], -1)
for _ in range(60):
    cx, cy, r = rng.integers(0, W), rng.integers(20, H - 20), rng.integers(4, 18)
    yy, xx = np.ogrid[:H, :W]
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    red[d < r] *= 0.78
    red[(d >= r) & (d < r + 2)] *= 1.12
save(red, "ST_Planet_Red.png")

# 3: frosted donut planet - pink "icing" continents on a dough-coloured planet
dough = np.stack([0.86, 0.62, 0.36], -1) * np.ones((H, W, 3))
icing = (nz > 0.48)[..., None]
pink = np.stack([0.98, 0.55, 0.75], -1) * np.ones((H, W, 3))
planet = np.where(icing, pink, dough)
for _ in range(220):
    x, y = rng.integers(0, W), rng.integers(10, H - 10)
    if icing[y, x, 0]:
        col = rng.choice([[1, 1, .3], [.3, .8, 1], [1, 1, 1], [.5, 1, .5]])
        planet[y:y + 2, x:x + 5] = col
save(planet, "ST_Planet_Donut.png")

# Ring (alpha)
R = 512
yy, xx = np.ogrid[:R, :R]
d = np.sqrt((xx - R / 2) ** 2 + (yy - R / 2) ** 2) / (R / 2)
ring = np.zeros((R, R, 4), np.float32)
mask = (d > 0.62) & (d < 0.98)
stripes = 0.6 + 0.4 * np.sin(d * 90)
ring[..., 0] = 0.95; ring[..., 1] = 0.85; ring[..., 2] = 0.65
ring[..., 3] = np.where(mask, stripes * 0.85, 0)
save(ring, "ST_Ring.png", "RGBA")
print("art ok")
