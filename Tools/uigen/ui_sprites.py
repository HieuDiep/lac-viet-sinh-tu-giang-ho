"""In-house mobile UI sprites (T-091): metal-rimmed touch buttons, icons, joystick, HUD frames, FX.

Original procedural work, drawn at 4x and downsampled for clean anti-aliased edges. Style: dark translucent lacquer
fills, bronze/gold rims lit from the top-left, white icon glyphs with a soft dark shadow so they read on any background.

Output: Assets/_Project/Art/UI/Resources/LacVietUI/*.png (loaded at runtime with Resources.Load<Sprite>("LacVietUI/<name>")).
9-slice borders are applied by Art/Editor/UiSpriteImporter.cs (keep BORDERS below in sync with it).
"""
from __future__ import annotations

import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "UI", "Resources", "LacVietUI")
SS = 4  # supersampling factor

GOLD_HI = np.array([246, 222, 160])
GOLD_MID = np.array([196, 150, 78])
GOLD_LO = np.array([92, 60, 28])
LACQUER = np.array([140, 30, 22])

# name -> (left, bottom, right, top) border in output pixels; mirrored in UiSpriteImporter.cs
BORDERS = {
    "panel_dark": (28, 28, 28, 28),
    "panel_paper": (28, 28, 28, 28),
    "button_lacquer": (30, 30, 30, 30),
    "button_dark": (30, 30, 30, 30),
    "bar_frame": (20, 14, 20, 14),
    "bar_fill": (10, 8, 10, 8),
    "timer_frame": (60, 30, 60, 30),
    "fill_rounded": (30, 30, 30, 30),
    "rim_gold": (30, 30, 30, 30),
}


def canvas(size: int) -> Image.Image:
    return Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))


def finish(img: Image.Image, w: int, h: int | None = None) -> Image.Image:
    return img.resize((w, h or w), Image.LANCZOS)


def radial_coords(n: int):
    ys, xs = np.mgrid[0:n, 0:n].astype(float)
    c = (n - 1) / 2
    dx, dy = xs - c, ys - c
    return np.hypot(dx, dy) / c, np.arctan2(dy, dx)


def metal_shade(angle: np.ndarray, light_deg: float = -135) -> np.ndarray:
    """0..1 brightness for a bevel lit from the top-left (image y grows downward)."""
    return 0.5 + 0.5 * np.cos(angle - math.radians(light_deg))


def ramp(t: np.ndarray, lo, mid, hi) -> np.ndarray:
    t = t[..., None]
    a = lo + (mid - lo) * np.clip(t * 2, 0, 1)
    b = mid + (hi - mid) * np.clip(t * 2 - 1, 0, 1)
    return np.where(t < 0.5, a, b)


def ring_button(size: int, fill_rgb, fill_alpha: int, rim: float, accent=None) -> Image.Image:
    """Round button: dark translucent disc, bevelled gold rim, thin inner line, optional coloured inner glow."""
    n = size * SS
    r, ang = radial_coords(n)
    rgba = np.zeros((n, n, 4))
    outer, inner = 0.985, 0.985 - rim
    # fill: radial gradient, slightly lighter at the top
    disc = r <= inner
    lift = np.clip(0.18 - (np.sin(ang) * r) * 0.12, 0, 0.3)
    fill = np.array(fill_rgb, float)[None, None, :] * (0.85 + lift[..., None])
    if accent is not None:
        glow = np.clip((r - inner * 0.55) / (inner * 0.45), 0, 1) ** 2
        fill = fill * (1 - glow[..., None] * 0.6) + np.array(accent)[None, None, :] * glow[..., None] * 0.6
    rgba[disc, :3] = fill[disc]
    rgba[disc, 3] = fill_alpha
    # rim: bevel = outer half lit from the top-left, inner half from the bottom-right
    band = (r > inner) & (r <= outer)
    t = (r - inner) / max(outer - inner, 1e-6)
    shade = np.where(t > 0.5, metal_shade(ang), 1 - metal_shade(ang))
    shade = 0.25 + 0.75 * shade
    col = ramp(shade, GOLD_LO, GOLD_MID, GOLD_HI)
    rgba[band, :3] = col[band]
    rgba[band, 3] = 255
    # thin dark separator + thin inner highlight line
    sep = (r > inner - 0.012) & (r <= inner)
    rgba[sep, :3] = [30, 20, 12]
    rgba[sep, 3] = 220
    hl = (r > inner - 0.05) & (r <= inner - 0.035)
    rgba[hl, :3] = GOLD_MID
    rgba[hl, 3] = 110
    img = Image.fromarray(rgba.astype(np.uint8), "RGBA")
    return finish(img, size)


def disc(size: int, rgba) -> Image.Image:
    img = canvas(size)
    d = ImageDraw.Draw(img)
    m = size * SS * 0.015
    d.ellipse([m, m, size * SS - m, size * SS - m], fill=rgba)
    return finish(img, size)


def soft_glow(size: int, color, power: float = 2.0) -> Image.Image:
    n = size
    r, _ = radial_coords(n)
    a = np.clip(1 - r, 0, 1) ** power
    rgba = np.zeros((n, n, 4))
    rgba[..., :3] = color
    rgba[..., 3] = a * 255
    return Image.fromarray(rgba.astype(np.uint8), "RGBA")


def joystick_base(size: int) -> Image.Image:
    n = size * SS
    r, ang = radial_coords(n)
    rgba = np.zeros((n, n, 4))
    inner = 0.93
    disc_m = r <= inner
    rgba[disc_m, :3] = [12, 10, 9]
    rgba[disc_m, 3] = np.clip(60 + 70 * r[disc_m], 0, 255)
    band = (r > inner) & (r <= 0.985)
    shade = 0.3 + 0.7 * metal_shade(ang)
    rgba[band, :3] = ramp(shade, GOLD_LO, GOLD_MID, GOLD_HI)[band]
    rgba[band, 3] = 230
    # 8 direction ticks and an inner guide ring
    for k in range(8):
        a0 = k * math.pi / 4
        diff = np.abs((ang - a0 + math.pi) % (2 * math.pi) - math.pi)
        tick = (diff < 0.035) & (r > 0.78) & (r < 0.88)
        rgba[tick, :3] = GOLD_MID
        rgba[tick, 3] = 200
    guide = (r > 0.5) & (r < 0.512)
    rgba[guide, :3] = [220, 200, 160]
    rgba[guide, 3] = 70
    return finish(Image.fromarray(rgba.astype(np.uint8), "RGBA"), size)


def joystick_knob(size: int) -> Image.Image:
    n = size * SS
    r, ang = radial_coords(n)
    rgba = np.zeros((n, n, 4))
    m = r <= 0.985
    # domed metal: lit top-left, with a dark lacquer centre
    shade = np.clip(0.55 + 0.45 * metal_shade(ang) * r - 0.25 * r * r, 0, 1)
    rgba[m, :3] = ramp(shade, GOLD_LO, GOLD_MID, GOLD_HI)[m]
    rgba[m, 3] = 245
    c = r <= 0.68
    rgba[c, :3] = np.array([40, 22, 16]) + (1 - r[c, None]) * np.array([60, 20, 14])
    ring = (r > 0.68) & (r <= 0.71)
    rgba[ring, :3] = [24, 14, 8]
    # small cross-hatch emblem (trống đồng star) in the centre
    img = Image.fromarray(rgba.astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(img)
    cx = cy = n / 2
    pts = []
    for k in range(16):
        rad = (0.3 if k % 2 == 0 else 0.13) * n / 2
        a = k * math.pi / 8 - math.pi / 2
        pts.append((cx + math.cos(a) * rad, cy + math.sin(a) * rad))
    d.polygon(pts, fill=(214, 172, 96, 200))
    return finish(img, size)


# ---------------------------------------------------------------- icons (white glyphs)

def icon_canvas():
    n = 256 * SS
    return Image.new("L", (n, n), 0), n


def finish_icon(mask: Image.Image, size: int = 256) -> Image.Image:
    """White glyph with a soft dark drop shadow."""
    n = mask.size[0]
    shadow = mask.filter(ImageFilter.GaussianBlur(n * 0.012))
    out = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    sh = Image.new("RGBA", (n, n), (10, 6, 4, 0))
    sh.putalpha(shadow.point(lambda v: int(v * 0.75)))
    out.alpha_composite(sh, (int(n * 0.008), int(n * 0.014)))
    white = Image.new("RGBA", (n, n), (255, 250, 238, 0))
    white.putalpha(mask)
    out.alpha_composite(white)
    return out.resize((size, size), Image.LANCZOS)


def P(n, pts):
    return [(x * n, y * n) for x, y in pts]


def icon_attack():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    # sword along the diagonal (tip top-right), guard and hilt bottom-left
    def rot(px, py, a=-math.pi / 4, cx=0.5, cy=0.5):
        x, y = px - cx, py - cy
        return (cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a))
    blade = [rot(0.455, 0.70), rot(0.455, 0.22), rot(0.50, 0.07), rot(0.545, 0.22), rot(0.545, 0.70)]
    guard = [rot(0.34, 0.69), rot(0.66, 0.69), rot(0.66, 0.76), rot(0.34, 0.76)]
    hilt = [rot(0.465, 0.75), rot(0.535, 0.75), rot(0.535, 0.88), rot(0.465, 0.88)]
    d.polygon(P(n, blade), fill=255)
    d.polygon(P(n, guard), fill=255)
    d.polygon(P(n, hilt), fill=255)
    cx, cy = rot(0.5, 0.91)
    d.ellipse([(cx - 0.035) * n, (cy - 0.035) * n, (cx + 0.035) * n, (cy + 0.035) * n], fill=255)
    # slash arc
    d.arc([0.12 * n, 0.12 * n, 0.88 * n, 0.88 * n], start=200, end=300, fill=255, width=int(0.035 * n))
    return finish_icon(m)


def icon_block():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    # round khiên (rattan shield): rim, boss and four rivets
    d.ellipse(P(n, [(0.14, 0.14), (0.86, 0.86)]), fill=255)
    d.ellipse(P(n, [(0.22, 0.22), (0.78, 0.78)]), fill=0)
    d.ellipse(P(n, [(0.26, 0.26), (0.74, 0.74)]), fill=150)
    d.ellipse(P(n, [(0.40, 0.40), (0.60, 0.60)]), fill=255)
    for a in range(4):
        ang = a * math.pi / 2 + math.pi / 4
        x, y = 0.5 + math.cos(ang) * 0.17, 0.5 + math.sin(ang) * 0.17
        d.ellipse(P(n, [(x - 0.03, y - 0.03), (x + 0.03, y + 0.03)]), fill=255)
    return finish_icon(m)


def chevron(d, n, cx, cy, w, h, t, up=True):
    s = -1 if up else 1
    pts = [(cx - w, cy - s * h * 0), (cx, cy + s * h), (cx + w, cy), (cx + w, cy + t), (cx, cy + s * h + t), (cx - w, cy + t)]
    if up:
        pts = [(cx - w, cy + t), (cx, cy - h + t), (cx + w, cy + t), (cx + w, cy + t + t), (cx, cy - h + t + t), (cx - w, cy + t + t)]
    d.polygon(P(n, pts), fill=255)


def icon_jump():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    chevron(d, n, 0.5, 0.30, 0.24, 0.18, 0.09)
    chevron(d, n, 0.5, 0.52, 0.24, 0.18, 0.09)
    d.rounded_rectangle(P(n, [(0.30, 0.80), (0.70, 0.86)]), radius=0.03 * n, fill=200)
    return finish_icon(m)


def icon_dodge():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    w = int(0.07 * n)
    d.arc(P(n, [(0.18, 0.18), (0.82, 0.82)]), start=150, end=390, fill=255, width=w)
    # arrow head at the end of the arc (angle 30 deg)
    a = math.radians(30)
    tip = (0.5 + math.cos(a) * 0.32, 0.5 + math.sin(a) * 0.32)
    d.polygon(P(n, [(tip[0] + 0.12, tip[1] - 0.05), (tip[0] - 0.07, tip[1] + 0.14), (tip[0] - 0.08, tip[1] - 0.09)]), fill=255)
    # motion dashes
    for i, y in enumerate((0.42, 0.52, 0.62)):
        d.rounded_rectangle(P(n, [(0.06 + i * 0.02, y), (0.2 + i * 0.02, y + 0.04)]), radius=0.02 * n, fill=170)
    return finish_icon(m)


def icon_sprint():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    for x in (0.30, 0.52):
        d.polygon(P(n, [(x, 0.22), (x + 0.24, 0.5), (x, 0.78), (x - 0.09, 0.78), (x + 0.15, 0.5), (x - 0.09, 0.22)]), fill=255)
    for y, l in ((0.36, 0.14), (0.5, 0.2), (0.64, 0.14)):
        d.rounded_rectangle(P(n, [(0.06, y - 0.02), (0.06 + l, y + 0.02)]), radius=0.02 * n, fill=170)
    return finish_icon(m)


def icon_pickup():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    # open hand reaching down onto an item: palm + 4 fingers, item below
    d.rounded_rectangle(P(n, [(0.32, 0.18), (0.68, 0.46)]), radius=0.08 * n, fill=255)
    for i, x in enumerate((0.33, 0.42, 0.51, 0.60)):
        d.rounded_rectangle(P(n, [(x, 0.40), (x + 0.07, 0.58 + (0.03 if i in (1, 2) else 0))]), radius=0.035 * n, fill=255)
    d.rounded_rectangle(P(n, [(0.66, 0.26), (0.78, 0.44)]), radius=0.05 * n, fill=255)
    # item (ingot / bundle) on the ground
    d.polygon(P(n, [(0.26, 0.78), (0.34, 0.68), (0.66, 0.68), (0.74, 0.78)]), fill=255)
    d.rectangle(P(n, [(0.26, 0.78), (0.74, 0.84)]), fill=200)
    return finish_icon(m)


def icon_switch():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    w = int(0.065 * n)
    d.arc(P(n, [(0.16, 0.16), (0.84, 0.84)]), start=200, end=330, fill=255, width=w)
    d.arc(P(n, [(0.16, 0.16), (0.84, 0.84)]), start=20, end=150, fill=255, width=w)
    def head(a_deg, cw):
        a = math.radians(a_deg)
        x, y = 0.5 + math.cos(a) * 0.32, 0.5 + math.sin(a) * 0.32
        tx, ty = -math.sin(a) * (1 if cw else -1), math.cos(a) * (1 if cw else -1)
        nx, ny = math.cos(a), math.sin(a)
        pts = [(x + tx * 0.12, y + ty * 0.12), (x + nx * 0.1, y + ny * 0.1), (x - nx * 0.1, y - ny * 0.1)]
        d.polygon(P(n, pts), fill=255)
    head(330, True)
    head(150, True)
    return finish_icon(m)


def icon_settings():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    pts = []
    teeth = 8
    for k in range(teeth * 4):
        a = k * 2 * math.pi / (teeth * 4)
        rr = 0.38 if (k % 4) in (0, 1) else 0.29
        pts.append((0.5 + math.cos(a) * rr, 0.5 + math.sin(a) * rr))
    d.polygon(P(n, pts), fill=255)
    d.ellipse(P(n, [(0.38, 0.38), (0.62, 0.62)]), fill=0)
    return finish_icon(m)


def icon_close():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    w = int(0.09 * n)
    d.line(P(n, [(0.26, 0.26), (0.74, 0.74)]), fill=255, width=w)
    d.line(P(n, [(0.74, 0.26), (0.26, 0.74)]), fill=255, width=w)
    return finish_icon(m)


def icon_heart():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    d.ellipse(P(n, [(0.14, 0.2), (0.52, 0.58)]), fill=255)
    d.ellipse(P(n, [(0.48, 0.2), (0.86, 0.58)]), fill=255)
    d.polygon(P(n, [(0.16, 0.45), (0.84, 0.45), (0.5, 0.86)]), fill=255)
    return finish_icon(m, 128)


def icon_stamina():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    d.polygon(P(n, [(0.56, 0.08), (0.22, 0.56), (0.46, 0.56), (0.38, 0.92), (0.78, 0.40), (0.53, 0.40)]), fill=255)
    return finish_icon(m, 128)


def icon_qi():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    # swirl (khí): yin-yang-ish comma
    d.ellipse(P(n, [(0.14, 0.14), (0.86, 0.86)]), fill=255)
    d.pieslice(P(n, [(0.14, 0.14), (0.86, 0.86)]), start=90, end=270, fill=0)
    d.ellipse(P(n, [(0.32, 0.14), (0.68, 0.5)]), fill=0)
    d.ellipse(P(n, [(0.32, 0.5), (0.68, 0.86)]), fill=255)
    d.ellipse(P(n, [(0.14, 0.14), (0.86, 0.86)]), outline=255, width=int(0.05 * n))
    return finish_icon(m, 128)


def icon_clock():
    m, n = icon_canvas()
    d = ImageDraw.Draw(m)
    d.ellipse(P(n, [(0.12, 0.12), (0.88, 0.88)]), outline=255, width=int(0.08 * n))
    d.line(P(n, [(0.5, 0.5), (0.5, 0.26)]), fill=255, width=int(0.07 * n))
    d.line(P(n, [(0.5, 0.5), (0.68, 0.6)]), fill=255, width=int(0.07 * n))
    return finish_icon(m, 128)


# ---------------------------------------------------------------- 9-slice frames

def rounded_panel(w, h, radius, fill, border_rgb_fn, border_w, alpha=255):
    W, H = w * SS, h * SS
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    R = radius * SS
    d.rounded_rectangle([0, 0, W - 1, H - 1], radius=R, fill=border_rgb_fn(0) + (alpha,))
    bw = border_w * SS
    d.rounded_rectangle([bw, bw, W - 1 - bw, H - 1 - bw], radius=max(R - bw, 1), fill=fill)
    # vertical gradient on the border: brighter at the top (bevel lit from above)
    a = np.asarray(img).astype(float)
    ys = np.linspace(0, 1, H)[:, None]
    hi = np.array(border_rgb_fn(1), float)
    lo = np.array(border_rgb_fn(0), float) * 0.7
    grad = hi[None, None, :] * (1 - ys[..., None]) + lo[None, None, :] * ys[..., None]
    inner = np.zeros((H, W), bool)
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).rounded_rectangle([bw, bw, W - 1 - bw, H - 1 - bw], radius=max(R - bw, 1), fill=255)
    inner = np.asarray(m) > 127
    border = (a[..., 3] > 0) & ~inner
    a[border, :3] = grad.repeat(W, axis=1)[border]
    img = Image.fromarray(a.astype(np.uint8), "RGBA")
    return img.resize((w, h), Image.LANCZOS)


def gold(level):
    return tuple(int(v) for v in (GOLD_MID if level == 0 else GOLD_HI))


def panel_dark():
    return rounded_panel(96, 96, 22, (18, 14, 12, 190), gold, 3)


def panel_paper():
    img = rounded_panel(96, 96, 22, (236, 222, 186, 250), lambda l: (120, 70, 36) if l == 0 else (170, 110, 60), 4)
    return img


def button_lacquer():
    W = 100
    img = rounded_panel(W, W, 26, tuple(int(v) for v in LACQUER) + (255,), gold, 4)
    # glossy top half
    a = np.asarray(img).astype(float)
    ys = np.linspace(0, 1, W)[:, None]
    gloss = np.clip(0.5 - ys, 0, 0.5) * 0.35
    inner = a[..., 3] > 0
    a[..., :3] = np.where(inner[..., None], np.clip(a[..., :3] + gloss[..., None] * 255, 0, 255), a[..., :3])
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def button_dark():
    return rounded_panel(100, 100, 26, (24, 18, 15, 220), gold, 4)


def bar_frame():
    return rounded_panel(64, 40, 14, (10, 8, 7, 200), gold, 3)


def bar_fill():
    W, H = 32, 24
    img = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W * SS - 1, H * SS - 1], radius=8 * SS, fill=(255, 255, 255, 255))
    img = img.resize((W, H), Image.LANCZOS)
    a = np.asarray(img).astype(float)
    ys = np.linspace(0, 1, H)[:, None]
    shade = 1.0 - 0.35 * ys + 0.15 * (ys < 0.35)
    a[..., :3] = np.clip(a[..., :3] * shade[..., None], 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def fill_rounded():
    """White rounded rectangle with a soft top gloss; tinted by Image.color (UiKit buttons and panels)."""
    W = 100
    img = Image.new("RGBA", (W * SS, W * SS), (0, 0, 0, 0))
    ImageDraw.Draw(img).rounded_rectangle([0, 0, W * SS - 1, W * SS - 1], radius=26 * SS, fill=(255, 255, 255, 255))
    img = img.resize((W, W), Image.LANCZOS)
    a = np.asarray(img).astype(float)
    ys = np.linspace(0, 1, W)[:, None]
    shade = 1.0 - 0.18 * ys
    a[..., :3] = np.clip(a[..., :3] * shade[..., None], 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def rim_gold():
    """Gold bevel border only (transparent centre), laid over a tinted fill_rounded."""
    W = 100
    img = rounded_panel(W, W, 26, (0, 0, 0, 0), gold, 4)
    return img


def timer_frame():
    W, H = 360, 96
    img = rounded_panel(W, H, 40, (16, 12, 10, 205), gold, 3)
    d = ImageDraw.Draw(img)
    # small cloud-scroll (mây) ornaments at both ends
    for cx in (22, W - 22):
        d.ellipse([cx - 9, H / 2 - 9, cx + 9, H / 2 + 9], outline=tuple(GOLD_MID) + (255,), width=2)
        d.ellipse([cx - 3, H / 2 - 3, cx + 3, H / 2 + 3], fill=tuple(GOLD_HI) + (255,))
    return img


def vignette_damage():
    n = 512
    ys, xs = np.mgrid[0:n, 0:n].astype(float)
    dx, dy = (xs - n / 2) / (n / 2), (ys - n / 2) / (n / 2)
    r = np.sqrt(dx * dx * 0.9 + dy * dy * 1.1)
    a = np.clip((r - 0.55) / 0.6, 0, 1) ** 1.6
    rgba = np.zeros((n, n, 4))
    rgba[..., 0] = 170
    rgba[..., 1] = 14
    rgba[..., 2] = 10
    rgba[..., 3] = a * 255
    return Image.fromarray(rgba.astype(np.uint8), "RGBA")


def fx_spark():
    n = 128
    ys, xs = np.mgrid[0:n, 0:n].astype(float)
    dx, dy = (xs - n / 2) / (n / 2), (ys - n / 2) / (n / 2)
    r = np.hypot(dx, dy)
    star = np.clip(1 - np.minimum(np.abs(dx) * 6 + np.abs(dy), np.abs(dy) * 6 + np.abs(dx)), 0, 1)
    core = np.clip(1 - r * 2.2, 0, 1) ** 2
    a = np.clip(star * 0.9 + core, 0, 1)
    rgba = np.zeros((n, n, 4))
    rgba[..., :3] = 255
    rgba[..., 3] = a * 255
    return Image.fromarray(rgba.astype(np.uint8), "RGBA")


def fx_slash():
    """Crescent slash trail used by the hit-feedback flash."""
    n = 256
    img = Image.new("L", (n * SS, n * SS), 0)
    d = ImageDraw.Draw(img)
    N = n * SS
    d.ellipse([0.05 * N, 0.05 * N, 0.95 * N, 0.95 * N], fill=255)
    d.ellipse([0.12 * N, 0.0 * N, 1.02 * N, 0.85 * N], fill=0)
    img = img.filter(ImageFilter.GaussianBlur(N * 0.01)).resize((n, n), Image.LANCZOS)
    out = Image.new("RGBA", (n, n), (255, 245, 220, 0))
    out.putalpha(img)
    return out


def main() -> int:
    os.makedirs(OUT, exist_ok=True)
    items = {
        "btn_frame": ring_button(256, (16, 13, 11), 150, 0.10),
        "btn_frame_attack": ring_button(320, (40, 12, 10), 175, 0.085, accent=(150, 34, 22)),
        "btn_cooldown": disc(256, (0, 0, 0, 150)),
        "btn_glow": soft_glow(256, (255, 214, 140), 1.6),
        "joy_base": joystick_base(320),
        "joy_knob": joystick_knob(160),
        "ic_attack": icon_attack(),
        "ic_block": icon_block(),
        "ic_jump": icon_jump(),
        "ic_dodge": icon_dodge(),
        "ic_sprint": icon_sprint(),
        "ic_pickup": icon_pickup(),
        "ic_switch": icon_switch(),
        "ic_settings": icon_settings(),
        "ic_close": icon_close(),
        "ic_heart": icon_heart(),
        "ic_stamina": icon_stamina(),
        "ic_qi": icon_qi(),
        "ic_clock": icon_clock(),
        "panel_dark": panel_dark(),
        "panel_paper": panel_paper(),
        "button_lacquer": button_lacquer(),
        "button_dark": button_dark(),
        "bar_frame": bar_frame(),
        "bar_fill": bar_fill(),
        "timer_frame": timer_frame(),
        "fill_rounded": fill_rounded(),
        "rim_gold": rim_gold(),
        "vignette_damage": vignette_damage(),
        "fx_spark": fx_spark(),
        "fx_slash": fx_slash(),
    }
    for name, img in items.items():
        img.save(os.path.join(OUT, name + ".png"), optimize=True)
    print(f"wrote {len(items)} sprites to {OUT}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
