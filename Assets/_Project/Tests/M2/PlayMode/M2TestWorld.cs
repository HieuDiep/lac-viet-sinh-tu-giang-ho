using System.Collections.Generic;
using LacViet.AI;
using LacViet.Combat;
using LacViet.Core;
using LacViet.Gameplay;
using LacViet.Input;
using LacViet.Player;
using LacViet.Weapons;
using UnityEngine;

namespace LacViet.Tests
{
    public sealed class ScriptedActions : IActionInputSource
    {
        public bool AttackPressed { get; set; }
        public bool HeavyAttackPressed { get; set; }
        public bool BlockHeld { get; set; }
        public bool InteractPressed { get; set; }
        public bool SwitchWeaponPressed { get; set; }
        public bool JumpHeld { get; set; }
        public Vector3 AimDirection { get; set; }

        public void ClearPresses()
        {
            AttackPressed = HeavyAttackPressed = InteractPressed = SwitchWeaponPressed = false;
        }
    }

    public sealed class ScriptedMove : IInputSource
    {
        public Vector2 Move { get; set; }
        public Vector2 Look { get; set; }
        public bool SprintHeld { get; set; }
        public bool JumpPressed { get; set; }
        public bool DodgePressed { get; set; }
    }

    public sealed class FakeMotorState : IMotorState
    {
        public bool IsDodging { get; set; }
        public bool IsInvulnerable { get; set; }
    }

    /// <summary>One simulated character: whichever components the test asked for, stepped in game order.</summary>
    public sealed class TestCharacter
    {
        public GameObject Go;
        public Fighter Fighter;
        public ScriptedActions Actions;
        public ScriptedMove MoveInput;
        public CharacterMotor Motor;
        public WeaponHolder Holder;
        public QingGongController QingGong;
        public CombatCharacter Link;
        public BotController Bot;

        public void Tick(float dt)
        {
            if (Bot != null) Bot.Tick(dt);
            if (QingGong != null) QingGong.Tick(dt);
            if (Motor != null) Motor.Tick(dt);
            if (Holder != null) Holder.Tick();
            if (Fighter != null) Fighter.Tick(dt);
            if (Link != null) Link.Tick(dt);
            if (Actions != null) Actions.ClearPresses();
            if (MoveInput != null) MoveInput.JumpPressed = MoveInput.DodgePressed = false;
        }
    }

    /// <summary>Builds throw-away arenas for M2 PlayMode tests and steps them deterministically.</summary>
    public sealed class M2TestWorld
    {
        public const float Dt = 1f / 60f;

        private readonly List<Object> _created = new List<Object>();
        private readonly List<TestCharacter> _characters = new List<TestCharacter>();

        public CombatConfig Combat { get; private set; }
        public WeaponConfig Unarmed { get; private set; }
        public WeaponConfig Sword { get; private set; }
        public MovementConfig Movement { get; private set; }
        public QingGongConfig QingGongConfig { get; private set; }

        public M2TestWorld()
        {
            Combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            Combat.startArmor = 0f;
            Combat.softLockRange = 3f;

            Unarmed = Track(ScriptableObject.CreateInstance<WeaponConfig>());
            WeaponPresets.Unarmed(Unarmed);

            // Sword with fixed, test-friendly numbers.
            Sword = Track(ScriptableObject.CreateInstance<WeaponConfig>());
            Sword.weaponId = "test_sword";
            Sword.combo = new[]
            {
                new AttackData { name = "t1", damage = 20f, windup = 0.2f, active = 0.1f, recovery = 0.3f, range = 2.2f, arcDegrees = 100f, staminaCost = 5f, hitStun = 0.3f },
                new AttackData { name = "t2", damage = 20f, windup = 0.2f, active = 0.1f, recovery = 0.3f, range = 2.2f, arcDegrees = 100f, staminaCost = 5f, hitStun = 0.3f },
            };
            Sword.heavy = new AttackData { name = "th", damage = 40f, windup = 0.5f, active = 0.1f, recovery = 0.4f, range = 2.4f, arcDegrees = 120f, staminaCost = 20f, hitStun = 0.6f };

            Movement = Track(ScriptableObject.CreateInstance<MovementConfig>());
            QingGongConfig = Track(ScriptableObject.CreateInstance<QingGongConfig>());
        }

        public T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        public GameObject Box(string name, Vector3 center, Vector3 size)
        {
            var go = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            go.name = name;
            go.transform.position = center;
            go.transform.localScale = size;
            Physics.SyncTransforms();
            return go;
        }

        public GameObject Ground() => Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f));

        /// <summary>Fighter on a CharacterController hurtbox, facing <paramref name="yaw"/>, driven by ScriptedActions.</summary>
        public TestCharacter SpawnFighter(string name, Vector3 position, float yaw, WeaponConfig weapon = null)
        {
            var c = new TestCharacter { Actions = new ScriptedActions() };
            c.Go = Track(new GameObject(name));
            c.Go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cc = c.Go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            c.Fighter = c.Go.AddComponent<Fighter>();
            c.Fighter.AutoTick = false;
            c.Fighter.Setup(Combat, Unarmed, c.Actions);
            if (weapon != null) c.Fighter.SetWeapon(weapon);
            Physics.SyncTransforms();
            _characters.Add(c);
            return c;
        }

        /// <summary>Full character as in the game: motor + fighter + weapons + khinh công + glue.</summary>
        public TestCharacter SpawnFullCharacter(string name, Vector3 position, float yaw)
        {
            var c = new TestCharacter { Actions = new ScriptedActions(), MoveInput = new ScriptedMove() };
            c.Go = Track(new GameObject(name));
            c.Go.AddComponent<CharacterController>();
            c.Motor = c.Go.AddComponent<CharacterMotor>();
            c.Motor.AutoTick = false;
            c.Motor.Setup(Movement, c.MoveInput, null);
            c.Motor.Teleport(position, yaw);
            c.Fighter = c.Go.AddComponent<Fighter>();
            c.Fighter.AutoTick = false;
            c.Fighter.Setup(Combat, Unarmed, c.Actions);
            c.Holder = c.Go.AddComponent<WeaponHolder>();
            c.Holder.AutoTick = false;
            c.Holder.Setup(c.Fighter, c.Actions, null);
            c.QingGong = c.Go.AddComponent<QingGongController>();
            c.QingGong.AutoTick = false;
            c.QingGong.Setup(QingGongConfig, c.Actions, null);
            c.Link = c.Go.AddComponent<CombatCharacter>();
            c.Link.AutoTick = false;
            c.Link.Setup(c.MoveInput, c.QingGong);
            _characters.Add(c);
            return c;
        }

        public TestCharacter SpawnBot(string name, Vector3 position, BotConfig config, int index, WeaponConfig[] startWeapons = null)
        {
            var c = new TestCharacter();
            c.Go = Track(new GameObject(name));
            c.Go.AddComponent<CharacterController>();
            c.Motor = c.Go.AddComponent<CharacterMotor>();
            c.Fighter = c.Go.AddComponent<Fighter>();
            c.Holder = c.Go.AddComponent<WeaponHolder>();
            c.Bot = c.Go.AddComponent<BotController>();
            c.Link = c.Go.AddComponent<CombatCharacter>();
            c.Motor.AutoTick = false;
            c.Fighter.AutoTick = false;
            c.Holder.AutoTick = false;
            c.Bot.AutoTick = false;
            c.Link.AutoTick = false;

            c.Motor.Setup(Movement, c.Bot, null);
            c.Motor.Teleport(position, 0f);
            c.Fighter.Setup(Combat, Unarmed, c.Bot);
            c.Holder.Setup(c.Fighter, c.Bot, startWeapons);
            c.Bot.Setup(config, c.Fighter, c.Holder, index);
            c.Link.Setup(c.Bot, null);
            _characters.Add(c);
            return c;
        }

        public BotConfig BotConfig(BotDifficulty difficulty)
        {
            var cfg = Track(ScriptableObject.CreateInstance<BotConfig>());
            cfg.ApplyPreset(difficulty);
            return cfg;
        }

        public WeaponPickup Pickup(WeaponConfig weapon, Vector3 position)
        {
            var go = Track(new GameObject("Pickup_" + weapon.weaponId));
            go.transform.position = position;
            var p = go.AddComponent<WeaponPickup>();
            p.Setup(weapon, 0f);
            return p;
        }

        /// <summary>Steps every character once per tick in game execution order.</summary>
        public void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                Physics.SyncTransforms();
                for (int c = 0; c < _characters.Count; c++) _characters[c].Tick(Dt);
            }
        }

        public void StepSeconds(float seconds) => Step(Mathf.CeilToInt(seconds / Dt));

        public void Dispose()
        {
            // Pickups spawned at runtime by WeaponHolder (dropped weapons).
            // Includes inactive ones (already picked up) so nothing leaks into the next test.
            var all = Object.FindObjectsByType<WeaponPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var p in all) if (p != null) Object.Destroy(p.gameObject);
            foreach (var o in _created) if (o != null) Object.Destroy(o);
            _created.Clear();
            _characters.Clear();
        }
    }
}
