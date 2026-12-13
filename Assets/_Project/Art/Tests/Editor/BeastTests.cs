using System.Linq;
using LacViet.Art.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LacViet.Art.Tests
{
    /// <summary>T-046: generated low-poly beasts and their procedural rig.</summary>
    public sealed class BeastTests
    {
        private static System.Collections.Generic.IEnumerable<string> Ids => BeastBuilder.Beasts.Select(b => b.id);

        [TestCaseSource(nameof(Ids))]
        public void Beast_BuildsOneSkinnedMeshWithinBudget(string id)
        {
            var entry = BeastBuilder.Beasts.First(b => b.id == id);
            GameObject go = BeastBuilder.Create(id, entry.build, out Mesh mesh);
            try
            {
                var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual(1, smrs.Length, "one renderer = one draw call");
                int tris = mesh.triangles.Length / 3;
                Assert.Greater(tris, 200, id + " is suspiciously small");
                Assert.Less(tris, entry.maxTriangles, id + " over its triangle budget");
                Assert.IsTrue(smrs[0].bones.All(b => b != null));
                Assert.AreEqual(smrs[0].bones.Length, mesh.bindposes.Length);
                foreach (BoneWeight w in mesh.boneWeights)
                {
                    // rigid parts weigh 1 on one bone; trunks and serpent skin blend two bones across a joint
                    Assert.That(w.boneIndex0, Is.InRange(0, mesh.bindposes.Length - 1));
                    Assert.That(w.boneIndex1, Is.InRange(0, mesh.bindposes.Length - 1));
                    Assert.AreEqual(1f, w.weight0 + w.weight1 + w.weight2 + w.weight3, 1e-4f);
                    Assert.GreaterOrEqual(w.weight0, w.weight1, "weights must be sorted");
                }
                foreach (Vector2 t in mesh.uv)
                {
                    float c = t.x * PaletteSwatches.Grid - 0.5f, d = t.y * PaletteSwatches.Grid - 0.5f;
                    Assert.AreEqual(Mathf.Round(c), c, 1e-4f);
                    Assert.AreEqual(Mathf.Round(d), d, 1e-4f);
                }
                // stands on the ground: lowest point near y = 0, nothing far below it
                if (!id.StartsWith("Boss")) // the water boss sits half under the surface
                    Assert.That(mesh.bounds.min.y, Is.InRange(-0.08f, 0.12f), id + " floats or sinks");
                var rig = go.GetComponent<BeastRig>();
                Assert.IsNotNull(rig);
                Assert.IsNotNull(rig.head, id + " has no head bone");
                if (rig.kind == BeastRig.Kind.Quadruped)
                {
                    Assert.AreEqual(4, rig.legUpper.Length);
                    Assert.IsTrue(rig.legUpper.Concat(rig.legLower).All(b => b != null));
                }
                else
                {
                    Assert.Greater(rig.spine.Length, 8);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(mesh);
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Rig_MovesWhenWalking_AndDies(string id)
        {
            var entry = BeastBuilder.Beasts.First(b => b.id == id);
            GameObject go = BeastBuilder.Create(id, entry.build, out Mesh mesh);
            try
            {
                var rig = go.GetComponent<BeastRig>();
                Transform probe = rig.kind == BeastRig.Kind.Quadruped ? rig.legUpper[0] : rig.spine[rig.spine.Length / 2];
                Quaternion rest = probe.localRotation;
                rig.SpeedOverride = rig.maxSpeed * 0.5f;
                for (int i = 0; i < 30; i++) rig.Tick(1f / 60f);
                Assert.Greater(Quaternion.Angle(rest, probe.localRotation), 2f, "gait does not move the " + probe.name);
                Assert.Greater(rig.Speed, 0.1f);

                rig.Attack();
                Assert.IsTrue(rig.IsAttacking);
                for (int i = 0; i < 120; i++) rig.Tick(1f / 60f);
                Assert.IsFalse(rig.IsAttacking, "attack never ends");

                rig.Die();
                for (int i = 0; i < 240; i++) rig.Tick(1f / 60f);
                Assert.IsTrue(rig.IsDead);
                foreach (Transform t in go.GetComponentsInChildren<Transform>())
                    Assert.IsFalse(float.IsNaN(t.position.x) || float.IsNaN(t.rotation.x), "NaN in " + t.name);

                rig.Revive();
                Assert.IsFalse(rig.IsDead);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void LegPose_TrotPairsAreOpposite()
        {
            Vector2 a = BeastRig.LegPose(0.7f, 0f, 1f, 30f, 40f);
            Vector2 b = BeastRig.LegPose(0.7f, Mathf.PI, 1f, 30f, 40f);
            Assert.AreEqual(-a.x, b.x, 1e-4f);
            Assert.AreEqual(Vector2.zero, BeastRig.LegPose(1.3f, 0f, 0f, 30f, 40f), "idle legs must rest");
        }

        [Test]
        public void Prefabs_AreBuilt()
        {
            foreach (string id in Ids)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeastBuilder.PrefabPath(id));
                Assert.IsNotNull(prefab, $"{id}.prefab missing: run LacViet/Beasts/Build Beasts");
                var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr.sharedMesh, id + ": mesh missing");
                Assert.IsNotNull(smr.sharedMaterial, id + ": material missing");
                Assert.IsNotNull(prefab.GetComponent<BeastRig>());
            }
        }
    }
}
