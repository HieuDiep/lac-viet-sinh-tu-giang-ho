"""Tiny flat-shaded mesh builder that writes Wavefront OBJ files.

Every face gets its own vertices (flat shading, low-poly look) and its UVs point at the
centre of one colour swatch in the shared palette atlas (see palette.py). One material and
one texture for every in-house prop keeps draw calls low on mobile (SRP Batcher / static
batching friendly).

Coordinates: metres, Y up. Unity's OBJ importer mirrors X, which is harmless for these props.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field

import numpy as np

from palette import uv_of


@dataclass
class Mesh:
    verts: list = field(default_factory=list)   # [x, y, z]
    uvs: list = field(default_factory=list)     # [u, v] per vertex
    faces: list = field(default_factory=list)   # [i, j, k] (CCW seen from outside)

    # ------------------------------------------------------------------ primitives
    def tri(self, a, b, c, color: str):
        pa, pb, pc = np.asarray(a, float), np.asarray(b, float), np.asarray(c, float)
        if np.linalg.norm(np.cross(pb - pa, pc - pa)) < 2e-7:
            return  # collapsed (cone tips, hip-roof apex): skip zero-area triangles
        u = uv_of(color)
        base = len(self.verts)
        for p in (a, b, c):
            self.verts.append([float(p[0]), float(p[1]), float(p[2])])
            self.uvs.append(u)
        self.faces.append([base, base + 1, base + 2])

    def poly(self, pts, color: str):
        """Convex polygon, CCW seen from outside; fan-triangulated."""
        for i in range(1, len(pts) - 1):
            self.tri(pts[0], pts[i], pts[i + 1], color)

    def quad(self, a, b, c, d, color: str):
        self.tri(a, b, c, color)
        self.tri(a, c, d, color)

    def double_tri(self, a, b, c, color: str):
        """Two-sided triangle (leaves, cloth) so the default back-face culling is fine."""
        self.tri(a, b, c, color)
        self.tri(a, c, b, color)

    def box(self, center, size, color: str, colors: dict | None = None, rot_y: float = 0.0):
        """Axis-aligned (optionally Y-rotated) box. colors may override per side: top,bottom,side."""
        cx, cy, cz = center
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        cr, sr = math.cos(rot_y), math.sin(rot_y)

        def P(x, y, z):
            return (cx + x * cr + z * sr, cy + y, cz - x * sr + z * cr)

        c = colors or {}
        top, bottom, side = c.get("top", color), c.get("bottom", color), c.get("side", color)
        v = [P(-hx, -hy, -hz), P(hx, -hy, -hz), P(hx, -hy, hz), P(-hx, -hy, hz),
             P(-hx, hy, -hz), P(hx, hy, -hz), P(hx, hy, hz), P(-hx, hy, hz)]
        self.quad(v[4], v[7], v[6], v[5], top)
        self.quad(v[0], v[1], v[2], v[3], bottom)
        self.quad(v[0], v[4], v[5], v[1], side)   # -z
        self.quad(v[2], v[6], v[7], v[3], side)   # +z
        self.quad(v[1], v[5], v[6], v[2], side)   # +x
        self.quad(v[3], v[7], v[4], v[0], side)   # -x

    def cylinder(self, p0, p1, r0, r1, sides, color: str, cap_top=True, cap_bottom=False,
                 top_color: str | None = None, phase: float = 0.0):
        """Tapered prism between two points."""
        p0, p1 = np.asarray(p0, float), np.asarray(p1, float)
        axis = p1 - p0
        length = np.linalg.norm(axis)
        if length < 1e-6:
            return
        axis /= length
        helper = np.array([1.0, 0.0, 0.0]) if abs(axis[1]) > 0.9 else np.array([0.0, 1.0, 0.0])
        u = np.cross(axis, helper); u /= np.linalg.norm(u)
        w = np.cross(axis, u)
        ring0, ring1 = [], []
        for i in range(sides):
            a = phase + 2 * math.pi * i / sides
            d = u * math.cos(a) + w * math.sin(a)
            ring0.append(p0 + d * r0)
            ring1.append(p1 + d * r1)
        for i in range(sides):
            j = (i + 1) % sides
            self.quad(ring0[i], ring0[j], ring1[j], ring1[i], color)
        if cap_top:
            self.poly(ring1, top_color or color)
        if cap_bottom:
            self.poly(list(reversed(ring0)), color)

    def merge(self, other: "Mesh", offset=(0, 0, 0), rot_y=0.0, scale=1.0):
        cr, sr = math.cos(rot_y), math.sin(rot_y)
        base = len(self.verts)
        for x, y, z in other.verts:
            x, y, z = x * scale, y * scale, z * scale
            self.verts.append([offset[0] + x * cr + z * sr, offset[1] + y, offset[2] - x * sr + z * cr])
        self.uvs.extend(other.uvs)
        for f in other.faces:
            self.faces.append([f[0] + base, f[1] + base, f[2] + base])

    # ------------------------------------------------------------------ output
    @property
    def tri_count(self) -> int:
        return len(self.faces)

    def bounds(self):
        a = np.asarray(self.verts)
        return a.min(axis=0), a.max(axis=0)

    def write_obj(self, path: str, name: str, header: str = ""):
        v = np.asarray(self.verts)
        with open(path, "w", newline="\n") as fh:
            fh.write(f"# {name} - generated by Tools/artgen (LAC VIET studio, original work)\n")
            if header:
                for line in header.splitlines():
                    fh.write(f"# {line}\n")
            fh.write(f"# triangles: {self.tri_count}\n")
            fh.write("mtllib LacViet_Palette.mtl\n")
            fh.write(f"o {name}\n")
            for x, y, z in v:
                fh.write(f"v {x:.4f} {y:.4f} {z:.4f}\n")
            for uu, vv in self.uvs:
                fh.write(f"vt {uu:.5f} {vv:.5f}\n")
            # flat normals: one per face
            for f in self.faces:
                a, b, c = v[f[0]], v[f[1]], v[f[2]]
                n = np.cross(b - a, c - a)
                ln = np.linalg.norm(n)
                n = n / ln if ln > 1e-12 else np.array([0.0, 1.0, 0.0])
                fh.write(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
            fh.write("usemtl LacViet_Palette\n")
            fh.write("s off\n")
            for k, f in enumerate(self.faces):
                i, j, l = f[0] + 1, f[1] + 1, f[2] + 1
                fh.write(f"f {i}/{i}/{k + 1} {j}/{j}/{k + 1} {l}/{l}/{k + 1}\n")


def lathe(mesh: Mesh, profile, sides: int, colors, center=(0, 0, 0), cap_top=False, phase=0.0):
    """Revolve a (radius, height) profile around Y. colors: one name or a list per band."""
    cx, cy, cz = center
    rings = []
    for r, y in profile:
        ring = []
        for i in range(sides):
            a = phase + 2 * math.pi * i / sides
            ring.append((cx + r * math.cos(a), cy + y, cz + r * math.sin(a)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        col = colors if isinstance(colors, str) else colors[min(k, len(colors) - 1)]
        r0, r1 = rings[k], rings[k + 1]
        for i in range(sides):
            j = (i + 1) % sides
            # CCW from outside for a profile going upward
            mesh.quad(r0[i], r1[i], r1[j], r0[j], col)
    if cap_top:
        col = colors if isinstance(colors, str) else colors[-1]
        mesh.poly(list(reversed(rings[-1])), col)
