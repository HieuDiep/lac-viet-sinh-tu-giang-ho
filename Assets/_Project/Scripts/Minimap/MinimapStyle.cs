using UnityEngine;

namespace LacViet.Minimap
{
    /// <summary>
    /// Look and rules of the minimap and the big map (T-091), in one asset so the HUD redesign can restyle it without
    /// touching code: Assets/_Project/Config/UI/MinimapStyle.asset. Sprites left empty are drawn procedurally.
    /// </summary>
    [CreateAssetMenu(menuName = "LacViet/UI/Minimap Style", fileName = "MinimapStyle")]
    public sealed class MinimapStyle : ScriptableObject
    {
        [Header("Layout (reference 1920×1080)")]
        [Tooltip("Corner minimap canvas: above touch controls (10), below the match HUD and result screens (20).")]
        public int sortingOrder = 15;
        [Tooltip("Full map canvas: above every HUD while open.")]
        public int bigMapSortingOrder = 40;
        [Tooltip("Diameter of the corner minimap.")]
        public float size = 250f;
        [Tooltip("Gap from the top-right corner of the safe area.")]
        public Vector2 margin = new Vector2(18f, 18f);
        public float borderWidth = 6f;
        public float guideHeight = 50f;
        public int labelFontSize = 24;
        public int bigMapLabelFontSize = 22;
        [Tooltip("Big map height as a fraction of the safe area.")]
        [Range(0.5f, 1f)] public float bigMapHeight = 0.9f;

        [Header("Rules")]
        [Tooltip("Metres from the player to the edge of the corner minimap.")]
        [Min(20f)] public float viewRadius = 120f;
        [Tooltip("Rivals appear on the map only this close (m). 0 = never.")]
        [Min(0f)] public float rivalRevealRadius = 70f;
        [Min(0f)] public float beastRevealRadius = 90f;
        [Tooltip("The boss den is known from the start (0 = always shown).")]
        [Min(0f)] public float bossRevealRadius = 0f;
        [Tooltip("Supply jars appear this close (0 = always shown).")]
        [Min(0f)] public float lootRevealRadius = 0f;
        [Tooltip("Route dots on the corner minimap every this many metres.")]
        [Min(1f)] public float routeDotSpacing = 7f;
        [Min(1f)] public float bigMapRouteDotSpacing = 14f;
        [Tooltip("A landmark you chose as destination is cleared this close (m); the route goes back to the main objective.")]
        [Min(1f)] public float arriveRadius = 12f;

        [Header("Colours")]
        public Color frameColor = new Color32(0x2a, 0x1d, 0x12, 0xee);
        public Color frameAccent = new Color32(0xd8, 0xb0, 0x5a, 0xff);
        public Color playerColor = new Color32(0xff, 0xf6, 0xd8, 0xff);
        public Color routeColor = new Color32(0xff, 0xd8, 0x3a, 0xff);
        public Color objectiveColor = new Color32(0x3f, 0xe0, 0xff, 0xff);
        public Color landmarkColor = new Color32(0xf6, 0xee, 0xd8, 0xff);
        public Color lootColor = new Color32(0xe8, 0xa8, 0x3a, 0xff);
        public Color rivalColor = new Color32(0xe5, 0x3b, 0x2e, 0xff);
        public Color beastColor = new Color32(0xc0, 0x6a, 0x2a, 0xff);
        public Color bossColor = new Color32(0xa0, 0x2a, 0xc8, 0xff);
        public Color textColor = new Color32(0xf6, 0xee, 0xd8, 0xff);
        public Color guideBackground = new Color32(0x1a, 0x12, 0x0b, 0xcc);
        public Color bigMapDim = new Color32(0x0b, 0x10, 0x14, 0xe6);
        public Color buttonColor = new Color32(0x8e, 0x3b, 0x2b, 0xff);

        [Header("Assets (optional)")]
        public Font font;
        public Sprite circleSprite;
        public Sprite arrowSprite;
        public Sprite ringSprite;

        public Color ColorOf(MinimapMarkerKind kind)
        {
            switch (kind)
            {
                case MinimapMarkerKind.Objective: return objectiveColor;
                case MinimapMarkerKind.Landmark: return landmarkColor;
                case MinimapMarkerKind.Loot: return lootColor;
                case MinimapMarkerKind.Rival: return rivalColor;
                case MinimapMarkerKind.Beast: return beastColor;
                default: return bossColor;
            }
        }

        /// <summary>Distance at which a kind shows up; 0 = always; negative = never.</summary>
        public float RevealRadius(MinimapMarkerKind kind)
        {
            switch (kind)
            {
                case MinimapMarkerKind.Rival: return rivalRevealRadius > 0f ? rivalRevealRadius : -1f;
                case MinimapMarkerKind.Beast: return beastRevealRadius;
                case MinimapMarkerKind.Boss: return bossRevealRadius;
                case MinimapMarkerKind.Loot: return lootRevealRadius;
                default: return 0f;
            }
        }

        public float IconSize(MinimapMarkerKind kind)
        {
            switch (kind)
            {
                case MinimapMarkerKind.Objective: return 26f;
                case MinimapMarkerKind.Boss: return 24f;
                case MinimapMarkerKind.Landmark: return 14f;
                case MinimapMarkerKind.Loot: return 14f;
                default: return 16f;
            }
        }
    }
}
