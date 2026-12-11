using System.Collections;
using System.Collections.Generic;
using LacViet.Combat;
using LacViet.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    public class ArenaMatchPlayModeTests
    {
        private M2TestWorld _w;
        private TestCharacter _player;
        private List<Fighter> _bots;
        private ArenaMatch _match;

        [SetUp]
        public void SetUp()
        {
            _w = new M2TestWorld();
            _w.Ground();
            _player = _w.SpawnFighter("Player", Vector3.zero, 0f);
            _bots = new List<Fighter>
            {
                _w.SpawnFighter("B1", new Vector3(10f, 0f, 0f), 0f).Fighter,
                _w.SpawnFighter("B2", new Vector3(-10f, 0f, 0f), 0f).Fighter,
            };
            var go = _w.Track(new GameObject("ArenaMatch"));
            _match = go.AddComponent<ArenaMatch>();
            _match.Setup(_player.Fighter, _bots, null);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            _w.Dispose();
        }

        [UnityTest] // TC-M2-30
        public IEnumerator DefeatingAllOpponents_ShowsVictoryPanel()
        {
            yield return null;
            Assert.IsFalse(_match.ResultPanel.activeSelf, "panel hidden while playing");
            foreach (var b in _bots) b.ApplyEnvironmentDamage(100000f);
            yield return null;
            yield return null;
            Assert.AreEqual(MatchOutcome.Victory, _match.Rules.Outcome);
            Assert.IsTrue(_match.ResultPanel.activeInHierarchy, "victory panel with replay button shown");
        }

        [UnityTest] // TC-M2-31
        public IEnumerator PlayerFalling_ShowsDefeat_AndBotsDoNotRespawn()
        {
            yield return null;
            _bots[0].ApplyEnvironmentDamage(100000f);
            _player.Fighter.ApplyEnvironmentDamage(100000f);
            yield return null;
            yield return null;
            Assert.AreEqual(MatchOutcome.Defeat, _match.Rules.Outcome);
            Assert.AreEqual(1, _match.Rules.Defeated);
            Assert.IsTrue(_match.ResultPanel.activeInHierarchy);
        }
    }
}
