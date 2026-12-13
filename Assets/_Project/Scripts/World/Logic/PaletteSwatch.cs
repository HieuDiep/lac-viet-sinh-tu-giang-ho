using System;

namespace LacViet.World
{
    /// <summary>
    /// UVs of the shared palette atlas (Assets/_Project/Art/Generated/LacViet_Palette.png, 8 x 8 swatches).
    /// The order mirrors SWATCHES in Tools/artgen/palette.py (checked by an EditMode test).
    /// </summary>
    public static class PaletteSwatch
    {
        public const int Grid = 8;

        public static readonly string[] Names =
        {
            "bamboo_dark", "bamboo_mid", "bamboo_light", "bamboo_node", "leaf_dark", "leaf_mid", "leaf_light", "grass",
            "rock_dark", "rock_mid", "rock_light", "rock_wet", "moss", "moss_light", "sand", "mud",
            "wood_dark", "wood_mid", "wood_light", "lacquer_red", "gold", "roof_tile", "roof_tile_dark", "roof_ridge",
            "plaster", "plaster_shadow", "brick", "stone_base", "thatch", "straw_dark", "indigo", "cloth_brown",
            "water_deep", "water_shallow", "foam", "bronze", "bronze_dark", "ceramic_blue", "ceramic_white", "charcoal",
            "cloth_indigo_light", "cloth_red", "cloth_ochre", "cloth_black", "cloth_cream", "sash_green", "sash_pink", "cloth_umber",
            "fur_orange", "fur_white", "hide_grey", "fur_brown", "scale_green", "scale_jade", "horn_ivory", "eye_yellow",
        };

        public static int IndexOf(string name)
        {
            int i = Array.IndexOf(Names, name);
            if (i < 0) throw new ArgumentException("Unknown palette swatch " + name);
            return i;
        }

        /// <summary>Centre of the swatch in UV space (origin bottom-left, row 0 at the top of the image).</summary>
        public static void Uv(string name, out float u, out float v)
        {
            int i = IndexOf(name);
            int col = i % Grid, row = i / Grid;
            u = (col + 0.5f) / Grid;
            v = 1f - (row + 0.5f) / Grid;
        }

        public static string ForSurface(SurfaceKind kind)
        {
            switch (kind)
            {
                case SurfaceKind.Grass: return "grass";
                case SurfaceKind.GrassLight: return "moss_light";
                case SurfaceKind.GrassDark: return "leaf_mid";
                case SurfaceKind.Forest: return "moss";
                case SurfaceKind.Sand: return "sand";
                case SurfaceKind.Mud: return "mud";
                case SurfaceKind.Path: return "mud";
                case SurfaceKind.PathEdge: return "straw_dark";
                case SurfaceKind.Rock: return "rock_mid";
                case SurfaceKind.RockLight: return "rock_light";
                case SurfaceKind.Rice: return "bamboo_light";
                case SurfaceKind.Courtyard: return "plaster_shadow";
                case SurfaceKind.Seabed: return "sand";
                case SurfaceKind.DeepSeabed: return "rock_wet";
                default: return "grass";
            }
        }
    }
}
