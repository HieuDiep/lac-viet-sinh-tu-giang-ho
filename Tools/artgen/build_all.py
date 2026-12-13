"""Generate every in-house low-poly prop into the Unity project.

Usage (from repo root):  python Tools/artgen/build_all.py [--out Assets/_Project/Art/Generated]
Needs: numpy, pillow.  Deterministic: same seeds -> same files.
"""
from __future__ import annotations

import argparse
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import palette  # noqa: E402
import props    # noqa: E402

ITEMS = {
    # name: (builder, category)
    "Bamboo_Clump_A": (lambda: props.bamboo_clump(11, 7), "Nature"),
    "Bamboo_Clump_B": (lambda: props.bamboo_clump(23, 5, (6.0, 9.0)), "Nature"),
    "Bamboo_Clump_C": (lambda: props.bamboo_clump(37, 9, (8.0, 11.5)), "Nature"),
    "Bamboo_Single": (lambda: props.bamboo_clump(41, 1, (8.0, 9.0)), "Nature"),
    "Bamboo_Clump_A_LOD1": (lambda: props.bamboo_clump(11, 7, lod=1), "Nature"),
    "Bamboo_Clump_B_LOD1": (lambda: props.bamboo_clump(23, 5, (6.0, 9.0), lod=1), "Nature"),
    "Bamboo_Clump_C_LOD1": (lambda: props.bamboo_clump(37, 9, (8.0, 11.5), lod=1), "Nature"),
    "Karst_Tower_A": (lambda: props.karst(101, 42.0, 11.0), "Nature"),
    "Karst_Tower_B": (lambda: props.karst(202, 58.0, 13.0, rings=18), "Nature"),
    "Karst_Tower_C": (lambda: props.karst(303, 26.0, 9.0), "Nature"),
    "Karst_Islet": (lambda: props.karst(404, 9.0, 5.0, rings=10, sides=16), "Nature"),
    "House_NhaBaGian": (props.nha_ba_gian, "Architecture"),
    "House_NhaBaGian_B": (lambda: props.nha_ba_gian(1), "Architecture"),
    "House_NhaSanChai": (props.nha_san_chai, "Architecture"),
    "Pagoda_ChuaMotCot": (props.chua_mot_cot, "Architecture"),
    "Pier_CauTau": (props.pier, "Architecture"),
    "Bridge_CauGo": (props.cau_go, "Architecture"),
    "Karst_Arch": (props.karst_arch, "Nature"),
    "Rice_Patch": (props.rice_patch, "Nature"),
    "Boat_ThuyenThung": (props.thuyen_thung, "Props"),
    "Boat_ThuyenNan": (props.thuyen_nan, "Props"),
    "Pavilion_Dinh": (props.pavilion, "Architecture"),
    "Gate_CongLang": (props.cong_lang, "Architecture"),
    "Prop_NonLa": (props.non_la, "Props"),
    "Prop_Chum": (props.chum, "Props"),
    "Prop_Gieng": (props.gieng, "Props"),
    "Prop_TrongDong": (props.trong_dong, "Props"),
}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="Assets/_Project/Art/Generated")
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    palette.write_png(os.path.join(args.out, "LacViet_Palette.png"))
    palette.write_mtl(os.path.join(args.out, "LacViet_Palette.mtl"))
    report = {}
    for name, (fn, cat) in ITEMS.items():
        mesh = fn()
        folder = os.path.join(args.out, cat)
        os.makedirs(folder, exist_ok=True)
        palette.write_mtl(os.path.join(folder, "LacViet_Palette.mtl"), texture="../LacViet_Palette.png")
        mesh.write_obj(os.path.join(folder, f"{name}.obj"), name,
                       header="License: proprietary, LAC VIET studio. Palette: ../LacViet_Palette.png")
        lo, hi = mesh.bounds()
        report[name] = {"category": cat, "triangles": mesh.tri_count,
                        "size_m": [round(float(hi[i] - lo[i]), 2) for i in range(3)]}
    with open(os.path.join(args.out, "generated_report.json"), "w", newline="\n") as fh:
        json.dump(report, fh, indent=2)
    for k, v in report.items():
        print(f"{k:18s} {v['triangles']:6d} tris  size {v['size_m']}")


if __name__ == "__main__":
    main()
