using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LacViet.Art.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LacViet.Art.Tests
{
    /// <summary>T-042: generated Vietnamese costumes.</summary>
    public sealed class CostumeTests
    {
        private static CostumeSpec Spec(string preset)
        {
            var s = ScriptableObject.CreateInstance<CostumeSpec>();
            s.name = "Test_" + preset;
            s.ApplyPreset(preset);
            return s;
        }

        private static readonly string[] Presets =
            { CostumeSpec.PresetMale, CostumeSpec.PresetFemale, CostumeSpec.PresetGeneral, CostumeSpec.PresetFemaleHat };

        [Test]
        public void PaletteSwatches_MatchPythonPalette()
        {
            string py = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Tools", "artgen", "palette.py"));
            var names = Regex.Matches(py, "\\(\"([a-z_]+)\", \"#[0-9a-fA-F]{6}\"\\)").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            CollectionAssert.AreEqual(names, PaletteSwatches.Names, "PaletteSwatches.Names must follow SWATCHES in Tools/artgen/palette.py");
            Assert.AreEqual(new Vector2(0.0625f, 0.9375f), PaletteSwatches.UV("bamboo_dark"));
        }

        [Test]
        public void DefaultSpecs_UseOnlyPaletteColours()
        {
            foreach (string preset in Presets)
            {
                CostumeSpec s = Spec(preset);
                foreach (string c in new[] { s.cloth, s.trim, s.inner, s.pants, s.skirt, s.belt, s.shoes, s.wrapColor, s.armorColor, s.armorShade, s.armorTrim }
                                         .Concat(s.wrapBands.Select(b => b.color)))
                    Assert.IsTrue(PaletteSwatches.Contains(c), $"{s.name}: '{c}' is not a palette swatch");
                Object.DestroyImmediate(s);
            }
        }

        [Test]
        public void MakeWeight_IsSortedAndNormalised()
        {
            BoneWeight w = CostumeMeshGenerator.MakeWeight(new[] { 1, 2, 3, 1 }, new[] { 0.2f, 0.6f, 0.2f, 0f });
            Assert.AreEqual(2, w.boneIndex0);
            Assert.GreaterOrEqual(w.weight0, w.weight1);
            Assert.GreaterOrEqual(w.weight1, w.weight2);
            Assert.AreEqual(1f, w.weight0 + w.weight1 + w.weight2 + w.weight3, 1e-5f);
        }

        [TestCase(CostumeSpec.PresetMale)]
        [TestCase(CostumeSpec.PresetFemale)]
        [TestCase(CostumeSpec.PresetGeneral)]
        [TestCase(CostumeSpec.PresetFemaleHat)]
        public void Generator_BuildsEveryPieceWithinBudget(string preset)
        {
            CostumeSpec spec = Spec(preset);
            CostumeMeshGenerator.Result r = CostumeBuilder.Generate(spec);
            try
            {
                var pieces = new System.Collections.Generic.List<string> { "Pants", "Shoes", "Tunic", "Collar", "Cuffs", "Skirt", "HeadWrap" };
                if (spec.armor) pieces.Add("Armor");
                if (spec.hat) pieces.Add("Hat");
                foreach (string piece in pieces)
                {
                    Assert.IsTrue(r.PieceTriangles.TryGetValue(piece, out int n), piece + " missing");
                    Assert.Greater(n, 0, piece + " is empty");
                }
                int tris = r.Mesh.triangles.Length / 3;
                Assert.Less(tris, 15000, "costume over the mobile triangle budget");
                Assert.AreEqual(r.Mesh.vertexCount, r.Mesh.boneWeights.Length);

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.CharacterModels + spec.bodyModel);
                SkinnedMeshRenderer body = CostumeBuilder.FindBody(model);
                int boneCount = body.bones.Length;
                foreach (BoneWeight w in r.Mesh.boneWeights)
                {
                    Assert.That(w.boneIndex0, Is.InRange(0, boneCount - 1));
                    Assert.AreEqual(1f, w.weight0 + w.weight1 + w.weight2 + w.weight3, 1e-3f);
                }
                Assert.AreEqual(body.sharedMesh.bindposes.Length, r.Mesh.bindposes.Length);

                // the costume hugs the body: its bounds stay close to the body's (no exploded vertices)
                Bounds bb = body.sharedMesh.bounds, cb = r.Mesh.bounds;
                bb.Expand(bb.size.magnitude * 0.25f);
                Assert.IsTrue(bb.Contains(cb.min) && bb.Contains(cb.max), $"costume bounds {cb} escape body bounds {bb}");

                // every UV sits on a swatch centre of the palette atlas
                foreach (Vector2 t in r.Mesh.uv)
                {
                    float c = t.x * PaletteSwatches.Grid - 0.5f, d = t.y * PaletteSwatches.Grid - 0.5f;
                    Assert.AreEqual(Mathf.Round(c), c, 1e-4f);
                    Assert.AreEqual(Mathf.Round(d), d, 1e-4f);
                }
            }
            finally
            {
                Object.DestroyImmediate(r.Mesh);
                Object.DestroyImmediate(spec);
            }
        }

        [Test]
        public void Prefabs_AreBuiltWithCostumeAndHair()
        {
            foreach (var (id, _) in CostumeBuilder.Characters)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CostumeBuilder.PrefabPath(id));
                Assert.IsNotNull(prefab, $"{id}.prefab missing: run LacViet/Characters/Build Vietnamese Costumes");
                var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var costume = renderers.FirstOrDefault(r => r.name == "Costume");
                Assert.IsNotNull(costume, id + ": no Costume renderer");
                Assert.IsNotNull(costume.sharedMesh, id + ": costume mesh missing");
                Assert.IsTrue(costume.bones.All(b => b != null), id + ": costume has unbound bones");
                Assert.IsTrue(renderers.Any(r => r.name.StartsWith("Hair_")), id + ": no hair");
                Assert.IsNotNull(prefab.GetComponentInChildren<Animator>(true), id + ": no Animator (humanoid avatar needed)");
            }
        }
    }
}
