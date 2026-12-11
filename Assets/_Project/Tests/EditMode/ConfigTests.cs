using LacViet.CameraSystem;
using LacViet.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LacViet.Tests
{
    public class ConfigTests
    {
        [Test]
        public void MovementConfig_DefaultsAreValid()
        {
            var c = ScriptableObject.CreateInstance<MovementConfig>();
            CollectionAssert.IsEmpty(c.Validate());
            Object.DestroyImmediate(c);
        }

        [Test]
        public void MovementConfig_DetectsBadValues()
        {
            var c = ScriptableObject.CreateInstance<MovementConfig>();
            c.sprintSpeed = c.walkSpeed - 1f;
            c.dodgeInvulnerableEnd = c.dodgeDuration + 1f;
            c.radius = c.height;
            var errors = c.Validate();
            Assert.That(errors.Count, Is.GreaterThanOrEqualTo(3));
            Object.DestroyImmediate(c);
        }

        [Test]
        public void CameraConfig_DefaultsAreValid()
        {
            var c = ScriptableObject.CreateInstance<CameraConfig>();
            CollectionAssert.IsEmpty(c.Validate());
            Object.DestroyImmediate(c);
        }

        [Test]
        public void ProjectConfigAssets_IfPresent_AreValid()
        {
            // Assets created by the M1 scene builder; validates whatever designers have tuned them to.
            foreach (string guid in AssetDatabase.FindAssets("t:MovementConfig", new[] { "Assets/_Project" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<MovementConfig>(AssetDatabase.GUIDToAssetPath(guid));
                CollectionAssert.IsEmpty(c.Validate(), AssetDatabase.GUIDToAssetPath(guid));
            }
            foreach (string guid in AssetDatabase.FindAssets("t:CameraConfig", new[] { "Assets/_Project" }))
            {
                var c = AssetDatabase.LoadAssetAtPath<CameraConfig>(AssetDatabase.GUIDToAssetPath(guid));
                CollectionAssert.IsEmpty(c.Validate(), AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        [Test]
        public void OrbitMath_ClampsPitchAndWrapsYaw()
        {
            Assert.AreEqual(70f, OrbitMath.ClampPitch(120f, -35f, 70f));
            Assert.AreEqual(-35f, OrbitMath.ClampPitch(-90f, -35f, 70f));
            Assert.AreEqual(10f, OrbitMath.WrapYaw(370f), 1e-4f);
            Assert.AreEqual(350f, OrbitMath.WrapYaw(-10f), 1e-4f);
        }

        [Test]
        public void OrbitMath_DesiredPosition_IsBehindPivotAtDistance()
        {
            Vector3 pivot = new Vector3(1f, 2f, 3f);
            Vector3 p = OrbitMath.DesiredPosition(pivot, 0f, 0f, 4f, 0f);
            Assert.That(Vector3.Distance(p, pivot + new Vector3(0f, 0f, -4f)), Is.LessThan(1e-4f));
            Vector3 p90 = OrbitMath.DesiredPosition(pivot, 90f, 0f, 4f, 0f);
            Assert.That(Vector3.Distance(p90, pivot + new Vector3(-4f, 0f, 0f)), Is.LessThan(1e-4f));
        }
    }
}
