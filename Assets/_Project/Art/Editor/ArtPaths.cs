namespace LacViet.Art.EditorTools
{
    /// <summary>Asset locations used by the art pipeline. Kept in one place so tests and tools agree.</summary>
    public static class ArtPaths
    {
        public const string Quaternius = "Assets/ThirdParty/Quaternius/";
        public const string AnimationLibrary = Quaternius + "AnimationLibrary/";
        public const string CharacterModels = Quaternius + "BaseCharacters/Models/";
        public const string Hairstyles = Quaternius + "BaseCharacters/Hairstyles/";
        public const string NatureKit = Quaternius + "NatureMegaKit/";
        public const string Weapons = Quaternius + "MedievalWeapons/";

        public const string Generated = "Assets/_Project/Art/Generated/";
        public const string PaletteTexture = Generated + "LacViet_Palette.png";

        public const string Materials = "Assets/_Project/Art/Materials/";
        public const string NatureMaterials = Materials + "Nature/";
        public const string PaletteMaterial = Materials + "LacViet_Palette.mat";
        public const string PaletteWindMaterial = Materials + "LacViet_Palette_Wind.mat";
        /// <summary>Palette + wind tuned for knee-high plants (rice): reference height 1 m.</summary>
        public const string PaletteWindLowMaterial = Materials + "LacViet_Palette_WindLow.mat";
        public const string GroundMaterial = Materials + "LacViet_Ground.mat";
        public const string SandMaterial = Materials + "LacViet_Sand.mat";
        /// <summary>Hạ Long terrain mesh (palette UVs) with ground detail, LacViet/StylizedGround palette mode (T-090).</summary>
        public const string TerrainMaterial = Materials + "LacViet_Terrain.mat";
        public const string GroundTextures = "Assets/_Project/Art/Textures/Ground/";
        public const string WaterMaterial = Materials + "LacViet_Water.mat";
        public const string SkyMaterial = Materials + "LacViet_Sky.mat";

        public const string Settings = "Assets/_Project/Art/Settings/";
        public const string PostHigh = Settings + "PP_Mobile_High.asset";
        public const string PostLow = Settings + "PP_Mobile_Low.asset";
        public const string UrpHigh = Settings + "URP_Mobile_High.asset";
        public const string UrpLow = Settings + "URP_Mobile_Low.asset";

        public const string ShowcaseScene = "Assets/_Project/Scenes/Art/ArtShowcase.unity";
        public const string ShowcaseAnimator = "Assets/_Project/Art/Animation/Showcase_Idle.controller";
        public const string WaterMesh = "Assets/_Project/Art/Generated/WaterGrid_400m.asset";
        /// <summary>Coarse 1.6 km water plane for the Hạ Long map (one draw call, 20 m cells).</summary>
        public const string WaterMeshLarge = "Assets/_Project/Art/Generated/WaterGrid_1600m.asset";

        public const string LitShader = "LacViet/StylizedLit";
        public const string GroundShader = "LacViet/StylizedGround";
        public const string WaterShader = "LacViet/StylizedWater";
        public const string SkyShader = "LacViet/GradientSky";

        /// <summary>Animation clips the movement and combat systems will map to (all present in the free UAL 1 + 2).</summary>
        public static readonly string[] RequiredClips =
        {
            "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop",
            "Jump_Start", "Jump_Loop", "Jump_Land", "Roll",
            "Sword_Idle", "Sword_Attack", "Sword_Regular_A", "Sword_Regular_B", "Sword_Regular_C",
            "Sword_Regular_Combo", "Sword_Heavy_Combo", "Sword_Block", "Sword_Dash",
            "Hit_Chest", "Hit_Knockback", "Death01",
            "NinjaJump_Start", "NinjaJump_Idle_Loop", "NinjaJump_Land", "PickUp_Table",
        };
    }
}
