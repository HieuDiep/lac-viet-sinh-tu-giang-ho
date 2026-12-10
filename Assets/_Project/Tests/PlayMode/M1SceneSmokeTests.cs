using System.Collections;
using LacViet.CameraSystem;
using LacViet.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    /// <summary>
    /// Loads the real M1 test scene (as shipped in builds) and checks the player stands on the floor,
    /// the camera follows it and the world geometry is renderable.
    /// </summary>
    public sealed class M1SceneSmokeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test/M1_Movement.unity";

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Leave an empty scene so later tests don't collide with the arena or its player.
            Scene empty = SceneManager.CreateScene("SmokeTestEmpty");
            SceneManager.SetActiveScene(empty);
            Scene m1 = SceneManager.GetSceneByPath(ScenePath);
            if (m1.IsValid() && m1.isLoaded) yield return SceneManager.UnloadSceneAsync(m1);
        }

        [UnityTest] // TC-M1-SMOKE
        public IEnumerator M1Scene_PlayerStandsOnFloor_CameraFollows_GeometryRenders()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("M1_Movement", LoadSceneMode.Single);
#endif
            var motor = Object.FindFirstObjectByType<CharacterMotor>();
            var cam = Object.FindFirstObjectByType<ThirdPersonCamera>();
            Assert.IsNotNull(motor, "scene must contain the player CharacterMotor");
            Assert.IsNotNull(cam, "scene must contain the ThirdPersonCamera");
            Vector3 spawn = motor.transform.position;

            float end = Time.time + 2f;
            while (Time.time < end) yield return null;

            Vector3 p = motor.transform.position;
            Debug.Log($"[Smoke] spawn {spawn} now {p} grounded {motor.IsGrounded} camera {cam.transform.position}");
            Assert.That(p.y, Is.GreaterThan(-0.1f), "player must not fall through the floor");
            Assert.IsTrue(motor.IsGrounded, "player should be grounded after spawning");
            Assert.That(Vector3.Distance(cam.transform.position, p), Is.LessThan(8f), "camera must stay near the player");

            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            Assert.That(renderers.Length, Is.GreaterThan(10), "arena geometry should exist");
            foreach (var r in renderers)
            {
                Assert.IsTrue(r.enabled && r.gameObject.activeInHierarchy, $"{r.name} should be visible");
                Assert.IsNotNull(r.sharedMaterial, $"{r.name} has no material");
                Assert.IsTrue(r.sharedMaterial.shader.isSupported, $"{r.name} shader {r.sharedMaterial.shader.name} unsupported");
            }

            var camera = cam.GetComponent<Camera>();
            Assert.IsNotNull(camera);
            Vector3 vp = camera.WorldToViewportPoint(p + Vector3.up);
            Assert.IsTrue(vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f,
                $"player should be on screen, viewport {vp}");
        }
    }
}
