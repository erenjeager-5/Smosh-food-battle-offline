"""Colour themes for Space & Time mod levels: hue/saturation/value remaps applied to level textures."""
import numpy as np
from PIL import Image


def rgb_to_hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx = a.max(-1); mn = a.min(-1); d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rr = m & (mx == r); gg = m & (mx == g) & ~rr; bb = m & ~rr & ~gg
    h[rr] = ((g - b)[rr] / d[rr]) % 6
    h[gg] = (b - r)[gg] / d[gg] + 2
    h[bb] = (r - g)[bb] / d[bb] + 4
    h /= 6
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return h, s, mx


def hsv_to_rgb(h, s, v):
    i = np.floor(h * 6) % 6; f = h * 6 - np.floor(h * 6)
    p = v * (1 - s); q = v * (1 - f * s); t = v * (1 - (1 - f) * s)
    out = np.zeros(h.shape + (3,), np.float32)
    for k, (a, b, c) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        sel = i == k
        out[sel, 0] = a[sel]; out[sel, 1] = b[sel]; out[sel, 2] = c[sel]
    return out


def band(h, lo, hi):
    """1 inside the hue band [lo, hi] (wrapping), soft 0.04 edges."""
    if lo <= hi:
        d = np.minimum(h - lo, hi - h)
    else:
        d = np.maximum(np.minimum(h - lo, 1), np.minimum(hi - h, 1))
        d = np.where((h >= lo) | (h <= hi), np.maximum(np.where(h >= lo, h - lo, 1), 0), -1)
        d = np.minimum(d, np.where(h <= hi, hi - h, np.where(h >= lo, 1, -1)))
    return np.clip(d / 0.04 + 0.5, 0, 1)


def calm(rgb, knee=0.42, slope=0.40, lo=0.05, hi=0.88):
    """Softens colours that glare: saturation above `knee` is compressed, brightness squeezed into lo..hi."""
    h, s, v = rgb_to_hsv(np.clip(np.asarray(rgb, np.float32), 0, 1))
    s = np.where(s > knee, knee + (s - knee) * slope, s)
    return hsv_to_rgb(h, s, lo + v * (hi - lo))


def calm1(r, g, b, **k):
    return tuple(float(x) for x in calm(np.array([[[r, g, b]]], np.float32), **k)[0, 0])


# Each theme maps hue bands to a (target hue, saturation multiplier, value multiplier).
# Bands: green = grass/leaves, warm = dirt/wood/rock, blue = water/sky.
THEMES = {
    # Galactic Grub: violet moon dust, cold grey rock, glowing teal goo.
    "moon":    {"green": (0.76, 0.50, 0.85), "warm": (0.68, 0.30, 0.92), "blue": (0.47, 1.10, 1.05)},
    # Red planet: rusty dunes, dark maroon rock.
    "mars":    {"green": (0.03, 0.90, 0.95), "warm": (0.01, 0.75, 0.80), "blue": (0.55, 0.80, 1.00)},
    # Ice comet: pale cyan, white rock.
    "ice":     {"green": (0.52, 0.45, 1.10), "warm": (0.58, 0.18, 1.10), "blue": (0.55, 0.60, 1.10)},
    # Neon nebula: hot pink grass, indigo rock.
    "nebula":  {"green": (0.90, 0.95, 1.00), "warm": (0.72, 0.60, 0.80), "blue": (0.50, 1.00, 1.10)},
    # Stone Age: dusty khaki and grey.
    "stone":   {"green": (0.15, 0.45, 0.90), "warm": (0.08, 0.35, 0.85), "blue": (0.52, 0.70, 1.00)},
    # Egypt: sand everywhere, turquoise Nile.
    "egypt":   {"green": (0.12, 0.55, 1.10), "warm": (0.10, 0.60, 1.05), "blue": (0.48, 1.00, 1.05)},
    # Medieval: deep, darker greens and grey stone.
    "medieval": {"green": (0.30, 0.80, 0.70), "warm": (0.07, 0.40, 0.75), "blue": (0.60, 0.80, 0.85)},
    # Wild West: dry orange desert.
    "west":    {"green": (0.08, 0.70, 1.00), "warm": (0.05, 0.80, 0.95), "blue": (0.56, 0.60, 1.05)},
    # Future: chrome blue ground, magenta trim.
    "future":  {"green": (0.58, 0.70, 0.90), "warm": (0.83, 0.60, 0.85), "blue": (0.47, 1.20, 1.15)},
    # Time Rift finale: everything slightly psychedelic purple/orange.
    "rift":    {"green": (0.75, 0.85, 0.90), "warm": (0.06, 0.90, 1.00), "blue": (0.86, 1.00, 1.05)},
}

BANDS = {"green": (0.14, 0.45), "warm": (0.93, 0.14), "blue": (0.45, 0.75)}


def recolor(img, theme):
    t = THEMES[theme]
    a = np.asarray(img.convert("RGBA"), np.float32) / 255
    h, s, v = rgb_to_hsv(a[..., :3])
    nh, ns, nv = h.copy(), s.copy(), v.copy()
    for name, (lo, hi) in BANDS.items():
        if lo <= hi:
            w = np.clip(np.minimum(h - lo, hi - h) / 0.03 + 0.5, 0, 1)
        else:
            w = np.clip(np.maximum(np.minimum(h - lo, 0.5), np.minimum(hi - h, 0.5)) / 0.03 + 0.5, 0, 1)
        th, sm, vm = t[name]
        # keep a little of the original hue variation so textures don't go flat
        dh = ((h - (lo + ((hi - lo) % 1) / 2)) + 0.5) % 1 - 0.5
        target = (th + dh * 0.25) % 1
        nh = np.where(w > 0.5, target, nh)
        ns = ns * (1 - w) + np.clip(s * sm, 0, 1) * w
        nv = nv * (1 - w) + np.clip(v * vm, 0, 1) * w
    rgb = calm(hsv_to_rgb(nh, ns, nv))
    out = np.concatenate([rgb, a[..., 3:]], -1)
    return Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def tint(img, hue, sat=1.0, val=1.0, keep=0.2):
    """Recolour a character texture to one dominant hue (keeps darks/whites)."""
    a = np.asarray(img.convert("RGBA"), np.float32) / 255
    h, s, v = rgb_to_hsv(a[..., :3])
    dh = ((h - 0.0) + 0.5) % 1 - 0.5
    nh = (hue + dh * keep) % 1
    # grey/white areas (e.g. white frosting) get coloured in too, not just hue-shifted
    ns = np.clip(np.maximum(s * sat, 0.5 * min(sat, 1.0)), 0, 1)
    rgb = calm(hsv_to_rgb(nh, ns, np.clip(v * val, 0, 1)), knee=0.50, slope=0.45, hi=0.92)
    out = np.concatenate([rgb, a[..., 3:]], -1)
    return Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def theme_color(r, g, b, theme):
    """Theme a single colour (material tints) the same way as recolor()."""
    import colorsys
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    if s < 0.06:
        return r, g, b
    band = "green" if 0.14 <= h < 0.45 else "blue" if 0.45 <= h < 0.75 else "warm"
    center = {"green": 0.295, "blue": 0.6, "warm": 0.035}[band]
    th, sm, vm = THEMES[theme][band]
    dh = ((h - center) + 0.5) % 1 - 0.5
    return calm1(*colorsys.hsv_to_rgb((th + dh * 0.25) % 1, min(1, s * sm), min(1, v * vm)))
