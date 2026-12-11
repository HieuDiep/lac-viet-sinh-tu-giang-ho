using System;
using UnityEngine;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// Swatch names of the shared palette atlas, in the same row-major order as SWATCHES in
    /// Tools/artgen/palette.py (an EditMode test keeps the two in sync).
    /// </summary>
    public static class PaletteSwatches
    {
        public const int Grid = 8;

        public static readonly string[] Names =
        {
            "bamboo_dark",
            "bamboo_mid",
            "bamboo_light",
            "bamboo_node",
            "leaf_dark",
            "leaf_mid",
            "leaf_light",
            "grass",
            "rock_dark",
            "rock_mid",
            "rock_light",
            "rock_wet",
            "moss",
            "moss_light",
            "sand",
            "mud",
            "wood_dark",
            "wood_mid",
            "wood_light",
            "lacquer_red",
            "gold",
            "roof_tile",
            "roof_tile_dark",
            "roof_ridge",
            "plaster",
            "plaster_shadow",
            "brick",
            "stone_base",
            "thatch",
            "straw_dark",
            "indigo",
            "cloth_brown",
            "water_deep",
            "water_shallow",
            "foam",
            "bronze",
            "bronze_dark",
            "ceramic_blue",
            "ceramic_white",
            "charcoal",
            "cloth_indigo_light",
            "cloth_red",
            "cloth_ochre",
            "cloth_black",
            "cloth_cream",
            "sash_green",
            "sash_pink",
            "cloth_umber",
            "fur_orange",
            "fur_white",
            "hide_grey",
            "fur_brown",
            "scale_green",
            "scale_jade",
            "horn_ivory",
            "eye_yellow"


        };

        /// <summary>UV at the centre of the named swatch (origin bottom-left, row 0 = top row of the image).</summary>
        public static Vector2 UV(string name)
        {
            int i = Array.IndexOf(Names, name);
            if (i < 0) throw new ArgumentException($"[LacViet.Art] Unknown palette colour '{name}'. See Tools/artgen/palette.py.");
            int col = i % Grid, row = i / Grid;
            return new Vector2((col + 0.5f) / Grid, 1f - (row + 0.5f) / Grid);
        }

        public static bool Contains(string name) => Array.IndexOf(Names, name) >= 0;
    }
}
