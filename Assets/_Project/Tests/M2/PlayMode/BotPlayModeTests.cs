using System.Collections;
using LacViet.AI;
using LacViet.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    public class BotPlayModeTests
    {
        private M2TestWorld _w;

        [SetUp]
        public void SetUp() => _w = new M2TestWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        [UnityTest] // TC-M2-14
        public IEnumerator Bot_ApproachesAndDamagesEnemy()
        {
            _w.Ground();
            var dummy = _w.SpawnFighter("Dummy", new Vector3(0f, 0f, 8f), 180f);
            var bot = _w.SpawnBot("Bot", new Vector3(0f, 0.05f, 0f), _w.BotConfig(BotDifficulty.Normal), 1, new[] { _w.Sword });
            yield return null;

            _w.Step(1);
            Assert.AreSame(dummy.Fighter, bot.Bot.Target, "sees the enemy at once. " + bot.Bot.DescribePerception());
            _w.StepSeconds(15f);
            // Target becomes null once the dummy dies, so check the damage instead of the target.
            Assert.Less(dummy.Fighter.Health.Current, _w.Combat.maxHealth, "bot dealt damage within 15 s. " + bot.Bot.DescribePerception());
            Assert.Less(dummy.Fighter.Health.Current, _w.Combat.maxHealth, "bot dealt damage within 15 s");
        }

        [UnityTest] // TC-M2-15
        public IEnumerator Bot_Alone_NeverStandsStillBeyondLimit()
        {
            _w.Ground();
            var cfg = _w.BotConfig(BotDifficulty.Normal);
            var bot = _w.SpawnBot("Bot", new Vector3(0f, 0.05f, 0f), cfg, 2);
            yield return null;

            float stillFor = 0f, maxStill = 0f, travelled = 0f;
            Vector3 last = bot.Go.transform.position;
            int ticks = Mathf.CeilToInt(30f / M2TestWorld.Dt);
            for (int i = 0; i < ticks; i++)
            {
                _w.Step(1);
                Vector3 p = bot.Go.transform.position;
                Vector3 d = p - last;
                d.y = 0f;
                last = p;
                travelled += d.magnitude;
                float speed = d.magnitude / M2TestWorld.Dt;
                stillFor = speed < cfg.stuckSpeedThreshold ? stillFor + M2TestWorld.Dt : 0f;
                maxStill = Mathf.Max(maxStill, stillFor);
            }
            Assert.Less(maxStill, cfg.maxIdleSeconds + 0.5f, "longest time standing still (incl. motor acceleration)");
            Assert.Greater(travelled, 20f, "keeps exploring");
        }

        [UnityTest] // TC-M2-16
        public IEnumerator Bot_Unarmed_PicksUpNearbyWeapon()
        {
            _w.Ground();
            var bot = _w.SpawnBot("Bot", new Vector3(0f, 0.05f, 0f), _w.BotConfig(BotDifficulty.Normal), 3);
            _w.Pickup(_w.Sword, new Vector3(5f, 0f, 2f));
            yield return null;

            _w.StepSeconds(8f);
            Assert.IsTrue(bot.Fighter.HasWeapon);
            Assert.AreSame(_w.Sword, bot.Fighter.Weapon);
        }

        [UnityTest] // TC-M2-17
        public IEnumerator Bot_GetsAroundLowWall()
        {
            _w.Ground();
            // 0.8 m wall: too high to step over, low enough to see over.
            _w.Box("LowWall", new Vector3(0f, 0.4f, 0f), new Vector3(5f, 0.8f, 0.4f));
            var dummy = _w.SpawnFighter("Dummy", new Vector3(0f, 0f, 5f), 180f);
            var bot = _w.SpawnBot("Bot", new Vector3(0f, 0.05f, -5f), _w.BotConfig(BotDifficulty.Normal), 4, new[] { _w.Sword });
            yield return null;

            _w.StepSeconds(20f);
            Assert.Less(dummy.Fighter.Health.Current, _w.Combat.maxHealth, "bot found a way past the wall and attacked. " + bot.Bot.DescribePerception());
        }

        [UnityTest] // TC-M2-18
        public IEnumerator TwoBots_FightEachOther_UntilOneFalls()
        {
            _w.Ground();
            var a = _w.SpawnBot("BotA", new Vector3(-4f, 0.05f, 0f), _w.BotConfig(BotDifficulty.Hard), 5, new[] { _w.Sword });
            var b = _w.SpawnBot("BotB", new Vector3(4f, 0.05f, 0f), _w.BotConfig(BotDifficulty.Easy), 6, new[] { _w.Sword });
            yield return null;

            var ra = Record(a.Fighter);
            var rb = Record(b.Fighter);
            float t = 0f;
            while (a.Fighter.IsAlive && b.Fighter.IsAlive && t < 90f)
            {
                _w.Step(30);
                t += 30 * M2TestWorld.Dt;
            }
            Assert.IsTrue(!a.Fighter.IsAlive || !b.Fighter.IsAlive,
                $"no winner after {t:F0} s. A hp={a.Fighter.Health.Current} B hp={b.Fighter.Health.Current}.\nA {ra}\nB {rb}\nA: {a.Bot.DescribePerception()}\nA hit query: {a.Fighter.DescribeHitQuery()}\nB hit query: {b.Fighter.DescribeHitQuery()}");
        }

        /// <summary>Counts what a fighter did and suffered (diagnostics for failure messages).</summary>
        private sealed class FightRecord
        {
            public int Attacks, ActiveFrames;
            public readonly System.Collections.Generic.Dictionary<LacViet.Core.DamageResult, int> Dealt = new System.Collections.Generic.Dictionary<LacViet.Core.DamageResult, int>();
            public readonly System.Collections.Generic.Dictionary<LacViet.Core.DamageResult, int> Taken = new System.Collections.Generic.Dictionary<LacViet.Core.DamageResult, int>();

            public override string ToString()
            {
                var sb = new System.Text.StringBuilder($"attacks={Attacks} activeBegan={ActiveFrames} dealt:");
                foreach (var kv in Dealt) sb.Append($" {kv.Key}={kv.Value}");
                sb.Append(" taken:");
                foreach (var kv in Taken) sb.Append($" {kv.Key}={kv.Value}");
                return sb.ToString();
            }
        }

        private static FightRecord Record(Fighter f)
        {
            var r = new FightRecord();
            f.AttackStarted += (a, i, h) => r.Attacks++;
            f.AttackActiveBegan += () => r.ActiveFrames++;
            f.HitLanded += (t, res) => r.Dealt[res] = (r.Dealt.TryGetValue(res, out int n) ? n : 0) + 1;
            f.DamageTaken += o => r.Taken[o.Result] = (r.Taken.TryGetValue(o.Result, out int n) ? n : 0) + 1;
            return r;
        }
    }
}
