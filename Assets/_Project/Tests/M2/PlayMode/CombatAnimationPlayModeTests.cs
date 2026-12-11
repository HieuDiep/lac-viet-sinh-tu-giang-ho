using System.Collections;
using LacViet.AI;
using LacViet.Combat;
using LacViet.Core;
using LacViet.Gameplay;
using LacViet.Player;
using LacViet.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    /// <summary>
    /// Loads the generated M2_Combat scene (run M2SceneBuilder first) and checks that the player and bots use the real
    /// Quaternius character with Fighter.controller, and that combat events drive the right animation states without
    /// getting stuck (TC-M2-25..27).
    /// </summary>
    public sealed class CombatAnimationPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test/M2_Combat.unity";
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Attack0 = Animator.StringToHash("Base Layer.Attack0");
        private static readonly int Punch0 = Animator.StringToHash("Base Layer.Punch0");
        private static readonly int Hit = Animator.StringToHash("Base Layer.Hit");
        private static readonly int Death = Animator.StringToHash("Base Layer.Death");

        private Fighter _player;
        private Animator _animator;
        private ScriptedActions _actions;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("M2_Combat", LoadSceneMode.Single);
#endif
            GameObject player = GameObject.Find("Player");
            Assert.IsNotNull(player, "M2 scene must contain the Player");
            _player = player.GetComponent<Fighter>();
            Assert.IsNotNull(_player);
            _animator = player.GetComponent<FighterAnimatorBridge>().Animator;
            Assert.IsNotNull(_animator, "FighterAnimatorBridge must reference the character Animator");
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // batchmode has no visible camera

            // Keep the bots out of these tests: they would walk over and fight.
            foreach (BotController bot in Object.FindObjectsByType<BotController>(FindObjectsSortMode.None))
                bot.gameObject.SetActive(false);

            _actions = new ScriptedActions { AimDirection = player.transform.forward };
            _player.Setup(_player.Config, _player.UnarmedWeapon, _actions);
            yield return WaitSeconds(0.3f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene empty = SceneManager.CreateScene("CombatAnimEmpty" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            Scene m2 = SceneManager.GetSceneByPath(ScenePath);
            if (m2.IsValid() && m2.isLoaded) yield return SceneManager.UnloadSceneAsync(m2);
        }

        [UnityTest] // TC-M2-25
        public IEnumerator Scene_PlayerAndBots_UseRealCharacterAndCombatController()
        {
            foreach (FighterAnimatorBridge bridge in Object.FindObjectsByType<FighterAnimatorBridge>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string who = bridge.gameObject.name;
                Assert.IsNotNull(bridge.Animator, who + ": animator");
                Assert.IsTrue(bridge.Animator.isHuman, who + ": Quaternius body should import as Humanoid");
                Assert.AreEqual("Fighter", bridge.Animator.runtimeAnimatorController.name, who + ": uses Fighter.controller");
                Assert.IsNotNull(bridge.GetComponent<HeldWeaponVisual>(), who + ": held weapon visual");
                Assert.IsNotNull(bridge.GetComponent<PlayerAnimatorBridge>(), who + ": locomotion bridge");
                Assert.IsNull(bridge.GetComponent<FighterDebugVisual>(), who + ": placeholder colour tint removed");
                Assert.IsNull(bridge.transform.Find("PH_Body"), who + ": no capsule placeholder");
            }
            Assert.AreEqual(4, Object.FindObjectsByType<FighterAnimatorBridge>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                "player + 3 bots");
            yield return null;
        }

        [UnityTest] // TC-M2-26
        public IEnumerator Attack_UnarmedPunches_ArmedSwingsSword_ThenReturnsToLocomotion()
        {
            Assert.AreEqual(Locomotion, State().fullPathHash, "starts in Locomotion");

            yield return Press();
            Assert.IsTrue(_seen, "unarmed attack should play Punch0");

            WeaponConfig sword = FindWeapon(WeaponType.Sword);
            Assert.IsNotNull(sword, "scene has a sword pickup");
            yield return WaitSeconds(1.5f);
            _player.SetWeapon(sword);
            var held = _player.GetComponent<HeldWeaponVisual>().ShownModel;
            Assert.IsNotNull(held, "sword model shown in hand");
            StringAssert.Contains("Sword", held.name);

            _target = Attack0;
            yield return Press();
            Assert.IsTrue(_seen, "armed attack should play the sword combo (Attack0)");
            float expected = 1f / sword.combo[0].TotalDuration;
            Assert.AreEqual(expected, _animator.GetFloat("AttackSpeed"), 1e-3f, "clip time-scaled to the attack duration");

            yield return WaitSeconds(2f);
            Assert.AreEqual(Locomotion, State().fullPathHash, "back to Locomotion after the swing (not stuck)");
        }

        [UnityTest] // TC-M2-27
        public IEnumerator Damage_PlaysHit_KillPlaysDeath_ReviveReturnsToLocomotion()
        {
            _player.ApplyDamage(new DamageInfo(5f, 0.3f, false, Vector3.back, _player.Center, 1));
            yield return WaitForState(Hit, 0.5f);
            Assert.IsTrue(_seen, "clean hit plays Hit");

            _player.ApplyDamage(new DamageInfo(10000f, 0.3f, true, Vector3.back, _player.Center, 1));
            yield return WaitForState(Death, 0.6f);
            Assert.IsTrue(_seen, "death plays Death");
            yield return WaitSeconds(1.5f);
            Assert.AreEqual(Death, State().fullPathHash, "stays dead (jump/roll cannot cancel death)");

            _player.Revive();
            yield return WaitForState(Locomotion, 1f);
            Assert.IsTrue(_seen, "revive returns to Locomotion");
        }

        // ---------- helpers ----------

        private int _target = Punch0;
        private bool _seen;

        private IEnumerator Press()
        {
            _actions.AttackPressed = true;
            yield return null;
            _actions.AttackPressed = false;
            yield return WaitForState(_target, 0.5f);
        }

        private IEnumerator WaitForState(int fullPathHash, float seconds)
        {
            _seen = false;
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                if (State().fullPathHash == fullPathHash || (_animator.IsInTransition(0) && _animator.GetNextAnimatorStateInfo(0).fullPathHash == fullPathHash))
                {
                    _seen = true;
                    yield break;
                }
                yield return null;
            }
        }

        private AnimatorStateInfo State() => _animator.GetCurrentAnimatorStateInfo(0);

        private static WeaponConfig FindWeapon(WeaponType type)
        {
            foreach (WeaponPickup p in WeaponPickup.Active)
                if (p.Weapon != null && p.Weapon.type == type) return p.Weapon;
            return null;
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
    }
}
