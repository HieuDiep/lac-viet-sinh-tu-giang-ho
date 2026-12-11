"""Original Vietnamese low-poly props, generated procedurally (studio-owned, no third-party data).

Each builder returns a Mesh. Random variation is seeded so output is deterministic.
"""
from __future__ import annotations

import math
import random

import numpy as np

from meshkit import Mesh, lathe


# =============================================================== bamboo (tre)
def _leaf_cluster(m: Mesh, at, direction, rng: random.Random, count=5, length=0.7):
    """Fan of lanceolate bamboo leaves drooping from a twig tip."""
    at = np.asarray(at, float)
    base_yaw = math.atan2(direction[2], direction[0])
    for k in range(count):
        yaw = base_yaw + (k - (count - 1) / 2) * 0.45 + rng.uniform(-0.15, 0.15)
        droop = rng.uniform(0.35, 0.9)              # radians below horizontal
        ln = length * rng.uniform(0.75, 1.2)
        wd = ln * 0.16
        d = np.array([math.cos(yaw) * math.cos(droop), -math.sin(droop), math.sin(yaw) * math.cos(droop)])
        side = np.array([-math.sin(yaw), 0.0, math.cos(yaw)])
        tip = at + d * ln
        mid = at + d * ln * 0.38
        color = rng.choice(["leaf_mid", "leaf_light", "leaf_mid", "leaf_dark"])
        m.double_tri(at, mid + side * wd, tip, color)
        m.double_tri(at, tip, mid - side * wd, color)


def bamboo_culm(m: Mesh, base, height, radius, lean_dir, lean, rng: random.Random, sides=6):
    seg_len = rng.uniform(0.38, 0.5)
    n = max(6, int(height / seg_len))
    pts = []
    for i in range(n + 1):
        t = i / n
        off = lean * t * t
        pts.append(np.array([base[0] + lean_dir[0] * off, base[1] + t * height, base[2] + lean_dir[1] * off]))
    for i in range(n):
        t = i / n
        r0 = radius * (1.0 - 0.55 * t)
        r1 = radius * (1.0 - 0.55 * (i + 1) / n)
        col = "bamboo_dark" if t < 0.15 else ("bamboo_mid" if (i % 5) else "bamboo_light")
        m.cylinder(pts[i], pts[i + 1] - (pts[i + 1] - pts[i]) * 0.06, r0, r1, sides, col, cap_top=False)
        # node ring (đốt tre)
        m.cylinder(pts[i + 1] - (pts[i + 1] - pts[i]) * 0.06, pts[i + 1], r1 * 1.12, r1 * 1.12, sides,
                   "bamboo_node", cap_top=(i == n - 1))
    # twigs + leaves on upper 55 %
    start = int(n * 0.4)
    for i in range(start, n + 1, 1):
        for _ in range(rng.choice([1, 2])):
            yaw = rng.uniform(0, 2 * math.pi)
            d = np.array([math.cos(yaw), rng.uniform(0.15, 0.5), math.sin(yaw)])
            d /= np.linalg.norm(d)
            tl = rng.uniform(0.5, 1.1) * (1.2 - i / n)
            tip = pts[i] + d * tl
            m.cylinder(pts[i], tip, 0.012, 0.006, 3, "bamboo_mid", cap_top=False)
            _leaf_cluster(m, tip, d, rng, count=rng.choice([5, 6, 7]))
    # crown
    _leaf_cluster(m, pts[-1], np.array([lean_dir[0], 0, lean_dir[1]]) + 1e-3, rng, count=6, length=0.5)


def bamboo_clump(seed: int, culms: int, height=(7.0, 10.5)) -> Mesh:
    rng = random.Random(seed)
    m = Mesh()
    for k in range(culms):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.0, 0.55)
        base = (math.cos(a) * r, 0.0, math.sin(a) * r)
        lean_dir = (math.cos(a), math.sin(a)) if r > 0.05 else (1.0, 0.0)
        bamboo_culm(m, base, rng.uniform(*height), rng.uniform(0.045, 0.07), lean_dir,
                    rng.uniform(0.4, 1.8), rng)
    # root mound
    lathe(m, [(0.85, -0.05), (0.7, 0.12), (0.35, 0.22), (0.0, 0.25)], 7, "mud")
    return m


# =============================================================== limestone karst (núi đá vôi Hạ Long)
def karst(seed: int, height: float, radius: float, rings=16, sides=22) -> Mesh:
    """Steep tower karst with a wave-cut notch at the waterline and a vegetated cap.

    Pivot at waterline (y = 0); about 2 m of rock continues below for the water to cut.
    """
    rng = random.Random(seed)
    m = Mesh()
    # angular fluting: sum of a few random sinusoids
    waves = [(rng.randint(2, 6), rng.uniform(0, 2 * math.pi), rng.uniform(0.05, 0.14)) for _ in range(3)]
    squash = rng.uniform(0.7, 1.0)          # elliptic footprint
    lean = (rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12))

    def profile(t):
        # t: 0 bottom (-2 m) .. 1 top. Returns radius factor.
        y = -2 + t * (height + 2)
        if y < 0.4:
            f = 1.0
        elif y < 2.2:                         # notch (hàm ếch)
            f = 0.82
        else:
            h = (y - 2.2) / (height - 2.2)
            f = 1.0 - 0.12 * h - 0.38 * max(0.0, (h - 0.8) / 0.2) ** 2
        return y, max(f, 0.05)

    grid = []
    for i in range(rings + 1):
        t = i / rings
        y, f = profile(t)
        ring = []
        for j in range(sides):
            a = 2 * math.pi * j / sides
            flute = 1 + sum(amp * math.sin(k * a + ph) for k, ph, amp in waves)
            jitter = 1 + rng.uniform(-0.06, 0.06)
            r = radius * f * flute * jitter
            h = max(0.0, y) / height
            ring.append(np.array([math.cos(a) * r + lean[0] * h * radius,
                                  y + rng.uniform(-0.25, 0.25) * (0 < i < rings),
                                  math.sin(a) * r * squash + lean[1] * h * radius]))
        grid.append(ring)
    # dome cap
    top_y = grid[-1][0][1]
    apex = np.mean(np.array(grid[-1]), axis=0)
    apex[1] = top_y + radius * rng.uniform(0.12, 0.22)

    # vertical rain streaks: one tone per column band, slowly varying with height
    col_tone = [rng.choice(["rock_light", "rock_mid", "rock_mid", "rock_light", "rock_dark"]) for _ in range(sides)]
    veg_base = height * rng.uniform(0.66, 0.78)
    veg_line = [veg_base + rng.uniform(-0.12, 0.06) * height for _ in range(sides)]

    def color_for(face_pts, j, i):
        a, b, c = face_pts[0], face_pts[1], face_pts[2]
        n = np.cross(b - a, c - a)
        n /= (np.linalg.norm(n) + 1e-9)
        cy = sum(p[1] for p in face_pts) / len(face_pts)
        if cy < 1.4:
            return "rock_wet"
        if cy > veg_line[j] or (n[1] > 0.35 and cy > 4):
            return "leaf_dark" if n[1] > 0.55 else "moss"
        tone = col_tone[j]
        if tone == "rock_dark" and cy > height * 0.5:
            tone = "rock_mid"
        return tone

    for i in range(rings):
        for j in range(sides):
            k = (j + 1) % sides
            a, b, c, d = grid[i][j], grid[i][k], grid[i + 1][k], grid[i + 1][j]
            # ring goes CCW seen from +y when a increases -> outward winding is a,d,c,b
            quad = [a, d, c, b]
            m.quad(*quad, color_for(quad, j, i))
    for j in range(sides):
        k = (j + 1) % sides
        tri = [grid[-1][j], apex, grid[-1][k]]
        m.tri(*tri, "moss" if j % 2 else "leaf_dark")
    # shrub tufts on the cap
    for _ in range(rng.randint(8, 14)):
        j = rng.randrange(sides)
        p = grid[-1][j] * 0.8 + apex * 0.2
        s = rng.uniform(1.6, 3.4)
        lathe(m, [(s, 0), (s * 0.8, s * 0.6), (0.0, s * 1.1)], 5, rng.choice(["leaf_dark", "leaf_mid"]),
              center=(p[0], p[1] - 0.3, p[2]), phase=rng.uniform(0, 1))
    return m


# =============================================================== curved hip roof (mái đao cong)
def hip_roof(m: Mesh, ax, az, ridge_half, eave_y, ridge_y, lift, flare=0.12, sag=0.18,
             steps=4, cols=6, color="roof_tile", under="wood_mid", y_off=0.0, center=(0, 0)):
    """Four-slope roof whose corners curl upward (đầu đao), surfaces slightly concave."""
    cx, cz = center

    def eave(x, z):
        s = (abs(x) / ax) * (abs(z) / az)              # 1 at corners, falls off along edges
        s3 = s ** 3
        return np.array([cx + x * (1 + flare * s3), y_off + eave_y + lift * s3, cz + z * (1 + flare * s3)])

    def slope_point(e, r, v):
        p = e * (1 - v) + r * v
        p[1] -= sag * math.sin(math.pi * v)            # concave sweep
        return p

    ridge_l = np.array([cx - ridge_half, y_off + ridge_y, cz])
    ridge_r = np.array([cx + ridge_half, y_off + ridge_y, cz])

    def ridge_front(u):   # u in [-1,1]
        return ridge_l * (1 - (u + 1) / 2) + ridge_r * ((u + 1) / 2)

    slopes = []
    # front (+z) and back (-z): eave along x, ridge along x
    for sign in (1, -1):
        grid = []
        for i in range(cols + 1):
            u = -1 + 2 * i / cols
            e = eave(u * ax, sign * az)
            r = ridge_front(u)
            grid.append([slope_point(e, r, v / steps) for v in range(steps + 1)])
        slopes.append((grid, sign == 1))
    # sides (+x, -x): eave along z, ridge collapses to one point
    for sign in (1, -1):
        grid = []
        rp = ridge_r if sign == 1 else ridge_l
        for i in range(cols + 1):
            u = -1 + 2 * i / cols
            e = eave(sign * ax, u * az)
            grid.append([slope_point(e, rp, v / steps) for v in range(steps + 1)])
        slopes.append((grid, sign == -1))

    for grid, flip in slopes:
        for i in range(cols):
            for v in range(steps):
                a, b, c, d = grid[i][v], grid[i + 1][v], grid[i + 1][v + 1], grid[i][v + 1]
                col = "roof_tile_dark" if v == 0 else color
                if flip:
                    m.quad(a, b, c, d, col); m.quad(a, d, c, b, under)
                else:
                    m.quad(a, d, c, b, col); m.quad(a, b, c, d, under)

    # ridge (bờ nóc) with curled ends, hip ridges (bờ dải) ending in đầu đao
    m.cylinder(ridge_l + [0, 0.05, 0], ridge_r + [0, 0.05, 0], 0.11, 0.11, 4, "roof_ridge", cap_top=True)
    for end, sgn in ((ridge_l, -1), (ridge_r, 1)):
        tip = end + np.array([sgn * 0.35, 0.55, 0])
        m.cylinder(end + [0, 0.05, 0], tip, 0.12, 0.05, 4, "roof_ridge")
    for sx in (1, -1):
        for sz in (1, -1):
            start = ridge_r if sx == 1 else ridge_l
            corner = eave(sx * ax, sz * az)
            prev = start + np.array([0, 0.08, 0])
            for k in range(1, 6):
                t = k / 5
                p = slope_point(corner, start, 1 - t) + np.array([0, 0.1, 0])
                m.cylinder(prev, p, 0.08, 0.08, 4, "roof_ridge", cap_top=False)
                prev = p
            curl = corner + np.array([sx * 0.25, 0.7, sz * 0.25])
            m.cylinder(prev, curl, 0.08, 0.03, 4, "roof_ridge", cap_top=True)


# =============================================================== nhà ba gian (three-bay house)
def nha_ba_gian() -> Mesh:
    m = Mesh()
    W, D = 9.0, 6.0                 # bay width 3 m each; walls at z = -3, door line at z = +1.4
    # stone platform (nền) and step
    m.box((0, 0.2, 0.3), (W + 1.2, 0.4, D + 1.8), "stone_base", {"top": "sand"})
    m.box((0, 0.1, D / 2 + 1.55), (3.2, 0.2, 0.6), "stone_base")
    # columns (cột) on stone bases (chân tảng)
    xs = [-4.5, -1.5, 1.5, 4.5]
    zs = [-2.9, 1.4, 3.1]
    for x in xs:
        for z in zs:
            m.box((x, 0.5, z), (0.36, 0.2, 0.36), "stone_base")
            m.cylinder((x, 0.6, z), (x, 3.4, z), 0.14, 0.13, 8, "wood_dark")
    # beams (xà) along x and tie beams along z
    for z in zs:
        m.box((0, 3.45, z), (W + 0.4, 0.22, 0.2), "wood_mid")
    for x in xs:
        m.box((x, 3.6, 0.1), (0.18, 0.22, 6.3), "wood_mid")
    # king posts to ridge
    for x in xs:
        m.box((x, 4.35, 0.1), (0.16, 1.3, 0.16), "wood_dark")
    # back wall and gable/side walls (tường hồi) - plaster over brick plinth
    m.box((0, 2.0, -3.05), (W + 0.3, 3.0, 0.25), "plaster", {"top": "brick"})
    for sx in (1, -1):
        m.box((sx * 4.65, 2.0, -0.8), (0.3, 3.0, 4.7), "plaster", {"top": "brick"})
        m.box((sx * 4.65, 0.75, -0.8), (0.34, 0.5, 4.74), "brick")   # plinth
    # front: lattice door panels (cửa bức bàn) in the two side bays, middle bay open
    for bay in (-1, 1):
        cx = bay * 3.0
        m.box((cx, 2.0, 1.4), (2.75, 2.75, 0.08), "wood_light")
        for k in range(-2, 3):                                     # panel stiles
            m.box((cx + k * 0.6, 2.0, 1.46), (0.07, 2.75, 0.06), "wood_dark")
        m.box((cx, 2.6, 1.46), (2.75, 0.07, 0.06), "wood_dark")
    # threshold of the open middle bay + lacquered lintel board (hoành phi)
    m.box((0, 0.5, 1.4), (2.8, 0.18, 0.16), "wood_dark")
    m.box((0, 3.15, 1.48), (1.6, 0.42, 0.06), "lacquer_red")
    m.box((0, 3.15, 1.52), (1.3, 0.25, 0.02), "gold")
    # interior: altar table (bàn thờ) and plank bed (phản)
    m.box((0, 1.05, -2.6), (2.0, 0.1, 0.6), "lacquer_red")
    for x in (-0.9, 0.9):
        m.box((x, 0.75, -2.6), (0.1, 0.6, 0.5), "lacquer_red")
    m.box((0, 1.6, -2.85), (1.2, 0.9, 0.06), "gold")
    m.box((-3.0, 0.85, -1.5), (2.0, 0.08, 1.4), "wood_mid")
    for x in (-3.8, -2.2):
        for z in (-2.1, -0.9):
            m.box((x, 0.68, z), (0.1, 0.3, 0.1), "wood_dark")
    # two-slope roof with concave sweep, extending over the porch
    eave_y, ridge_y, half_d = 3.45, 5.3, 4.1
    roof_len = W / 2 + 1.0
    steps = 4
    for sign in (1, -1):
        prev = None
        for v in range(steps + 1):
            t = v / steps
            z = 0.1 + sign * half_d * (1 - t)
            y = eave_y + (ridge_y - eave_y) * t - 0.22 * math.sin(math.pi * t)
            row = [np.array([-roof_len, y, z]), np.array([roof_len, y, z])]
            if prev is not None:
                a, b, c, d = prev[0], prev[1], row[1], row[0]
                col = "roof_tile_dark" if v == 1 else "roof_tile"
                if sign == 1:
                    m.quad(a, b, c, d, col); m.quad(a, d, c, b, "wood_mid")
                else:
                    m.quad(a, d, c, b, col); m.quad(a, b, c, d, "wood_mid")
            prev = row
    # gable ends (tường hồi bít đốc) - stepped brick gables rising above the roof
    for sx in (1, -1):
        x = sx * (roof_len - 0.15)
        m.poly([np.array(p) for p in ([x, 3.4, -3.2], [x, 3.4, 3.4], [x, 5.5, 0.1])][:: (1 if sx > 0 else -1)],
               "plaster")
        m.poly([np.array(p) for p in ([x, 3.4, -3.2], [x, 3.4, 3.4], [x, 5.5, 0.1])][:: (-1 if sx > 0 else 1)],
               "plaster_shadow")
        for k, (z0, y0) in enumerate(((-3.3, 3.5), (3.5, 3.5))):
            m.box((x, y0 + 0.1, z0 * 0.98), (0.4, 0.25, 0.45), "brick")
        m.box((x, 5.55, 0.1), (0.45, 0.35, 0.45), "brick")
    # ridge (bờ nóc) with raised ends
    m.box((0, ridge_y + 0.12, 0.1), (2 * roof_len, 0.24, 0.32), "roof_ridge")
    for sx in (1, -1):
        m.cylinder((sx * roof_len, ridge_y + 0.1, 0.1), (sx * (roof_len + 0.35), ridge_y + 0.75, 0.1),
                   0.17, 0.07, 4, "roof_ridge")
    return m


# =============================================================== small pavilion (quán / thủy đình)
def pavilion() -> Mesh:
    m = Mesh()
    lathe(m, [(3.2, 0.0), (3.2, 0.35), (3.0, 0.4), (0.0, 0.4)], 8, ["stone_base", "stone_base", "sand"],
          phase=math.pi / 8)
    for sx in (1, -1):
        for sz in (1, -1):
            m.box((sx * 1.9, 0.5, sz * 1.9), (0.34, 0.2, 0.34), "stone_base")
            m.cylinder((sx * 1.9, 0.6, sz * 1.9), (sx * 1.9, 3.2, sz * 1.9), 0.13, 0.12, 8, "lacquer_red")
    for sz in (1, -1):
        m.box((0, 3.25, sz * 1.9), (4.2, 0.2, 0.2), "wood_dark")
        m.box((sz * 1.9, 3.25, 0), (0.2, 0.2, 4.2), "wood_dark")
    # low railing (lan can) on three sides
    for side in range(3):
        rot = side * math.pi / 2
        for k in range(-3, 4):
            x, z = k * 0.5, 1.9
            cr, sr = math.cos(rot), math.sin(rot)
            m.box((x * cr + z * sr, 0.85, -x * sr + z * cr), (0.06, 0.6, 0.06), "wood_mid")
        m.box((1.9 * sr, 1.15, 1.9 * cr), (3.8 if side != 1 else 0.1, 0.08, 0.1 if side != 1 else 3.8), "wood_dark")
    hip_roof(m, ax=2.7, az=2.7, ridge_half=0.6, eave_y=3.3, ridge_y=5.0, lift=0.7)
    # finial (bầu rượu) on the ridge
    lathe(m, [(0.12, 0), (0.22, 0.15), (0.12, 0.35), (0.05, 0.55), (0.0, 0.7)], 6, "gold",
          center=(0, 5.1, 0), cap_top=False)
    return m


# =============================================================== cổng làng (village gate)
def cong_lang() -> Mesh:
    m = Mesh()
    # body with a doorway 2.4 x 3.0
    m.box((-2.0, 2.0, 0), (1.6, 4.0, 1.0), "plaster", {"top": "brick"})
    m.box((2.0, 2.0, 0), (1.6, 4.0, 1.0), "plaster", {"top": "brick"})
    m.box((0, 3.5, 0), (2.4, 1.0, 1.0), "plaster", {"bottom": "plaster_shadow"})
    m.box((0, 0.05, 0), (6.0, 0.1, 1.4), "stone_base")
    # lacquer name board (biển tên cổng) above the doorway
    m.box((0, 3.45, 0.53), (1.8, 0.55, 0.06), "lacquer_red")
    m.box((0, 3.45, 0.57), (1.4, 0.3, 0.02), "gold")
    # pillars (trụ biểu) with lantern caps
    for sx in (1, -1):
        x = sx * 3.4
        m.box((x, 2.6, 0), (0.8, 5.2, 0.8), "plaster", {"top": "brick"})
        m.box((x, 0.3, 0), (0.95, 0.6, 0.95), "brick")
        m.box((x, 5.35, 0), (1.0, 0.3, 1.0), "roof_tile")
        lathe(m, [(0.28, 0), (0.35, 0.3), (0.22, 0.6), (0.0, 0.75)], 6, ["plaster", "plaster", "brick"],
              center=(x, 5.5, 0))
    # brick plinths
    for sx in (1, -1):
        m.box((sx * 2.0, 0.35, 0), (1.66, 0.7, 1.06), "brick")
    hip_roof(m, ax=3.0, az=1.0, ridge_half=1.9, eave_y=4.0, ridge_y=5.0, lift=0.45, sag=0.1, cols=8, steps=3)
    return m


# =============================================================== small props
def non_la() -> Mesh:
    """Conical leaf hat (nón lá), 44 cm wide."""
    m = Mesh()
    lathe(m, [(0.22, 0.0), (0.17, 0.045), (0.11, 0.095), (0.05, 0.145), (0.0, 0.18)], 16,
          ["thatch", "straw_dark", "thatch", "thatch"], cap_top=False)
    lathe(m, [(0.0, 0.17), (0.05, 0.135), (0.11, 0.085), (0.17, 0.035), (0.22, -0.01)], 16, "straw_dark")
    return m


def chum() -> Mesh:
    """Glazed water jar (chum sành)."""
    m = Mesh()
    lathe(m, [(0.22, 0.0), (0.34, 0.15), (0.40, 0.4), (0.36, 0.65), (0.22, 0.8), (0.2, 0.86),
              (0.24, 0.88), (0.24, 0.9), (0.18, 0.9), (0.18, 0.85), (0.0, 0.85)], 12,
          ["wood_mid", "cloth_brown", "cloth_brown", "cloth_brown", "wood_dark", "wood_dark",
           "wood_dark", "wood_dark", "wood_dark", "water_deep"])
    return m


def gieng() -> Mesh:
    """Laterite village well (giếng làng)."""
    m = Mesh()
    lathe(m, [(1.3, 0.0), (1.3, 0.12), (1.0, 0.12), (1.0, 0.75), (1.1, 0.8), (1.1, 0.9), (0.85, 0.9),
              (0.85, 0.3), (0.0, 0.3)], 12,
          ["stone_base", "stone_base", "brick", "brick", "stone_base", "stone_base", "rock_dark", "water_deep"])
    return m


def trong_dong() -> Mesh:
    """Bronze drum (trống đồng) display prop, decorative bands only (no copied artefact scan)."""
    m = Mesh()
    lathe(m, [(0.5, 0.0), (0.52, 0.05), (0.45, 0.3), (0.5, 0.55), (0.62, 0.62), (0.62, 0.66), (0.0, 0.66)], 18,
          ["bronze_dark", "bronze", "bronze_dark", "bronze", "bronze", "gold"])
    return m
