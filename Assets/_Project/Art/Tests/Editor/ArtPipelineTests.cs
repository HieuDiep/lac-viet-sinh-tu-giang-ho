using System.Collections.Generic;
using System.Linq;
using LacViet.Art.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LacViet.Art.Tests
{
    /// <summary>
    /// Checks that the art pipeline imports correctly: shaders compile, in-house models stay inside
    /// the mobile triangle budget, the CC0 animation library has every clip gameplay needs and
    /// characters import as valid Humanoids.
    /// </summary>
    public class ArtPipelineTests
    {
        [TestCase(ArtPaths.LitShader)]
        [TestCase(ArtPaths.WaterShader)]
        [TestCase(ArtPaths.SkyShader)]
        public void Shader_ExistsAndIsSupported(string shaderName)
        {
            Shader s = Shader.Find(shaderName);
            Assert.IsNotNull(s, $"{shaderName} not found");
            Assert.IsTrue(s.isSupported, $"{shaderName} not supported on this graphics API");
            Assert.IsFalse(ShaderUtil.ShaderHasError(s), $"{shaderName} has compile errors");
        }

        // Budgets per Docs/ART_STYLE.md (in-house low-poly set), mirrored from Tools/artgen/test_artgen.py.
        // Ordered list: the first matching prefix wins, so specific names come before generic prefixes.
        private static readonly List<KeyValuePair<string, int>> Budgets = new()
        {
            new("Bamboo_Clump_A_LOD1", 2500), new("Bamboo_Clump_B_LOD1", 2500), new("Bamboo_Clump_C_LOD1", 2500),
            new("Karst_Arch", 4000), new("Pagoda_", 4000), new("Pier_", 1500), new("Bridge_", 1500),
            new("Rice_", 600), new("Boat_", 1500),
            new("Bamboo_", 12000), new("Karst_", 2000), new("House_", 3000), new("Pavilion_", 3000),
            new("Gate_", 3000), new("Prop_", 600),
        };

        [Test]
        public void GeneratedModels_AreInsideTriangleBudget()
        {
            string[] models = ArtSetup.FindModels(ArtPaths.Generated).ToArray();
            Assert.GreaterOrEqual(models.Length, 15, "expected 15 generated models");
            foreach (string path in models)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go, path);
                int tris = go.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f => f.sharedMesh != null)
                    .Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                KeyValuePair<string, int> budget = Budgets.FirstOrDefault(b => file.StartsWith(b.Key));
                Assert.IsNotNull(budget.Key, $"no budget for {file}");
                Assert.Greater(tris, 0, $"{file} has no triangles");
                Assert.LessOrEqual(tris, budget.Value, $"{file}: {tris} triangles > budget {budget.Value}");
            }
        }

        [Test]
        public void PaletteTexture_IsPointFilteredAndUncompressed()
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(ArtPaths.PaletteTexture);
            Assert.IsNotNull(ti);
            Assert.AreEqual(FilterMode.Point, ti.filterMode);
            Assert.IsFalse(ti.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression);
        }

        [Test]
        public void AnimationLibrary_HasEveryRequiredClip()
        {
            var missing = ArtPaths.RequiredClips.Where(c => ArtShowcaseBuilder.FindClip(c) == null).ToList();
            Assert.IsEmpty(missing, "missing clips: " + string.Join(", ", missing));
        }

        [Test]
        public void AnimationLibrary_LoopFlagsMatchNames()
        {
            AnimationClip idle = ArtShowcaseBuilder.FindClip("Idle_Loop");
            AnimationClip roll = ArtShowcaseBuilder.FindClip("Roll");
            Assert.IsNotNull(idle);
            Assert.IsNotNull(roll);
            Assert.IsTrue(idle.isLooping, "Idle_Loop should loop");
            Assert.IsFalse(roll.isLooping, "Roll should not loop");
        }

        [TestCase("Superhero_Male_FullBody.fbx")]
        [TestCase("Superhero_Female_FullBody.fbx")]
        public void Character_IsValidHumanoid(string file)
        {
            string path = ArtPaths.CharacterModels + file;
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            Assert.IsNotNull(mi, path);
            Assert.AreEqual(ModelImporterAnimationType.Human, mi.animationType);
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            Assert.IsNotNull(avatar, "no avatar");
            Assert.IsTrue(avatar.isValid && avatar.isHuman, "avatar is not a valid humanoid");
        }

        [Test]
        public void PostProfiles_HaveExpectedEffects()
        {
            const string dir = "Assets/_Project/Art/Settings/__Test/";
            try
            {
                ArtSetup.CreatePostProcessingProfiles(dir + "High.asset", dir + "Low.asset");
                var high = AssetDatabase.LoadAssetAtPath<VolumeProfile>(dir + "High.asset");
                var low = AssetDatabase.LoadAssetAtPath<VolumeProfile>(dir + "Low.asset");
                Assert.IsTrue(high.Has<Tonemapping>() && high.Has<ColorAdjustments>() && high.Has<Bloom>());
                Assert.IsTrue(low.Has<Tonemapping>() && low.Has<ColorAdjustments>());
                Assert.IsFalse(low.Has<Bloom>(), "low tier must not pay for bloom");
            }
            finally
            {
                AssetDatabase.DeleteAsset(dir.TrimEnd('/'));
            }
        }

        [TestCase("Armature|Idle_Loop", "Idle_Loop", true)]
        [TestCase("Sword_Attack", "Sword_Attack", false)]
        [TestCase("Armature|Sword_Idle", "Sword_Idle", true)]
        public void ClipNaming_StripsArmaturePrefix_AndDetectsLoops(string raw, string expected, bool loop)
        {
            string clean = ArtImportPostprocessor.CleanClipName(raw);
            Assert.AreEqual(expected, clean);
            Assert.AreEqual(loop, ArtImportPostprocessor.IsLoopClip(clean));
        }
    }
}
