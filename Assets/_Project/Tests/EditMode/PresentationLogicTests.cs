using LacViet.Input.Touch;
using LacViet.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    /// <summary>T-091 touch layout and T-094 graphics tiers.</summary>
    public class PresentationLogicTests
    {
        [Test] // TC-UI-03
        public void TouchLayout_AttackIsBiggest_AndNoButtonsOverlap()
        {
            foreach (TouchLayout.Slot s in TouchLayout.All)
                if (s.Name != TouchLayout.Attack.Name) Assert.Less(s.Size, TouchLayout.Attack.Size, s.Name + " smaller than attack");

            for (int i = 0; i < TouchLayout.All.Length; i++)
            for (int j = i + 1; j < TouchLayout.All.Length; j++)
            {
                TouchLayout.Slot a = TouchLayout.All[i], b = TouchLayout.All[j];
                float gap = Vector2.Distance(a.FromBottomRight, b.FromBottomRight) - (a.Size + b.Size) / 2f;
                Assert.GreaterOrEqual(gap, 8f, $"{a.Name} and {b.Name} too close ({gap:0} px)");
            }
        }

        [Test] // TC-UI-04
        public void TouchLayout_AllButtonsOnScreen_InRightHalf_TouchSized()
        {
            foreach (TouchLayout.Slot s in TouchLayout.All)
            {
                float r = s.Size / 2f;
                Assert.LessOrEqual(s.FromBottomRight.x + r, -20f, s.Name + " clear of the right edge");
                Assert.GreaterOrEqual(s.FromBottomRight.y - r, 20f, s.Name + " clear of the bottom edge");
                Assert.Greater(s.FromBottomRight.x - r, -960f, s.Name + " stays in the right half (left thumb is the joystick)");
                Assert.GreaterOrEqual(s.Size, 88f, s.Name + " at least 88 px (touch target)");
            }
        }

        [Test] // TC-UI-05
        public void GraphicsTiers_AreOrdered_AndRenderScaleClamped()
        {
            TierSettings low = TierSettings.For(GraphicsTier.Low);
            TierSettings mid = TierSettings.For(GraphicsTier.Medium);
            TierSettings high = TierSettings.For(GraphicsTier.High);
            Assert.Less(low.TargetHeight, mid.TargetHeight);
            Assert.Less(mid.TargetHeight, high.TargetHeight);
            Assert.LessOrEqual(low.Msaa, mid.Msaa);
            Assert.LessOrEqual(mid.Msaa, high.Msaa);
            Assert.Less(low.ShadowDistance, high.ShadowDistance);
            Assert.AreEqual(30, low.TargetFps);
            Assert.AreEqual(60, mid.TargetFps);
            // iPhone landscape (Safari) reports ~1170 px tall at DPR 3: Medium renders ~720 lines.
            Assert.AreEqual(720f / 1170f, mid.RenderScale(1170), 1e-4f);
            Assert.AreEqual(1f, high.RenderScale(720), 1e-4f, "never upscale above native");
            Assert.AreEqual(0.4f, low.RenderScale(4000), 1e-4f, "clamped at 0.4");
        }
    }
}
