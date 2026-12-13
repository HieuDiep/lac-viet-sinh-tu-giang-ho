using System;
using UnityEngine;

namespace LacViet.Art
{
    /// <summary>
    /// Data for one generated Vietnamese costume (T-042). Colours are palette swatch names from
    /// Tools/artgen/palette.py so costumes share the one palette atlas with every other prop.
    /// Distances are in metres for a 1.6 m-to-head body and are scaled to the actual body.
    /// </summary>
    [CreateAssetMenu(menuName = "LacViet/Art/Costume Spec", fileName = "CostumeSpec")]
    public sealed class CostumeSpec : ScriptableObject
    {
        [Serializable]
        public struct WrapBand
        {
            [Tooltip("Band bottom, metres above the wrap line")] public float bottom;
            [Tooltip("Band top, metres above the wrap line")] public float top;
            [Tooltip("Radius multiplier at the bottom")] public float bottomScale;
            [Tooltip("Radius multiplier at the top (small = closes into a cap)")] public float topScale;
            public string color;

            public WrapBand(float bottom, float top, float bottomScale, float topScale, string color)
            {
                this.bottom = bottom; this.top = top; this.bottomScale = bottomScale; this.topScale = topScale; this.color = color;
            }
        }

        [Header("Body")]
        [Tooltip("Quaternius base character FBX, relative to the BaseCharacters/Models folder")]
        public string bodyModel = "Superhero_Male_FullBody.fbx";
        [Tooltip("Quaternius hairstyle FBX, relative to BaseCharacters/Hairstyles (empty = none)")]
        public string hairModel = "Hair_Buns.fbx";
        public Color hairColor = new Color32(0x1d, 0x17, 0x14, 0xff);

        [Header("Áo (tunic)")]
        public string cloth = "indigo";
        [Tooltip("Collar, cuffs and hem trim")] public string trim = "cloth_cream";
        [Tooltip("Áo tứ thân: open front showing the yếm. Off = áo giao lĩnh crossed collar")] public bool openFront;
        [Tooltip("Yếm colour shown in an open front")] public string inner = "cloth_red";

        [Header("Lower body")]
        public string pants = "cloth_black";
        public string skirt = "indigo";
        public string belt = "cloth_red";
        public string shoes = "charcoal";
        [Tooltip("Skirt to the ankle (váy) instead of the knee (vạt áo)")] public bool ankleHem;
        [Range(1f, 1.6f)] public float flare = 1.25f;

        [Header("Khăn (head wrap)")]
        [Tooltip("Height of the wrap line above the Head bone, metres")] public float wrapHeight = 0.16f;
        public WrapBand[] wrapBands = Array.Empty<WrapBand>();
        [Tooltip("Khăn mỏ quạ: pointed fold at the front")] public bool beak;
        public string wrapColor = "charcoal";

        [Header("Nón lá & giáp vảy (T-045)")]
        [Tooltip("Conical leaf hat (nón lá) over the head wrap; hides the khăn mỏ quạ fold")] public bool hat;
        [Tooltip("Scale armour (giáp vảy): lamellar plates on chest and back, shoulder guards")] public bool armor;
        public string armorColor = "bronze";
        public string armorShade = "bronze_dark";
        public string armorTrim = "gold";

        /// <summary>Võ sĩ: áo giao lĩnh chàm, thắt lưng đỏ, khăn đóng.</summary>
        public void ApplyMaleDefaults()
        {
            bodyModel = "Superhero_Male_FullBody.fbx"; hairModel = "Hair_Buns.fbx";
            cloth = "indigo"; trim = "cloth_cream"; openFront = false; inner = "cloth_cream";
            pants = "cloth_black"; skirt = "indigo"; belt = "cloth_red"; shoes = "charcoal";
            ankleHem = false; flare = 1.25f; hat = false; armor = false;
            wrapHeight = 0.16f; beak = false; wrapColor = "charcoal";
            wrapBands = new[]
            {
                new WrapBand(-0.03f, 0f, 1f, 1.03f, "charcoal"),
                new WrapBand(0f, 0.028f, 1.03f, 1.02f, "indigo"),
                new WrapBand(0.028f, 0.05f, 1.02f, 0.9f, "charcoal"),
                new WrapBand(0.05f, 0.075f, 0.9f, 0.05f, "charcoal"),
            };
        }

        /// <summary>Nữ hiệp: áo tứ thân nâu vàng, yếm đỏ, thắt lưng xanh, váy đen, khăn mỏ quạ.</summary>
        public void ApplyFemaleDefaults()
        {
            bodyModel = "Superhero_Female_FullBody.fbx"; hairModel = "Hair_Buns.fbx";
            cloth = "cloth_ochre"; trim = "cloth_umber"; openFront = true; inner = "cloth_red";
            pants = "cloth_black"; skirt = "cloth_black"; belt = "sash_green"; shoes = "charcoal";
            ankleHem = true; flare = 1.3f; hat = false; armor = false;
            wrapHeight = 0.17f; beak = true; wrapColor = "cloth_black";
            wrapBands = new[]
            {
                new WrapBand(-0.025f, 0.02f, 1f, 1.04f, "cloth_black"),
                new WrapBand(0.02f, 0.05f, 1.04f, 0.95f, "cloth_black"),
                new WrapBand(0.05f, 0.08f, 0.95f, 0.05f, "cloth_black"),
            };
        }

        /// <summary>Tướng quân: võ sĩ khoác giáp vảy đồng, vạt giáp nâu sẫm.</summary>
        public void ApplyGeneralDefaults()
        {
            ApplyMaleDefaults();
            armor = true; skirt = "bronze_dark"; trim = "gold"; belt = "lacquer_red";
        }

        /// <summary>Thôn nữ: nữ hiệp đội nón lá (không có mỏ quạ để nón úp vừa).</summary>
        public void ApplyFemaleHatDefaults()
        {
            ApplyFemaleDefaults();
            hat = true; beak = false;
        }

        public const string PresetMale = "male", PresetFemale = "female", PresetGeneral = "general", PresetFemaleHat = "female_hat";

        public void ApplyPreset(string preset)
        {
            switch (preset)
            {
                case PresetFemale: ApplyFemaleDefaults(); break;
                case PresetGeneral: ApplyGeneralDefaults(); break;
                case PresetFemaleHat: ApplyFemaleHatDefaults(); break;
                case PresetMale: ApplyMaleDefaults(); break;
                default: throw new ArgumentException("Unknown costume preset " + preset);
            }
        }
    }
}
