using LacViet.Network;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    /// <summary>TC-M5-01..08: pure multiplayer logic (input packing, ordering, presses, join rules, spawns, launch args).</summary>
    public sealed class NetworkLogicTests
    {
        [Test]
        public void Axis_Quantization_RoundTripsWithinOneStep()
        {
            for (float v = -1f; v <= 1f; v += 0.05f)
                Assert.That(NetInputCodec.DequantizeAxis(NetInputCodec.QuantizeAxis(v)), Is.EqualTo(v).Within(1f / 127f));
            Assert.AreEqual(127, NetInputCodec.QuantizeAxis(5f));
            Assert.AreEqual(-127, NetInputCodec.QuantizeAxis(-5f));
        }

        [Test]
        public void Yaw_Quantization_WrapsAndIsPrecise()
        {
            Assert.That(NetInputCodec.DequantizeYaw(NetInputCodec.QuantizeYaw(123.4f)), Is.EqualTo(123.4f).Within(0.01f));
            Assert.That(NetInputCodec.DequantizeYaw(NetInputCodec.QuantizeYaw(-90f)), Is.EqualTo(270f).Within(0.01f));
            Assert.That(NetInputCodec.DequantizeYaw(NetInputCodec.QuantizeYaw(360f)), Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void Sequence_IsNewer_HandlesWrapAround()
        {
            Assert.IsTrue(NetInputCodec.IsNewer(2, 1));
            Assert.IsFalse(NetInputCodec.IsNewer(1, 2));
            Assert.IsFalse(NetInputCodec.IsNewer(5, 5));
            Assert.IsTrue(NetInputCodec.IsNewer(3, uint.MaxValue - 2));
        }

        [Test]
        public void PressCounter_FiresOncePerChange_IncludingByteWrap()
        {
            byte consumed = 254;
            Assert.IsFalse(NetInputCodec.ConsumePress(ref consumed, 254));
            Assert.IsTrue(NetInputCodec.ConsumePress(ref consumed, 255));
            Assert.IsFalse(NetInputCodec.ConsumePress(ref consumed, 255));
            Assert.IsTrue(NetInputCodec.ConsumePress(ref consumed, 0));
        }

        [Test]
        public void Collector_CountsPressesBetweenTicks_AndPacksHeldButtons()
        {
            var c = new NetInputCollector();
            NetInputFrame f0 = c.NextFrame();
            c.AddPresses(jump: true, dodge: false, light: true, heavy: false, switchWeapon: false);
            c.AddPresses(jump: false, dodge: true, light: true, heavy: false, switchWeapon: true);
            c.Move = new Vector2(3f, 4f); // clamped to unit length
            c.Sprint = true;
            c.Block = true;
            c.ViewYaw = 90f;
            NetInputFrame f1 = c.NextFrame();

            Assert.AreEqual(f0.Sequence + 1, f1.Sequence);
            Assert.AreEqual(1, (byte)(f1.JumpCount - f0.JumpCount));
            Assert.AreEqual(1, (byte)(f1.DodgeCount - f0.DodgeCount));
            Assert.AreEqual(2, (byte)(f1.LightCount - f0.LightCount));
            Assert.AreEqual(1, (byte)(f1.SwitchCount - f0.SwitchCount));
            Assert.AreEqual(NetButtons.Sprint | NetButtons.Block, f1.Held);
            Vector2 m = NetInputCodec.DecodeMove(f1.MoveX, f1.MoveY);
            Assert.That(m.magnitude, Is.EqualTo(1f).Within(0.02f));
            Assert.That(m.x, Is.EqualTo(0.6f).Within(0.02f));
            Assert.That(NetInputCodec.DequantizeYaw(f1.ViewYaw), Is.EqualTo(90f).Within(0.01f));
        }

        [Test]
        public void InputSource_FirstFrameIsBaseline_PressLastsOneStep_OldFramesIgnored()
        {
            var go = new GameObject("NetInputTest");
            var view = new GameObject("View").transform;
            view.SetParent(go.transform);
            try
            {
                var src = go.AddComponent<NetworkInputSource>();
                src.Setup(view);
                var c = new NetInputCollector();
                c.AddPresses(true, false, true, false, false); // pressed before spawning: must not replay
                Assert.IsTrue(src.Submit(c.NextFrame()));
                src.Step();
                Assert.IsFalse(src.JumpPressed);
                Assert.IsFalse(src.AttackPressed);

                c.AddPresses(false, false, true, false, false);
                c.Move = new Vector2(0f, 1f);
                c.ViewYaw = 45f;
                NetInputFrame f2 = c.NextFrame();
                Assert.IsTrue(src.Submit(f2));
                src.Step();
                Assert.IsTrue(src.AttackPressed);
                Assert.IsFalse(src.JumpPressed);
                Assert.That(src.Move.y, Is.EqualTo(1f).Within(0.01f));
                Assert.That(view.eulerAngles.y, Is.EqualTo(45f).Within(0.05f));

                src.Step(); // same frame again: the press must not repeat
                Assert.IsFalse(src.AttackPressed);

                var stale = f2;
                stale.Sequence = f2.Sequence - 1;
                stale.LightCount++;
                Assert.IsFalse(src.Submit(stale));
                src.Step();
                Assert.IsFalse(src.AttackPressed);

                src.Clear();
                src.Step();
                Assert.AreEqual(Vector2.zero, src.Move);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MatchRules_CanJoin_RespectsMaxPlayers()
        {
            Assert.IsTrue(MatchRules.CanJoin(0, 4));
            Assert.IsTrue(MatchRules.CanJoin(3, 4));
            Assert.IsFalse(MatchRules.CanJoin(4, 4));
            Assert.IsFalse(MatchRules.CanJoin(0, 0));
        }

        [Test]
        public void MatchRules_PickSpawn_FarthestFromOthers_OrFallbackOrder()
        {
            var spawns = new[] { new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(20, 0, 0) };
            Assert.AreEqual(1, MatchRules.PickSpawn(spawns, null, 0, 1));
            Assert.AreEqual(1, MatchRules.PickSpawn(spawns, null, 0, 4));
            Assert.AreEqual(2, MatchRules.PickSpawn(spawns, new[] { new Vector3(1, 0, 0) }, 1, 0));
            Assert.AreEqual(0, MatchRules.PickSpawn(spawns, new[] { new Vector3(19, 0, 0) }, 1, 0));
            Assert.AreEqual(-1, MatchRules.PickSpawn(new Vector3[0], null, 0, 0));
        }

        [Test]
        public void LaunchArgs_ParseTestAndServerFlags()
        {
            MpLaunchArgs a = MpLaunchArgs.Parse(new[]
            {
                "LacViet.exe", "-batchmode", "-mpMode", "relayjoin", "-mpCodeFile", "c.txt", "-mpBot",
                "-mpQuitAfter", "90", "-mpLog", "x.log", "-mpProfile", "p2", "-mpPort", "7788", "-mpCode", "ab12",
            });
            Assert.AreEqual(MpLaunchMode.RelayJoin, a.Mode);
            Assert.AreEqual("c.txt", a.CodeFile);
            Assert.IsTrue(a.Bot);
            Assert.AreEqual(90f, a.QuitAfter);
            Assert.AreEqual("x.log", a.LogPath);
            Assert.AreEqual("p2", a.Profile);
            Assert.AreEqual(7788, a.Port);
            Assert.AreEqual("AB12", a.Code);
            Assert.IsTrue(a.IsAutomated);

            MpLaunchArgs none = MpLaunchArgs.Parse(new[] { "LacViet.exe" });
            Assert.AreEqual(MpLaunchMode.Menu, none.Mode);
            Assert.IsFalse(none.IsAutomated);
            Assert.AreEqual(MpLaunchMode.Menu, MpLaunchArgs.Parse(new[] { "-mpMode", "bogus" }).Mode);
        }
    }
}
