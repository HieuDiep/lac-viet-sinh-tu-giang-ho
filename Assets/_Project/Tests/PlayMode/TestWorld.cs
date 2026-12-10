using System.Collections.Generic;
using LacViet.CameraSystem;
using LacViet.Input;
using LacViet.Player;
using UnityEngine;

namespace LacViet.Tests
{
    /// <summary>Scripted input for deterministic tests (bots will use the same interface).</summary>
    public sealed class ScriptedInput : IInputSource
    {
        public Vector2 Move { get; set; }
        public Vector2 Look { get; set; }
        public bool SprintHeld { get; set; }
        public bool JumpPressed { get; set; }
        public bool DodgePressed { get; set; }
    }

    /// <summary>Builds throw-away geometry and a player for PlayMode tests, and cleans it up.</summary>
    public sealed class TestWorld
    {
        public const float Dt = 1f / 60f;

        private readonly List<Object> _created = new List<Object>();

        public CharacterMotor Motor { get; private set; }
        public ScriptedInput Input { get; } = new ScriptedInput();
        public MovementConfig Config { get; private set; }

        public GameObject Box(string name, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetPositionAndRotation(center, rotation);
            go.transform.localScale = size;
            _created.Add(go);
            Physics.SyncTransforms();
            return go;
        }

        public GameObject Box(string name, Vector3 center, Vector3 size) => Box(name, center, size, Quaternion.identity);

        public GameObject Ground() => Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f));

        public CharacterMotor SpawnPlayer(Vector3 position, float yaw = 0f)
        {
            Config = ScriptableObject.CreateInstance<MovementConfig>();
            _created.Add(Config);
            var go = new GameObject("TestPlayer");
            _created.Add(go);
            go.AddComponent<CharacterController>();
            Motor = go.AddComponent<CharacterMotor>();
            Motor.AutoTick = false;
            Motor.Setup(Config, Input, null);
            Motor.Teleport(position, yaw);
            return Motor;
        }

        public ThirdPersonCamera SpawnCamera(Transform target, out CameraConfig config)
        {
            config = ScriptableObject.CreateInstance<CameraConfig>();
            _created.Add(config);
            var go = new GameObject("TestCamera");
            _created.Add(go);
            var cam = go.AddComponent<ThirdPersonCamera>();
            cam.AutoTick = false;
            cam.Setup(config, target, null);
            cam.Snap();
            return cam;
        }

        public void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++) Motor.Tick(Dt);
        }

        public void StepSeconds(float seconds) => Step(Mathf.CeilToInt(seconds / Dt));

        /// <summary>Holds a button for exactly one tick.</summary>
        public void TapJump()
        {
            Input.JumpPressed = true;
            Motor.Tick(Dt);
            Input.JumpPressed = false;
        }

        public void TapDodge()
        {
            Input.DodgePressed = true;
            Motor.Tick(Dt);
            Input.DodgePressed = false;
        }

        public void Settle()
        {
            Input.Move = Vector2.zero;
            Step(30);
        }

        public void Dispose()
        {
            foreach (var o in _created)
            {
                if (o != null) Object.Destroy(o);
            }
            _created.Clear();
        }
    }
}
