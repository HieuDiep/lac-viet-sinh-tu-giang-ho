using UnityEditor;
using UnityEngine;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// Import settings for the generated UI sprites and ground textures (T-090/T-091), so the PNGs need no hand setup.
    /// 9-slice borders mirror BORDERS in Tools/uigen/ui_sprites.py.
    /// </summary>
    public sealed class UiSpriteImporter : AssetPostprocessor
    {
        private const string UiDir = "Assets/_Project/Art/UI/";
        private const string GroundDir = "Assets/_Project/Art/Textures/Ground/";

        public static Vector4 BorderFor(string file)
        {
            switch (file)
            {
                case "panel_dark":
                case "panel_paper": return new Vector4(28, 28, 28, 28);
                case "button_lacquer":
                case "button_dark":
                case "fill_rounded":
                case "rim_gold": return new Vector4(30, 30, 30, 30);
                case "bar_frame": return new Vector4(20, 14, 20, 14);
                case "bar_fill": return new Vector4(10, 8, 10, 8);
                case "timer_frame": return new Vector4(60, 30, 60, 30);
                default: return Vector4.zero;
            }
        }

        private void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            string path = assetPath.Replace('\\', '/');
            if (path.StartsWith(UiDir))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.spriteBorder = BorderFor(System.IO.Path.GetFileNameWithoutExtension(path));
            }
            else if (path.StartsWith(GroundDir))
            {
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool data = file == "Ground_Detail" || file.StartsWith("Ground_PathMask");
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = !data;
                ti.mipmapEnabled = true;
                ti.wrapMode = file.StartsWith("Ground_PathMask") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 4;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.Compressed;
            }
        }
    }
}
