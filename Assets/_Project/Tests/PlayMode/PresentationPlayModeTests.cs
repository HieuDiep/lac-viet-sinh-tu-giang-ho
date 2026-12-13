using System.Collections;
using LacViet.Input.Touch;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LacViet.Tests
{
    /// <summary>T-091/T-092: the new visuals never change what the controls or the camera do.</summary>
    public class PresentationPlayModeTests
    {
        private TestWorld _w;

        [SetUp]
        public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        [UnityTest] // TC-UI-01
        public IEnumerator TouchButton_CooldownAndDimming_AreVisualOnly()
        {
            var go = new GameObject("Btn", typeof(RectTransform));
            try
            {
                var frame = new GameObject("Frame", typeof(RectTransform)).AddComponent<Image>();
                var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                var glow = new GameObject("Glow", typeof(RectTransform)).AddComponent<Image>();
                var cd = new GameObject("Cd", typeof(RectTransform)).AddComponent<Image>();
                foreach (var g in new Graphic[] { frame, icon, glow, cd }) g.transform.SetParent(go.transform, false);
                var b = go.AddComponent<TouchButton>();
                b.SetupVisuals(frame, icon, glow, cd);

                b.SetCooldown(0.75f);
                b.SetAvailable(false);
                Assert.AreEqual(0.75f, cd.fillAmount, 1e-4f, "cool-down ring shows the remaining fraction");
                Assert.Less(icon.color.a, 1f, "icon dims while cooling down / unavailable");

                var ev = new PointerEventData(null) { pointerId = 3 };
                b.OnPointerDown(ev);
                Assert.IsTrue(b.Held, "a dimmed button still reports presses (gameplay decides, not the UI)");
                Assert.IsTrue(b.ConsumePress());
                Assert.IsFalse(b.ConsumePress(), "one press per touch");
                yield return null;
                yield return null;
                Assert.Less(go.transform.localScale.x, 1f, "pressed button shrinks (press feedback)");
                Assert.IsTrue(glow.enabled, "pressed button glows");

                b.OnPointerUp(ev);
                b.SetCooldown(0f);
                b.SetAvailable(true);
                Assert.IsFalse(b.Held);
                Assert.AreEqual(0f, cd.fillAmount, 1e-4f);
                Assert.AreEqual(1f, icon.color.a, 1e-4f);
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [UnityTest] // TC-UI-02
        public IEnumerator CameraShake_RotatesOnly_AndFadesOut()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            _w.Settle();
            var cam = _w.SpawnCamera(m.transform, out _);
            cam.SetAngles(0f, 10f);
            for (int i = 0; i < 30; i++) cam.Tick(Vector2.zero, TestWorld.Dt);
            Vector3 calmPos = cam.transform.position;
            Quaternion calmRot = cam.transform.rotation;

            cam.AddShake(3f, 0.3f);
            Assert.Greater(cam.ShakeAmplitude, 0f);
            float maxAngle = 0f;
            for (int i = 0; i < 10; i++)
            {
                cam.Tick(Vector2.zero, TestWorld.Dt);
                Assert.Less(Vector3.Distance(calmPos, cam.transform.position), 1e-3f, "shake never moves the camera (no clipping risk)");
                maxAngle = Mathf.Max(maxAngle, Quaternion.Angle(calmRot, cam.transform.rotation));
            }
            Assert.Greater(maxAngle, 0.05f, "view wobbles while shaking");
            Assert.Less(maxAngle, 6.5f, "shake stays small");
            for (int i = 0; i < 40; i++) cam.Tick(Vector2.zero, TestWorld.Dt);
            Assert.AreEqual(0f, cam.ShakeAmplitude, 1e-5f, "shake decays to zero");
            Assert.Less(Quaternion.Angle(calmRot, cam.transform.rotation), 1e-3f, "view returns to rest");
        }
    }
}
