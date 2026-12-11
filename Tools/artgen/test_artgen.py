"""Checks for the in-house prop generator. Run: python Tools/artgen/test_artgen.py

- every prop builds, has triangles and stays inside its mobile triangle budget
- every UV lands in the centre of a palette swatch (no bleeding between colours)
- no degenerate (zero-area) triangles
- output is deterministic (same seed -> identical mesh)
- every prop sits on (or crosses) y = 0 so it can be dropped on the ground / waterline
"""
from __future__ import annotations

import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import palette  # noqa: E402
from build_all import ITEMS  # noqa: E402

BUDGETS = {"Bamboo_Clump_A_LOD1": 2500, "Bamboo_Clump_B_LOD1": 2500, "Bamboo_Clump_C_LOD1": 2500,
           "Karst_Arch": 4000, "Pagoda_": 4000, "Pier_": 1500, "Bridge_": 1500, "Rice_": 600, "Boat_": 1500,
           "Bamboo_": 12000, "Karst_": 2000, "House_": 3000, "Pavilion_": 3000, "Gate_": 3000, "Prop_": 600}


def budget_for(name):
    for prefix, b in BUDGETS.items():
        if name.startswith(prefix):
            return b
    raise AssertionError(f"no budget for {name}")


def main():
    centres = {tuple(np.round(palette.uv_of(n), 6)) for n, _ in palette.SWATCHES}
    failures = []
    for name, (fn, _) in ITEMS.items():
        m = fn()
        v = np.asarray(m.verts)
        f = np.asarray(m.faces)
        tris = len(f)
        if tris == 0:
            failures.append(f"{name}: no triangles")
            continue
        if tris > budget_for(name):
            failures.append(f"{name}: {tris} tris > budget {budget_for(name)}")
        bad_uv = [uv for uv in m.uvs if tuple(np.round(uv, 6)) not in centres]
        if bad_uv:
            failures.append(f"{name}: {len(bad_uv)} UVs off swatch centres")
        a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2
        degenerate = int((area < 1e-7).sum())
        if degenerate:
            failures.append(f"{name}: {degenerate} degenerate triangles")
        if not (v[:, 1].min() <= 0.05 <= v[:, 1].max()):
            failures.append(f"{name}: does not touch y=0 (min {v[:, 1].min():.2f})")
        again = fn()
        if not np.allclose(np.asarray(again.verts), v):
            failures.append(f"{name}: not deterministic")
        print(f"ok  {name:18s} {tris:6d} tris  degenerate={degenerate}")
    if failures:
        print("\nFAILED:")
        for x in failures:
            print("  -", x)
        sys.exit(1)
    print(f"\nALL PASS ({len(ITEMS)} props)")


if __name__ == "__main__":
    main()
