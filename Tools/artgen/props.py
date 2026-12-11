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


def bamboo_culm(m: Mesh, base, height, radius, lean_dir, lean, rng: random.Random, sides=6, lod=0):
    seg_len = rng.uniform(0.38, 0.5) * (2.2 if lod else 1.0)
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
        for _ in range(rng.choice([1, 2]) if not lod else 1):
            yaw = rng.uniform(0, 2 * math.pi)
            d = np.array([math.cos(yaw), rng.uniform(0.15, 0.5), math.sin(yaw)])
            d /= np.linalg.norm(d)
            tl = rng.uniform(0.5, 1.1) * (1.2 - i / n)
            tip = pts[i] + d * tl
            if not lod:
                m.cylinder(pts[i], tip, 0.012, 0.006, 3, "bamboo_mid", cap_top=False)
            _leaf_cluster(m, tip, d, rng, count=rng.choice([5, 6, 7]) if not lod else 3,
                          length=0.7 if not lod else 1.1)
    # crown
    _leaf_cluster(m, pts[-1], np.array([lean_dir[0], 0, lean_dir[1]]) + 1e-3, rng, count=6, length=0.5)


def bamboo_clump(seed: int, culms: int, height=(7.0, 10.5), lod: int = 0) -> Mesh:
    """lod=1: same silhouette (same seed, culm positions and heights), 4-sided culms, longer segments,
    fewer and larger leaves; used by the LODGroup at mid distance (T-043)."""
    rng = random.Random(seed)
    m = Mesh()
    for k in range(culms):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.0, 0.55)
        base = (math.cos(a) * r, 0.0, math.sin(a) * r)
        lean_dir = (math.cos(a), math.sin(a)) if r > 0.05 else (1.0, 0.0)
        culm_rng = random.Random(rng.random())     # per-culm stream: LOD0 and LOD1 share the layout
        bamboo_culm(m, base, rng.uniform(*height), rng.uniform(0.045, 0.07), lean_dir,
                    rng.uniform(0.4, 1.8), culm_rng, sides=6 if not lod else 4, lod=lod)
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
def nha_ba_gian(variant: int = 0) -> Mesh:
    """variant 1: same house, different furniture in the left bay (water jars, tea table, chest)."""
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
    if variant == 1:
        jar = chum()
        m.merge(jar, offset=(3.9, 0.4, -2.45))
        m.merge(jar, offset=(3.05, 0.4, -2.5), rot_y=1.0, scale=0.85)
        # low tea table (bàn trà) with two stools, and a lacquered chest (rương)
        m.box((2.6, 0.75, -0.6), (1.1, 0.06, 0.7), "wood_light")
        for dx in (-0.45, 0.45):
            for dz in (-0.28, 0.28):
                m.box((2.6 + dx, 0.58, -0.6 + dz), (0.07, 0.3, 0.07), "wood_dark")
        for dx in (-0.85, 0.85):
            m.box((2.6 + dx, 0.62, -0.6), (0.35, 0.06, 0.35), "wood_mid")
            m.box((2.6 + dx, 0.5, -0.6), (0.08, 0.2, 0.08), "wood_dark")
        m.box((4.1, 0.7, -0.9), (0.6, 0.6, 1.0), "lacquer_red", {"top": "wood_dark"})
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


# =============================================================== M3 Hạ Long map props (T-061)
def _deck(m: Mesh, x0, x1, z0, z1, top_y, plank=0.5, colors=("wood_light", "wood_mid")):
    """Plank deck along x from x0 to x1 (planks across), top at top_y, 0.12 m thick."""
    n = max(1, int(round((x1 - x0) / plank)))
    w = (x1 - x0) / n
    for i in range(n):
        cx = x0 + (i + 0.5) * w
        m.box((cx, top_y - 0.06, (z0 + z1) / 2), (w * 0.94, 0.12, z1 - z0), colors[i % 2])


def pier(length=24.0, width=3.0, deck_y=0.75) -> Mesh:
    """Wooden pier section (cầu tàu) along x, centred on the pivot (OBJ import mirrors x, so keep it symmetric);
    deck top 0.75 m above the waterline (y=0), piles down to the seabed. Sections join end to end."""
    m = Mesh()
    h = length / 2
    _deck(m, -h, h, -width / 2, width / 2, deck_y)
    for x in np.arange(-h, h + 0.01, 3.0):
        for z in (-width / 2 + 0.15, width / 2 - 0.15):
            m.cylinder((x, -2.6, z), (x, deck_y - 0.12, z), 0.13, 0.12, 6, "wood_dark", cap_top=False)
        m.box((x, deck_y - 0.2, 0), (0.18, 0.14, width), "wood_dark")         # cross beam
    for z in (-width / 2 + 0.06, width / 2 - 0.06):                           # rails with posts
        for x in np.arange(-h + 1.5, h, 3.0):
            m.box((x, deck_y + 0.45, z), (0.08, 0.9, 0.08), "wood_dark")
        m.box((0, deck_y + 0.88, z), (length - 3.0, 0.07, 0.07), "bamboo_node")
    return m


def nha_san_chai() -> Mesh:
    """Floating fisherman's house (nhà bè làng chài Cửa Vạn): raft deck on floats, hut with a doorway,
    thatched roof, fishing nets and a water jar inside. Waterline y=0, deck top 0.75 m."""
    m = Mesh()
    deck_y = 0.75
    # floats (phao) under the raft
    for x in (-3.0, -1.0, 1.0, 3.0):
        m.cylinder((x, 0.1, -3.6), (x, 0.1, 3.6), 0.42, 0.42, 7, "wood_dark", cap_top=True, cap_bottom=True)
    _deck(m, -3.8, 3.8, -3.8, 3.8, deck_y)
    # hut 4.6 x 4 with a 1.3 m wide doorway in the front (+z) wall
    hy, h = deck_y, 2.5
    m.box((0, hy + h / 2, -1.8), (4.6, h, 0.12), "wood_mid")                  # back
    for sx in (1, -1):
        m.box((sx * 2.3, hy + h / 2, 0.2), (0.12, h, 4.0), "wood_mid")        # sides
        m.box((sx * 1.45, hy + h / 2, 2.2), (1.7, h, 0.12), "wood_mid")       # front either side of the door
    m.box((0, hy + h - 0.1, 2.2), (1.3, 0.2, 0.12), "wood_dark")             # lintel
    for sx in (1, -1):                                                         # window openings frame
        m.box((sx * 2.36, hy + 1.5, 0.2), (0.04, 0.7, 1.2), "wood_dark")
    # thatched two-slope roof (mái lá), ridge along x
    eave_y, ridge_y = hy + h, hy + h + 1.5
    for sign in (1, -1):
        a = np.array([-2.9, eave_y, 0.2 + sign * 2.8])
        b = np.array([2.9, eave_y, 0.2 + sign * 2.8])
        c = np.array([2.9, ridge_y, 0.2])
        d = np.array([-2.9, ridge_y, 0.2])
        if sign == 1:
            m.quad(a, b, c, d, "thatch"); m.quad(a, d, c, b, "straw_dark")
        else:
            m.quad(a, d, c, b, "thatch"); m.quad(a, b, c, d, "straw_dark")
    for sx in (1, -1):                                                         # gable triangles
        x = sx * 2.3
        pts = [np.array([x, eave_y, -1.8]), np.array([x, eave_y, 2.2]), np.array([x, ridge_y, 0.2])]
        m.poly(pts if sx > 0 else pts[::-1], "wood_mid")
    m.box((0, ridge_y + 0.05, 0.2), (6.0, 0.14, 0.2), "straw_dark")
    # interior: water jar, rolled sleeping mat, hanging net
    m.merge(chum(), offset=(-1.6, deck_y, -1.2), scale=0.8)
    m.box((1.2, deck_y + 0.12, -1.0), (1.6, 0.24, 0.9), "thatch")
    m.box((1.9, deck_y + 1.6, -1.7), (0.9, 1.2, 0.05), "charcoal")
    # porch: drying rack and nets
    for x in (-3.4, 3.4):
        m.box((x, deck_y + 0.9, 3.2), (0.08, 1.8, 0.08), "bamboo_mid")
    m.box((0, deck_y + 1.75, 3.2), (6.8, 0.06, 0.06), "bamboo_node")
    m.box((-1.6, deck_y + 1.2, 3.22), (2.2, 1.0, 0.03), "charcoal")
    return m


def thuyen_thung() -> Mesh:
    """Round basket boat (thuyền thúng), 2 m across. Waterline y=0."""
    m = Mesh()
    lathe(m, [(0.0, -0.25), (0.7, -0.22), (0.95, 0.0), (1.02, 0.3), (1.0, 0.36), (0.94, 0.36), (0.9, 0.05),
              (0.0, 0.05)], 14,
          ["bamboo_node", "straw_dark", "thatch", "wood_dark", "wood_dark", "straw_dark", "straw_dark"])
    m.cylinder((-0.6, 0.4, -0.2), (0.6, 0.4, 0.5), 0.03, 0.03, 4, "wood_mid")   # oar
    return m


def thuyen_nan() -> Mesh:
    """Wooden fishing boat (thuyền nan / thuyền gỗ) 7 m long with an arched woven canopy (mui). Waterline y=0."""
    m = Mesh()
    L, B = 7.0, 1.7
    xs = np.linspace(-L / 2, L / 2, 9)
    sections = []
    for x in xs:
        t = x / (L / 2)
        half = B / 2 * max(0.05, 1 - t ** 4) ** 0.5
        sheer = 0.6 + 0.35 * t ** 2                      # ends rise
        keel = -0.45 * max(0.0, 1 - t ** 2)
        sections.append([np.array([x, sheer, -half]), np.array([x, keel * 0.5, -half * 0.8]),
                         np.array([x, keel, 0.0]),
                         np.array([x, keel * 0.5, half * 0.8]), np.array([x, sheer, half])])
    for i in range(len(xs) - 1):
        s0, s1 = sections[i], sections[i + 1]
        for k in range(4):
            col = "wood_dark" if k in (1, 2) else "wood_mid"
            m.quad(s0[k], s1[k], s1[k + 1], s0[k + 1], col)       # outside
            m.quad(s0[k], s0[k + 1], s1[k + 1], s1[k], "wood_light")  # inside
    m.box((0, 0.25, 0), (L * 0.82, 0.06, B * 0.75), "wood_light")         # floor boards
    # canopy (mui): half-cylinder of woven bamboo over the middle
    for i in range(6):
        a0, a1 = math.pi * i / 6, math.pi * (i + 1) / 6
        r = B * 0.48
        for x0, x1 in ((-1.2, 0.0), (0.0, 1.2)):
            p = lambda x, a: np.array([x, 0.7 + math.sin(a) * r * 1.1, math.cos(a) * r])
            m.quad(p(x0, a0), p(x1, a0), p(x1, a1), p(x0, a1), "thatch")
            m.quad(p(x0, a0), p(x0, a1), p(x1, a1), p(x1, a0), "straw_dark")
    m.cylinder((2.6, 0.5, 0), (2.6, 4.0, 0), 0.05, 0.04, 5, "wood_dark")    # mast
    return m


def karst_arch(seed: int = 505) -> Mesh:
    """Hang Xuyên Thủy: a limestone arch with a walk-through passage ~8 m wide and ~9 m high along z.
    Two karst pillars joined by a rock lintel. Pivot at ground (y=0); the passage is centred on x=0."""
    rng = random.Random(seed)
    m = Mesh()
    for sx in (1, -1):
        pillar = karst(seed + (7 if sx > 0 else 13), 24.0 if sx > 0 else 19.0, 6.5, rings=12, sides=18)
        m.merge(pillar, offset=(sx * 10.5, 0.0, 0.0), rot_y=rng.uniform(0, 6.28))
    # lintel: irregular octagonal cross-section swept along x, bottom following an arch
    span = 13.0
    xs = np.linspace(-span, span, 15)
    sides = 8
    rings = []
    for x in xs:
        t = x / span
        bottom = 9.0 + 5.0 * t * t
        cy = bottom + 3.2
        ring = []
        for j in range(sides):
            a = 2 * math.pi * j / sides
            ry = 3.2 * (1 + rng.uniform(-0.12, 0.12))
            rz = 4.5 * (1 + rng.uniform(-0.15, 0.15))
            ring.append(np.array([x + rng.uniform(-0.3, 0.3), cy + math.sin(a) * ry, math.cos(a) * rz]))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for j in range(sides):
            k = (j + 1) % sides
            a, b, c, d = rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]
            cy = (a[1] + b[1] + c[1] + d[1]) / 4
            top = a[1] > rings[i][0][1] and b[1] > rings[i][0][1]
            col = "moss" if top and rng.random() < 0.7 else rng.choice(["rock_mid", "rock_light", "rock_mid", "rock_dark"])
            m.quad(a, b, c, d, col)
    for ring, rev in ((rings[0], True), (rings[-1], False)):
        m.poly(ring[::-1] if rev else ring, "rock_dark")
    # hanging stalactites (thạch nhũ) under the arch, above head height
    for _ in range(9):
        x = rng.uniform(-6, 6)
        y0 = 9.0 + 5.0 * (x / span) ** 2 + 0.3
        z = rng.uniform(-3, 3)
        m.cylinder((x, y0, z), (x, y0 - rng.uniform(1.0, 2.4), z), rng.uniform(0.25, 0.5), 0.02, 5, "rock_light")
    return m


def chua_mot_cot() -> Mesh:
    """One-pillar lotus pagoda (chùa một cột style) standing in a pond, with a plank bridge to the bank.
    Pond waterline y=0; the hall floor and the bridge deck are 3.0 m above it; the bridge runs along +z
    from the hall to z=11.5 (meets a bank at 3.0 m)."""
    m = Mesh()
    floor_y = 3.0
    # stone pillar from the pond bed with a lotus-like flare (bracket ring)
    m.cylinder((0, -1.5, 0), (0, floor_y - 0.9, 0), 0.65, 0.6, 10, "stone_base", cap_top=False)
    lathe(m, [(0.6, floor_y - 0.9), (1.6, floor_y - 0.45), (2.4, floor_y - 0.2)], 10, ["wood_dark", "lacquer_red"])
    for k in range(8):                                    # radial brackets
        a = k * math.pi / 4
        m.cylinder((0, floor_y - 1.4, 0), (math.cos(a) * 2.2, floor_y - 0.25, math.sin(a) * 2.2), 0.1, 0.08, 4,
                   "wood_dark", cap_top=False)
    m.box((0, floor_y - 0.12, 0), (4.6, 0.24, 4.6), "wood_mid", {"top": "wood_light"})
    # hall: four red columns, lattice walls on three sides, open front (+z)
    for sx in (1, -1):
        for sz in (1, -1):
            m.cylinder((sx * 1.95, floor_y, sz * 1.95), (sx * 1.95, floor_y + 2.7, sz * 1.95), 0.12, 0.11, 8,
                       "lacquer_red", cap_top=False)
    for side in range(3):                                 # back and both sides: low lattice panels
        rot = math.pi / 2 * side + math.pi
        cr, sr = math.cos(rot), math.sin(rot)
        for k in range(-3, 4):
            x, z = k * 0.55, 1.95
            m.box((x * cr + z * sr, floor_y + 1.0, -x * sr + z * cr), (0.06 if side != 1 else 0.06, 2.0, 0.06),
                  "wood_dark")
        m.box((1.95 * sr, floor_y + 2.05, 1.95 * cr), (3.9 if side != 1 else 0.08, 0.08, 0.08 if side != 1 else 3.9),
              "wood_dark")
    # altar with a gilded statue silhouette
    m.box((0, floor_y + 0.45, -1.4), (1.2, 0.9, 0.6), "lacquer_red", {"top": "gold"})
    lathe(m, [(0.3, 0), (0.25, 0.4), (0.18, 0.6), (0.12, 0.75), (0.0, 0.85)], 6, "gold",
          center=(0, floor_y + 0.9, -1.4))
    hip_roof(m, ax=2.9, az=2.9, ridge_half=0.3, eave_y=floor_y + 2.7, ridge_y=floor_y + 4.6, lift=0.75)
    # bridge (cầu dẫn) along +z
    _deck_z(m, 2.3, 11.5, -0.9, 0.9, floor_y)
    for z in np.arange(3.5, 11.6, 2.0):
        for x in (-0.8, 0.8):
            m.cylinder((x, -1.5, z), (x, floor_y - 0.12, z), 0.1, 0.1, 6, "wood_dark", cap_top=False)
            m.box((x, floor_y + 0.45, z), (0.07, 0.9, 0.07), "lacquer_red")
    for x in (-0.86, 0.86):
        m.box((x, floor_y + 0.88, 6.9), (0.07, 0.07, 9.2), "lacquer_red")
    return m


def _deck_z(m: Mesh, z0, z1, x0, x1, top_y):
    n = max(1, int(round((z1 - z0) / 0.5)))
    w = (z1 - z0) / n
    for i in range(n):
        cz = z0 + (i + 0.5) * w
        m.box(((x0 + x1) / 2, top_y - 0.06, cz), (x1 - x0, 0.12, w * 0.94), "wood_light" if i % 2 else "wood_mid")


def cau_go(length=16.0, width=2.6) -> Mesh:
    """Arched wooden footbridge (cầu gỗ) along x, ends at y=0.15 on each bank, 0.9 m higher in the middle."""
    m = Mesh()
    n = 16
    pts = []
    for i in range(n + 1):
        x = -length / 2 + length * i / n
        t = x / (length / 2)
        pts.append((x, 0.15 + 0.9 * (1 - t * t)))
    for i in range(n):
        (xa, ya), (xb, yb) = pts[i], pts[i + 1]
        col = "wood_light" if i % 2 else "wood_mid"
        a, b = np.array([xa, ya, -width / 2]), np.array([xb, yb, -width / 2])
        c, d = np.array([xb, yb, width / 2]), np.array([xa, ya, width / 2])
        m.quad(a, d, c, b, col)                                    # deck top (faces +y)
        m.quad(a, b, c, d, "wood_dark")                            # underside
        lo = np.array([0, -0.15, 0])
        m.quad(a + lo, a, b, b + lo, "wood_dark")                  # fascia -z
        m.quad(d + lo, c + lo, c, d, "wood_dark")                  # fascia +z
    for i in range(0, n + 1, 2):
        x, y = pts[i]
        for z in (-width / 2 + 0.05, width / 2 - 0.05):
            m.box((x, y + 0.45, z), (0.09, 0.9, 0.09), "wood_dark")
            if abs(x) < length / 2 - 0.5:
                m.cylinder((x, y - 0.1, z), (x, -1.6, z), 0.1, 0.1, 5, "wood_dark", cap_top=False)
    for z in (-width / 2 + 0.05, width / 2 - 0.05):
        for i in range(0, n, 2):
            (xa, ya), (xb, yb) = pts[i], pts[i + 2]
            m.cylinder((xa, ya + 0.88, z), (xb, yb + 0.88, z), 0.04, 0.04, 4, "bamboo_node", cap_top=False)
    return m


def rice_patch(seed: int = 61, size=8.0, spacing=1.0) -> Mesh:
    """Rice paddy patch (ruộng lúa): rows of young rice tufts on an 8 x 8 m square, ~0.7 m tall.
    No ground: it sits on the terraced terrain."""
    rng = random.Random(seed)
    m = Mesh()
    n = int(size / spacing)
    for i in range(n):
        for j in range(n):
            x = -size / 2 + (i + 0.5) * spacing + rng.uniform(-0.08, 0.08)
            z = -size / 2 + (j + 0.5) * spacing + rng.uniform(-0.08, 0.08)
            h = rng.uniform(0.55, 0.8)
            col = rng.choice(["bamboo_light", "bamboo_light", "grass", "bamboo_node"])
            for k in range(2):
                a = rng.uniform(0, math.pi) + k * math.pi / 2
                dx, dz = math.cos(a) * 0.22, math.sin(a) * 0.22
                lean = (rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12))
                m.double_tri((x - dx, 0.0, z - dz), (x + dx, 0.0, z + dz), (x + lean[0], h, z + lean[1]), col)
    return m
