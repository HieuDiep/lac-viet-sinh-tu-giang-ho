using UnityEditor;
using UnityEngine;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// T-090: sets up the textured ground materials (textures from Tools/uigen/ground_textures.py).
    /// LacViet_Ground.mat = arena/island ground (grass, dirt patches, worn paths, rock on slopes).
    /// LacViet_Terrain.mat = Hạ Long terrain mesh: keeps its palette colours and adds detail + macro variation.
    /// Falls back to the old flat StylizedLit colour if the ground shader is missing.
    /// </summary>
    public static class GroundMaterials
    {
        /// <summary>World rect the M1/M2 path mask covers: the 80 m arena centred on the origin.</summary>
        public static readonly Vector4 ArenaPathRect = new Vector4(-40f, -40f, 1f / 80f, 1f / 80f);

        [MenuItem("LacViet/Art/6. Setup Ground Materials")]
        public static void Ensure()
        {
            Shader ground = Shader.Find(ArtPaths.GroundShader);
            if (ground == null)
            {
                Debug.LogWarning("[LacViet.Art] " + ArtPaths.GroundShader + " not found; ground stays flat-coloured.");
                Material flat = ArtSetup.GetOrCreateMaterial(ArtPaths.GroundMaterial, Shader.Find(ArtPaths.LitShader));
                flat.SetColor("_BaseColor", new Color32(0x6f, 0x8a, 0x48, 0xff));
                return;
            }

            Material arena = ArtSetup.GetOrCreateMaterial(ArtPaths.GroundMaterial, ground);
            AssignTextures(arena);
            arena.SetTexture("_PathMask", Tex("Ground_PathMask_M1.png"));
            arena.SetVector("_PathRect", ArenaPathRect);
            arena.SetFloat("_TileSize", 5f);
            arena.SetFloat("_MacroSize", 45f);
            arena.SetFloat("_DirtAmount", 0.28f);
            arena.SetFloat("_PaletteMode", 0f);
            arena.DisableKeyword("_PALETTE_MODE");
            arena.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(arena);

            Material terrain = ArtSetup.GetOrCreateMaterial(ArtPaths.TerrainMaterial, ground);
            AssignTextures(terrain);
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.PaletteTexture);
            if (palette != null) terrain.SetTexture("_BaseMap", palette);
            terrain.SetFloat("_TileSize", 6f);
            terrain.SetFloat("_MacroSize", 90f);
            terrain.SetFloat("_DetailStrength", 0.45f);
            terrain.SetFloat("_PaletteMode", 1f);
            terrain.EnableKeyword("_PALETTE_MODE");
            // the palette greens were picked for flat shading; pull them a little towards olive (owner: "xanh chói")
            terrain.SetColor("_BaseColor", new Color(0.97f, 0.95f, 0.9f, 1f));
            EditorUtility.SetDirty(terrain);
            AssetDatabase.SaveAssets();
        }

        private static void AssignTextures(Material m)
        {
            m.SetTexture("_GrassTex", Tex("Ground_Grass.png"));
            m.SetTexture("_DirtTex", Tex("Ground_Dirt.png"));
            m.SetTexture("_RockTex", Tex("Ground_Rock.png"));
            m.SetTexture("_PathTex", Tex("Ground_Path.png"));
            m.SetTexture("_DetailTex", Tex("Ground_Detail.png"));
        }

        private static Texture2D Tex(string file)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.GroundTextures + file);
            if (t == null) Debug.LogWarning("[LacViet.Art] Missing ground texture " + file + " (run Tools/uigen/ground_textures.py)");
            return t;
        }
    }
}
