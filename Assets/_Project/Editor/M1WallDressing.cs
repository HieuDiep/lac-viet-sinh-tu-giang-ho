using System.IO;
using LacViet.Art.EditorTools;
using UnityEditor;
using UnityEngine;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Village-style perimeter walls for the M1 arena: laterite (đá ong) blocks on a stone plinth with a
    /// terracotta tile coping. Visual only: the original wall boxes keep their BoxColliders (renderers removed),
    /// so collision and the movement tests are unchanged. Texture is generated from code (studio-owned).
    /// </summary>
    public static class M1WallDressing
    {
        private const string Dir = "Assets/_Project/Art/Generated/M1/";
        private const string TexturePath = Dir + "Wall_DaOng.png";
        private const string WallMatPath = "Assets/_Project/Art/Materials/M1/M1_Wall_DaOng.mat";
        private const float Segment = 4f; // texture covers 4 m x 4 m of wall

        public static void Dress(Transform arena, Material coping, Material plinth)
        {
            Material wallMat = GetWallMaterial();
            foreach (string name in new[] { "Wall_N", "Wall_S", "Wall_E", "Wall_W" })
            {
                Transform wall = arena.Find(name);
                if (wall == null) { Debug.LogWarning($"[M1WallDressing] {name} not found"); continue; }
                Object.DestroyImmediate(wall.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(wall.GetComponent<MeshFilter>());

                Vector3 size = wall.localScale;
                bool alongX = size.x > size.z;
                float length = alongX ? size.x : size.z;
                float height = size.y, thick = alongX ? size.z : size.x;
                int count = Mathf.Max(1, Mathf.RoundToInt(length / Segment));
                float seg = length / count;
                var vis = new GameObject(name + "_Visual").transform;
                vis.SetParent(arena, false);
                for (int i = 0; i < count; i++)
                {
                    float along = -length / 2f + seg * (i + 0.5f);
                    Vector3 c = wall.localPosition + (alongX ? new Vector3(along, 0f, 0f) : new Vector3(0f, 0f, along));
                    Vector3 Seg(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);
                    const float plinthH = 0.45f;
                    Part(vis, "Block", c + Vector3.up * (plinthH / 2f), Seg(seg, height - plinthH, thick), wallMat);
                    Part(vis, "Plinth", c + Vector3.up * (plinthH / 2f - height / 2f), Seg(seg + 0.02f, plinthH, thick + 0.12f), plinth);
                    Part(vis, "Coping", c + Vector3.up * (height / 2f + 0.12f), Seg(seg + 0.02f, 0.24f, thick + 0.4f), coping);
                    Part(vis, "Ridge", c + Vector3.up * (height / 2f + 0.3f), Seg(seg + 0.02f, 0.12f, 0.3f), coping);
                }
            }
        }

        private static void Part(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
        }

        private static Material GetWallMaterial()
        {
            ArtSetup.EnsureFolder(Dir);
            if (!File.Exists(TexturePath)) GenerateTexture();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            Shader shader = Shader.Find(ArtPaths.LitShader) ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, WallMatPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Laterite blocks, 1 m x 0.5 m, staggered, with mortar lines and pores. 8 rows x 4 columns.</summary>
        private static void GenerateTexture()
        {
            const int size = 256, rows = 8, cols = 4;
            var rng = new System.Random(23);
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var px = new Color32[size * size];
            var mortar = new Color32(0x9a, 0x8a, 0x74, 0xff);
            int rowH = size / rows, colW = size / cols;
            var tints = new Color[rows * (cols + 1)];
            for (int i = 0; i < tints.Length; i++)
            {
                float k = (float)rng.NextDouble();
                tints[i] = Color.Lerp(new Color32(0xa8, 0x5a, 0x35, 0xff), new Color32(0xc4, 0x7c, 0x4a, 0xff), k);
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int row = y / rowH;
                int shift = (row % 2) * colW / 2;
                int xs = (x + shift) % size;
                int col = xs / colW;
                bool joint = y % rowH < 3 || xs % colW < 3;
                Color c = joint ? (Color)mortar : tints[row * (cols + 1) + col];
                if (!joint)
                {
                    float n = Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.18f - 0.09f;
                    c = new Color(c.r + n, c.g + n * 0.8f, c.b + n * 0.6f);
                    if (rng.NextDouble() < 0.035) c *= 0.55f; // laterite pores
                }
                px[y * size + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexturePath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 256;
            ti.SaveAndReimport();
        }
    }
}
