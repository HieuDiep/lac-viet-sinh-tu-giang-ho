# artgen — in-house low-poly Vietnamese props

Generates the studio-owned props (bamboo, Hạ Long karst towers, nhà ba gian, đình, cổng làng, nón lá, chum, giếng, trống đồng)
as flat-shaded OBJ files that share one palette texture. Original work, no third-party data.

```
pip install -r Tools/artgen/requirements.txt
python Tools/artgen/build_all.py        # writes Assets/_Project/Art/Generated/
python Tools/artgen/test_artgen.py      # budgets, UVs on swatch centres, no degenerate triangles, deterministic
```

- `palette.py` — colour swatches (edit colours here; UVs only reference slots).
- `meshkit.py` — tiny mesh builder (box, prism, lathe, flat normals, OBJ writer).
- `props.py` — one builder per prop; random variation is seeded.
- `build_all.py` — list of props and output folders; also writes `generated_report.json` (triangles, size).

In Unity, `LacViet/Art/1. Setup Materials` remaps these models to `LacViet_Palette.mat` (bamboo gets the wind variant).
