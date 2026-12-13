"""Tileable stylized ground textures for LacViet/StylizedGround (T-090).

Original procedural work (no third-party data). Every texture wraps seamlessly: all noise is periodic and every
stroke/pebble is drawn with wrap-around. Colours are muted on purpose (owner feedback: ground was "xanh chói").

Outputs (Assets/_Project/Art/Textures/Ground/):
  Ground_Grass.png, Ground_Dirt.png, Ground_Rock.png, Ground_Path.png   512x512 RGB albedo
  Ground_Detail.png   512x512 RGBA, each channel mean ~0.5: R grass detail, G rock detail, B sand detail, A macro noise
  Ground_PathMask_M1.png   256x256 L, covers the 80 m M1/M2 arena (x,z in [-40, 40]); white = worn earth path
"""
from __future__ import annotations

import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures", "Ground")
SIZE = 512


def periodic_noise(size: int, cells: int, rng: np.random.Generator) -> np.ndarray:
    """Smooth value noise in [0,1] that tiles: lattice of cells x cells, cubic interpolation with wrap."""
    lattice = rng.random((cells, cells))
    coords = np.arange(size) * cells / size
    i0 = np.floor(coords).astype(int)
    f = coords - i0
    f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % cells
    i0 = i0 % cells
    a = lattice[np.ix_(i0, i0)]
    b = lattice[np.ix_(i0, i1)]
    c = lattice[np.ix_(i1, i0)]
    d = lattice[np.ix_(i1, i1)]
    fy = f[:, None]
    fx = f[None, :]
    top = a * (1 - fx) + b * fx
    bot = c * (1 - fx) + d * fx
    return top * (1 - fy) + bot * fy


def fbm(size: int, base_cells: int, octaves: int, rng: np.random.Generator, gain: float = 0.5) -> np.ndarray:
    total = np.zeros((size, size))
    amp, norm, cells = 1.0, 0.0, base_cells
    for _ in range(octaves):
        total += periodic_noise(size, cells, rng) * amp
        norm += amp
        amp *= gain
        cells *= 2
    return total / norm


def normalize(a: np.ndarray) -> np.ndarray:
    lo, hi = np.percentile(a, 1), np.percentile(a, 99)
    return np.clip((a - lo) / max(hi - lo, 1e-6), 0, 1)


def lerp_colors(t: np.ndarray, stops: list[tuple[float, tuple[int, int, int]]]) -> np.ndarray:
    out = np.zeros(t.shape + (3,))
    xs = [s[0] for s in stops]
    for ch in range(3):
        out[..., ch] = np.interp(t, xs, [s[1][ch] for s in stops])
    return out


def wrap_draw(img: Image.Image, draw_fn) -> None:
    """Calls draw_fn(draw, ox, oy) for the 9 tile offsets so shapes crossing an edge wrap around."""
    d = ImageDraw.Draw(img, "RGBA")
    w, h = img.size
    for ox in (-w, 0, w):
        for oy in (-h, 0, h):
            draw_fn(d, ox, oy)


def to_img(a: np.ndarray) -> Image.Image:
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def grass(rng: np.random.Generator) -> Image.Image:
    n = normalize(fbm(SIZE, 4, 5, rng))
    base = lerp_colors(n, [(0.0, (74, 92, 44)), (0.45, (98, 116, 56)), (0.8, (122, 132, 66)), (1.0, (140, 140, 76))])
    img = to_img(base).convert("RGBA")
    # Blade strokes: short, mostly upright marks in lighter and darker tones (stylized, not photographic).
    strokes = []
    for _ in range(5200):
        x, y = rng.random() * SIZE, rng.random() * SIZE
        ang = -math.pi / 2 + rng.normal(0, 0.45)
        ln = 3 + rng.random() * 7
        tone = rng.random()
        if tone < 0.5:
            col = (58, 76, 36, 120)
        elif tone < 0.85:
            col = (132, 146, 74, 110)
        else:
            col = (160, 150, 88, 120)  # dry straw blades
        strokes.append((x, y, ang, ln, col))

    def draw(d, ox, oy):
        for x, y, ang, ln, col in strokes:
            d.line([(x + ox, y + oy), (x + ox + math.cos(ang) * ln, y + oy + math.sin(ang) * ln)], fill=col, width=1)

    wrap_draw(img, draw)
    return img.convert("RGB").filter(ImageFilter.SMOOTH)


def dirt(rng: np.random.Generator) -> Image.Image:
    n = normalize(fbm(SIZE, 6, 5, rng, 0.55))
    base = lerp_colors(n, [(0.0, (96, 72, 48)), (0.5, (124, 96, 64)), (1.0, (150, 120, 84))])
    img = to_img(base).convert("RGBA")
    pebbles = [(rng.random() * SIZE, rng.random() * SIZE, 1.5 + rng.random() * 3.5, rng.random()) for _ in range(420)]

    def draw(d, ox, oy):
        for x, y, r, t in pebbles:
            shade = int(150 + t * 50)
            d.ellipse([x + ox - r, y + oy - r * 0.75 + 1, x + ox + r, y + oy + r * 0.75 + 1], fill=(60, 44, 30, 90))
            d.ellipse([x + ox - r, y + oy - r * 0.75, x + ox + r, y + oy + r * 0.75], fill=(shade, shade - 18, shade - 40, 200))

    wrap_draw(img, draw)
    return img.convert("RGB").filter(ImageFilter.SMOOTH)


def path(rng: np.random.Generator) -> Image.Image:
    n = normalize(fbm(SIZE, 8, 4, rng, 0.5))
    base = lerp_colors(n, [(0.0, (138, 112, 78)), (0.5, (160, 134, 96)), (1.0, (178, 154, 114))])
    img = to_img(base).convert("RGBA")
    grit = [(rng.random() * SIZE, rng.random() * SIZE, 0.8 + rng.random() * 1.6, rng.random()) for _ in range(1600)]

    def draw(d, ox, oy):
        for x, y, r, t in grit:
            c = (110, 88, 60, 120) if t < 0.5 else (196, 176, 136, 120)
            d.ellipse([x + ox - r, y + oy - r, x + ox + r, y + oy + r], fill=c)

    wrap_draw(img, draw)
    return img.convert("RGB").filter(ImageFilter.SMOOTH)


def voronoi_edges(size: int, count: int, rng: np.random.Generator) -> np.ndarray:
    pts = rng.random((count, 2)) * size
    ys, xs = np.mgrid[0:size, 0:size]
    best = np.full((size, size), 1e9)
    second = np.full((size, size), 1e9)
    for px, py in pts:
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                d = np.hypot(xs - (px + ox), ys - (py + oy))
                second = np.where(d < best, best, np.minimum(second, d))
                best = np.minimum(best, d)
    return second - best  # small near cell borders


def rock(rng: np.random.Generator) -> Image.Image:
    n = normalize(fbm(SIZE, 4, 5, rng, 0.55))
    edges = voronoi_edges(SIZE, 26, rng)
    crack = np.clip(1 - edges / 5.0, 0, 1)
    base = lerp_colors(n, [(0.0, (92, 92, 92)), (0.5, (120, 118, 112)), (1.0, (150, 146, 136))])
    # Low-poly facets: each Voronoi cell gets a flat brightness offset.
    facet = normalize(periodic_noise(SIZE, 16, rng)) * 22 - 11
    base += facet[..., None]
    base *= (1 - crack * 0.45)[..., None]
    # cool tint in the shadows (Hạ Long limestone reads blue-grey)
    base[..., 2] += (1 - n) * 4
    return to_img(base).filter(ImageFilter.SMOOTH)


def detail(rng: np.random.Generator) -> Image.Image:
    def centered(a, contrast):
        a = normalize(a)
        return np.clip(0.5 + (a - 0.5) * contrast, 0, 1)

    g_img = np.asarray(grass(rng).convert("L"), dtype=float)
    r_img = np.asarray(rock(rng).convert("L"), dtype=float)
    s_img = np.asarray(path(rng).convert("L"), dtype=float)
    macro = fbm(SIZE, 2, 4, rng, 0.6)
    chans = [centered(g_img, 0.9), centered(r_img, 0.95), centered(s_img, 0.7), normalize(macro)]
    arr = np.stack([c * 255 for c in chans], axis=-1)
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def path_mask_m1(rng: np.random.Generator) -> Image.Image:
    """Worn earth paths in the 80 m arena: spawn hub, trails to the bots, the village and the gate."""
    res = 256
    scale = res / 80.0

    def px(x, z):  # world (x, z) -> image (u, v); image v grows downward, world z upward
        return ((x + 40) * scale, (40 - z) * scale)

    img = Image.new("L", (res, res), 0)
    d = ImageDraw.Draw(img)
    trails = [
        [(0, -4), (-8, -5), (-17, -7), (-25, -6)],      # to Bot_De
        [(0, -4), (9, -6), (17, -9), (25, -8)],         # to Bot_Thuong
        [(0, -4), (3, 4), (2, 14), (-1, 22), (0, 26)],  # to Bot_Kho
        [(-25, -6), (-28, 6), (-27, 18), (-31, 28)],    # to nhà ba gian
        [(25, -8), (28, 6), (27, 18), (30, 28)],        # to đình
        [(-25, -6), (-28, -20), (-31, -32)],            # to cổng làng
        [(0, -4), (-2, -14), (-4, -24), (2, -30)],      # to the camera corner
    ]
    for t in trails:
        pts = []
        for (x0, z0), (x1, z1) in zip(t, t[1:]):
            for k in range(12):
                s = k / 12
                wob = math.sin((x0 + z0 + k) * 1.7) * 0.6
                pts.append(px(x0 + (x1 - x0) * s + wob, z0 + (z1 - z0) * s))
        pts.append(px(*t[-1]))
        d.line(pts, fill=255, width=int(2.6 * scale), joint="curve")
    for x, z, r in [(0, -4, 5.5), (-28, 30, 6), (29, 30, 6), (-24, 27, 3.5)]:
        u, v = px(x, z)
        d.ellipse([u - r * scale, v - r * scale, u + r * scale, v + r * scale], fill=255)
    img = img.filter(ImageFilter.GaussianBlur(2.2))
    # ragged edges
    noise = (normalize(periodic_noise(res, 32, rng)) * 90).astype(np.uint8)
    arr = np.clip(np.asarray(img, dtype=int) * 1.25 - noise, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, "L").filter(ImageFilter.GaussianBlur(1.0))


def main() -> int:
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(9090)
    outputs = {
        "Ground_Grass.png": grass(rng),
        "Ground_Dirt.png": dirt(rng),
        "Ground_Path.png": path(rng),
        "Ground_Rock.png": rock(rng),
        "Ground_Detail.png": detail(rng),
        "Ground_PathMask_M1.png": path_mask_m1(rng),
    }
    for name, img in outputs.items():
        img.save(os.path.join(OUT, name), optimize=True)
        print("wrote", name, img.size, img.mode)
    return 0


if __name__ == "__main__":
    sys.exit(main())
