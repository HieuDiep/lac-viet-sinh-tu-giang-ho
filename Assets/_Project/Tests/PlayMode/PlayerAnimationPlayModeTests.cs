using System.Collections;
using LacViet.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    /// <summary>
    /// Drives the real M1 player (Quaternius character + Player.controller) with scripted input and checks
    /// the Animator follows the motor: run blend when moving, Roll on dodge, jump states then back to
    /// locomotion (no stuck states).
    /// </summary>
    public sealed class PlayerAnimationPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test/M1_Movement.unity";
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Roll = Animator.StringToHash("Base Layer.Roll");
        private static readonly int JumpStart = Animator.StringToHash("Base Layer.JumpStart");
        private static readonly int JumpLoop = Animator.StringToHash("Base Layer.JumpLoop");
        private static readonly int JumpLand = Animator.StringToHash("Base Layer.JumpLand");

        private CharacterMotor _motor;
        private PlayerAnimatorBridge _bridge;
        private Animator _animator;
        private ScriptedInput _input;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("M1_Movement", LoadSceneMode.Single);
#endif
            _bridge = Object.FindFirstObjectByType<PlayerAnimatorBridge>();
            Assert.IsNotNull(_bridge, "player must have a PlayerAnimatorBridge");
            _motor = _bridge.Motor;
            _animator = _bridge.Animator;
            Assert.IsNotNull(_motor);
            Assert.IsNotNull(_animator, "bridge must reference the character Animator");
            Assert.IsNotNull(_animator.runtimeAnimatorController, "Animator needs Player.controller");
            Assert.IsTrue(_animator.isHuman, "Quaternius character should import as Humanoid");
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // batchmode has no visible camera
            _input = new ScriptedInput();
            _motor.SetInputSource(_input);
            yield return WaitSeconds(0.5f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene empty = SceneManager.CreateScene("AnimTestEmpty" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            Scene m1 = SceneManager.GetSceneByPath(ScenePath);
            if (m1.IsValid() && m1.isLoaded) yield return SceneManager.UnloadSceneAsync(m1);
        }

        [UnityTest] // TC-M1-ANIM-01
        public IEnumerator Idle_ThenRunning_BlendsLocomotionBySpeed()
        {
            Assert.AreEqual(Locomotion, State().fullPathHash, "starts in Locomotion");
            Assert.That(_animator.GetFloat("Speed"), Is.LessThan(0.2f), "idle speed ~0");

            _input.Move = Vector2.up;
            _input.SprintHeld = true;
            yield return WaitSeconds(1.2f);

            Assert.AreEqual(Locomotion, State().fullPathHash, "running stays in the locomotion blend tree");
            float speed = _animator.GetFloat("Speed");
            Assert.That(speed, Is.GreaterThan(_motor.Config.walkSpeed), $"sprint should blend past jog, Speed={speed}");
            Assert.IsTrue(_animator.GetBool("IsGrounded"));

            // The model must face the way it runs (the Quaternius FBX faces -Z and needs a 180° turn).
            Vector3 body = _animator.bodyRotation * Vector3.forward;
            body.y = 0f;
            Vector3 moving = _motor.Velocity;
            moving.y = 0f;
            Assert.That(Vector3.Dot(body.normalized, moving.normalized), Is.GreaterThan(0.7f),
                $"character body faces {body}, but runs towards {moving}");
        }

        [UnityTest] // TC-M1-ANIM-02
        public IEnumerator Dodge_PlaysRoll_ThenReturnsToLocomotion()
        {
            _input.Move = Vector2.up;
            yield return WaitSeconds(0.4f);
            _input.DodgePressed = true;
            yield return null;
            _input.DodgePressed = false;
            Assert.IsTrue(_motor.IsDodging, "motor should be dodging");

            bool sawRoll = false;
            float end = Time.time + 0.4f;
            while (Time.time < end)
            {
                if (State().fullPathHash == Roll || Next().fullPathHash == Roll) { sawRoll = true; break; }
                yield return null;
            }
            Assert.IsTrue(sawRoll, "Animator should enter Roll on dodge");

            yield return WaitUntilState(Locomotion, 2.5f);
            Assert.AreEqual(Locomotion, State().fullPathHash, "Roll must hand back to Locomotion");
        }

        [UnityTest] // TC-M1-ANIM-03
        public IEnumerator Jump_GoesThroughJumpStates_AndLandsBackInLocomotion()
        {
            _input.JumpPressed = true;
            yield return null;
            _input.JumpPressed = false;

            bool sawJump = false;
            float end = Time.time + 0.5f;
            while (Time.time < end)
            {
                int s = State().fullPathHash, n = Next().fullPathHash;
                if (s == JumpStart || n == JumpStart || s == JumpLoop || n == JumpLoop) { sawJump = true; break; }
                yield return null;
            }
            Assert.IsTrue(sawJump, "Animator should enter the jump states");

            yield return WaitUntilState(Locomotion, 3f);
            Assert.IsTrue(_motor.IsGrounded, "player landed");
            Assert.AreEqual(Locomotion, State().fullPathHash, "jump must end back in Locomotion (no stuck state)");
        }

        private AnimatorStateInfo State() => _animator.GetCurrentAnimatorStateInfo(0);
        private AnimatorStateInfo Next() => _animator.GetNextAnimatorStateInfo(0);

        private IEnumerator WaitUntilState(int hash, float timeout)
        {
            float end = Time.time + timeout;
            while (Time.time < end && !(State().fullPathHash == hash && !_animator.IsInTransition(0)))
                yield return null;
        }

        private static IEnumerator WaitSeconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return null;
        }
    }
}
