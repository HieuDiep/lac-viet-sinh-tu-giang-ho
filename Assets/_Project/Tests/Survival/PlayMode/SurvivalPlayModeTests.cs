using System.Collections;
using System.Collections.Generic;
using LacViet.Beasts;
using LacViet.Combat;
using LacViet.Core;
using LacViet.Gameplay;
using LacViet.Player;
using LacViet.Progression;
using LacViet.Survival;
using LacViet.Survival.UI;
using LacViet.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LacViet.Tests
{
    /// <summary>
    /// TC-SURV-20..27: the forge hub's real buttons, the one-life match (death wipe, escape banking, talents and forged
    /// weapons applied to the player) and beasts fighting, dropping loot and respawning in a live scene.
    /// </summary>
    public sealed class SurvivalPlayModeTests
    {
        private const float Dt = 1f / 60f;
        private readonly List<Object> _created = new List<Object>();

        private sealed class IdleActions : IActionInputSource
        {
            public bool AttackPressed => false;
            public bool HeavyAttackPressed => false;
            public bool BlockHeld => false;
            public bool InteractPressed => false;
            public bool SwitchWeaponPressed => false;
            public bool JumpHeld => false;
            public Vector3 AimDirection => Vector3.zero;
        }

        private T Track<T>(T o) where T : Object { _created.Add(o); return o; }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.Destroy(o);
            _created.Clear();
            foreach (var p in new List<LootPickup>(LootPickup.Active)) if (p != null) Object.Destroy(p.gameObject);
            SurvivalGame.Clear();
        }

        private static WeaponConfig Weapon(string id, float damage)
        {
            var w = ScriptableObject.CreateInstance<WeaponConfig>();
            w.weaponId = id;
            w.combo = new[] { new AttackData { name = "a", damage = damage, windup = 0.2f, active = 0.1f, recovery = 0.3f, range = 2f, arcDegrees = 120f, staminaCost = 0f, hitStun = 0.2f } };
            w.heavy = new AttackData { name = "h", damage = damage * 2f, windup = 0.4f, active = 0.1f, recovery = 0.4f, range = 2f, arcDegrees = 120f, staminaCost = 0f, hitStun = 0.4f };
            return w;
        }

        private ProgressionConfig Progression()
        {
            var c = Track(ScriptableObject.CreateInstance<ProgressionConfig>());
            ProgressionPresets.ApplyDefaults(c, new[] { Weapon("kiem", 10f), Weapon("dao", 12f), Weapon("thuong", 12f), Weapon("con", 9f), Weapon("song_dao", 8f), Weapon("quat_sat", 9f) });
            return c;
        }

        private Fighter MakeFighter(string name, Vector3 pos, CombatConfig combat, out WeaponHolder holder)
        {
            var go = Track(new GameObject(name));
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var f = go.AddComponent<Fighter>();
            f.AutoTick = false;
            f.Setup(combat, Weapon("tay_khong", 5f), new IdleActions());
            holder = go.AddComponent<WeaponHolder>();
            holder.AutoTick = false;
            holder.Setup(f, f.ActionInput, null);
            return f;
        }

        // ---------------- Forge hub ----------------

        [UnityTest]
        public IEnumerator Hub_RealButtons_ForgeUpgradeRefineTrainAndEnter()
        {
            var svc = new ProgressionService(Progression(), new MemoryProfileStore());
            var hub = Track(new GameObject("Hub")).AddComponent<ForgeHubScreen>();
            hub.LoadScenes = false;
            hub.Bind(svc);
            yield return null;

            Assert.AreEqual(HubTab.Smith, hub.Tab);
            Button forge = hub.FindButton("Btn_Forge_kiem");
            Assert.IsNotNull(forge);
            Assert.IsTrue(forge.interactable, "starter kit affords one bronze sword");
            Assert.IsFalse(hub.FindButton("Btn_Forge_song_dao").interactable, "unknown blueprint");
            Assert.GreaterOrEqual(((RectTransform)forge.transform).rect.height, UiKit.MinTouch, "touch-sized button");
            forge.onClick.Invoke();
            Assert.AreEqual(1, svc.Life.weapons.Count);
            StringAssert.Contains("Kiếm Đồng", hub.Message);
            yield return null;

            hub.ShowTab(HubTab.Forge);
            Assert.IsFalse(hub.FindButton("Btn_UpgradeForge").interactable);
            svc.Life.silver = 5000;
            svc.Life.materials.Clear();
            foreach (var m in svc.Config.materials) svc.Life.materials.Add(new MaterialStack { materialId = m.id, amount = 500 });
            hub.ShowTab(HubTab.Forge);
            hub.FindButton("Btn_UpgradeForge").onClick.Invoke();
            Assert.AreEqual(2, svc.ForgeLevel);

            hub.ShowTab(HubTab.Armory);
            int uid = svc.Life.weapons[0].uid;
            hub.FindButton("Btn_Refine_" + uid).onClick.Invoke();
            Assert.AreEqual(1, svc.FindWeapon(uid).refine);
            hub.FindButton("Btn_Loadout_" + uid).onClick.Invoke();
            Assert.IsFalse(svc.InLoadout(uid));

            svc.Life.pendingTalentPicks = 1;
            hub.ShowTab(HubTab.Training);
            Button talent = hub.FindButton("Btn_Talent_0");
            Assert.IsNotNull(talent);
            Assert.IsNull(hub.FindButton("Btn_Talent_3"), "exactly three choices");
            talent.onClick.Invoke();
            Assert.AreEqual(1, svc.Life.talents.Count);
            Assert.AreEqual(0, svc.Life.pendingTalentPicks);

            hub.FindButton("Btn_EnterMatch").onClick.Invoke();
            Assert.AreEqual(1, hub.EnterMatchRequests);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hub_ShowsDeathMessage_AfterLifeLost()
        {
            var svc = new ProgressionService(Progression(), new MemoryProfileStore());
            svc.BeginMatch();
            svc.Die();
            var hub = Track(new GameObject("Hub")).AddComponent<ForgeHubScreen>();
            hub.LoadScenes = false;
            hub.Bind(svc);
            yield return null;
            StringAssert.Contains("tử trận", hub.Message);
            Assert.IsNull(svc.LastLifeLost, "report acknowledged");
        }

        // ---------------- Match ----------------

        private SurvivalHud _hud;

        private MatchSession MakeMatch(ProgressionService svc, Fighter player, WeaponHolder holder, ExtractionPoint boat, List<Fighter> rivals)
        {
            var hud = _hud = Track(new GameObject("Hud")).AddComponent<SurvivalHud>();
            var session = Track(new GameObject("Match")).AddComponent<MatchSession>();
            session.AutoTick = false;
            session.LoadScenes = false;
            session.Setup(svc.Config, player, holder, boat, hud, rivals, null);
            session.Begin(svc);
            return session;
        }

        [UnityTest]
        public IEnumerator Match_Death_WipesLife_AndShowsResult()
        {
            var svc = new ProgressionService(Progression(), new MemoryProfileStore());
            svc.Forge("kiem", "dong", out _);
            var combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            Fighter player = MakeFighter("Player", Vector3.zero, combat, out WeaponHolder holder);
            MatchSession session = MakeMatch(svc, player, holder, null, new List<Fighter>());
            yield return null;

            Assert.IsTrue(svc.Life.inMatch);
            player.ApplyEnvironmentDamage(10000f);
            Assert.AreEqual(MatchPhase.Dead, session.Phase);
            Assert.AreEqual(2, svc.Life.generation, "the life is wiped the moment the player falls");
            Assert.AreEqual(0, svc.Life.weapons.Count);
            for (int i = 0; i < 200 && !session.ResultShown; i++) session.Tick(Dt);
            Assert.IsTrue(session.ResultShown);
            SurvivalHud hud = _hud;
            Assert.IsTrue(hud.ResultVisible);
            Assert.AreEqual("TỬ TRẬN", hud.ResultTitle);
            Assert.IsTrue(hud.ResultButton.interactable);
        }

        [UnityTest]
        public IEnumerator Match_AppliesTalentsAndForgedWeapon_ThenEscapeBanksLoot()
        {
            var svc = new ProgressionService(Progression(), new MemoryProfileStore());
            svc.Forge("kiem", "dong", out OwnedWeapon sword);
            svc.Life.talents.Add("khi_huyet");
            var combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            combat.maxHealth = 100f;
            Fighter player = MakeFighter("Player", Vector3.zero, combat, out WeaponHolder holder);

            var boatGo = Track(new GameObject("Boat"));
            boatGo.transform.position = new Vector3(1f, 0f, 0f);
            var boat = boatGo.AddComponent<ExtractionPoint>();
            boat.Setup(0.5f, 1f, 3f, null);
            Fighter rival = MakeFighter("Rival", new Vector3(20f, 0f, 0f), combat, out _);
            MatchSession session = MakeMatch(svc, player, holder, boat, new List<Fighter> { rival });
            yield return null;

            Assert.AreEqual(112f, player.Health.Max, 1e-3f, "Khí huyết +12");
            Assert.AreEqual(100f, combat.maxHealth, "the shared asset is not modified");
            WeaponConfig equipped = holder.Inventory.Equipped;
            Assert.IsNotNull(equipped);
            Assert.AreEqual(11f, equipped.combo[0].damage, 1e-3f, "bronze ×1.10");
            Assert.AreEqual("Kiếm Đồng", equipped.displayName);

            var bundle = new LootBundle { Silver = 7 };
            bundle.AddMaterial(ProgressionPresets.Sat, 2);
            LootPickup pouch = LootPickup.Spawn(bundle, player.transform.position, null, null, Color.white);
            pouch.Setup(bundle, null, 0f, 0f); // no collect delay in the test
            session.Tick(Dt);
            Assert.AreEqual(7, session.Loot.Carried.Silver, "walking over loot collects it");
            StringAssert.Contains("7 bạc", _hud.LootText);
            for (int i = 0; i < 120 && session.Phase == MatchPhase.Playing; i++) session.Tick(Dt);
            Assert.AreEqual(MatchPhase.Extracted, session.Phase);
            Assert.IsFalse(svc.Life.inMatch);
            Assert.AreEqual(10 + 7 + 40, svc.Life.silver);
            Assert.AreEqual(2, svc.GetMaterial(ProgressionPresets.Sat));
            Assert.IsNotNull(svc.FindWeapon(sword.uid), "carried weapon kept");
            Assert.IsFalse(player.gameObject.activeSelf, "boarded the boat");
        }

        [UnityTest]
        public IEnumerator Match_AllRivalsDown_OpensBoatAtOnce()
        {
            var svc = new ProgressionService(Progression(), new MemoryProfileStore());
            var combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            Fighter player = MakeFighter("Player", Vector3.zero, combat, out WeaponHolder holder);
            var boat = Track(new GameObject("Boat")).AddComponent<ExtractionPoint>();
            boat.transform.position = new Vector3(50f, 0f, 0f);
            boat.Setup(999f, 1f, 3f, null);
            Fighter rival = MakeFighter("Rival", new Vector3(20f, 0f, 0f), combat, out _);
            MatchSession session = MakeMatch(svc, player, holder, boat, new List<Fighter> { rival });
            yield return null;
            session.Tick(Dt);
            Assert.AreEqual(ExtractionState.Closed, boat.State);
            rival.ApplyEnvironmentDamage(10000f);
            session.Tick(Dt);
            Assert.IsTrue(session.Cleared);
            Assert.IsTrue(boat.IsOpen);
        }

        // ---------------- Beasts ----------------

        private sealed class Beast
        {
            public BeastController Brain;
            public CharacterMotor Motor;
            public Fighter Fighter;
            public CombatCharacter Link;

            public void Tick()
            {
                Brain.Tick(Dt);
                Link.Tick(Dt);
                Motor.Tick(Dt);
                Fighter.Tick(Dt);
            }
        }

        private Beast MakeBeast(string id, Vector3 pos, ProgressionConfig progression)
        {
            var cfg = Track(ScriptableObject.CreateInstance<BeastConfig>());
            var combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            var attack = Track(ScriptableObject.CreateInstance<WeaponConfig>());
            var move = Track(ScriptableObject.CreateInstance<MovementConfig>());
            BeastPresets.Apply(id, cfg, attack, combat, move);
            cfg.respawnSeconds = 1f;

            var go = Track(new GameObject("Beast_" + id));
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var b = new Beast
            {
                Motor = go.AddComponent<CharacterMotor>(),
                Fighter = go.AddComponent<Fighter>(),
                Brain = go.AddComponent<BeastController>(),
                Link = go.AddComponent<CombatCharacter>(),
            };
            b.Motor.AutoTick = false;
            b.Fighter.AutoTick = false;
            b.Brain.AutoTick = false;
            b.Link.AutoTick = false;
            b.Motor.Setup(move, b.Brain, null);
            b.Fighter.Setup(combat, attack, b.Brain);
            b.Brain.Setup(cfg, b.Fighter, b.Motor, 0);
            b.Link.Setup(b.Brain, null);
            var drop = go.AddComponent<LootDropper>();
            drop.Setup(progression, null, Color.red);
            go.AddComponent<BeastVisual>().Build(cfg, b.Fighter, null);
            return b;
        }

        private void Floor()
        {
            var floor = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(80f, 1f, 80f);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Tiger_HuntsAndWoundsANearbyFighter()
        {
            Floor();
            Beast tiger = MakeBeast("ho", new Vector3(0f, 0.05f, 0f), Progression());
            var combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            Fighter victim = MakeFighter("Victim", new Vector3(7f, 1f, 0f), combat, out _);
            yield return null;

            float start = victim.Health.Current;
            bool chased = false;
            for (int i = 0; i < 60 * 8 && victim.Health.Current >= start; i++)
            {
                tiger.Tick();
                chased |= tiger.Brain.State == BeastState.Chase;
            }
            Assert.IsTrue(chased, "the tiger chased");
            Assert.Less(victim.Health.Current, start, "and hit its prey: " + tiger.Brain.State);
        }

        [UnityTest]
        public IEnumerator Beast_DropsLootOnDeath_AndRespawnsAtDen()
        {
            Floor();
            LootDropper.SeedForTests(1);
            Beast deer = MakeBeast("huou_sao", new Vector3(3f, 0.05f, 3f), Progression());
            yield return null;
            Vector3 den = deer.Brain.Home;
            for (int i = 0; i < 30; i++) deer.Tick(); // wander a bit
            deer.Fighter.ApplyEnvironmentDamage(10000f);
            Assert.IsFalse(deer.Fighter.IsAlive);
            LootPickup drop = deer.Fighter.GetComponent<LootDropper>().LastDrop;
            Assert.IsNotNull(drop, "deer drops its table");
            Assert.IsFalse(drop.Bundle.IsEmpty);

            for (int i = 0; i < 70; i++) deer.Tick();
            Assert.IsTrue(deer.Fighter.IsAlive, "respawned after respawnSeconds");
            Assert.Less(Vector3.Distance(deer.Fighter.transform.position, den), 0.5f);
            Assert.AreEqual(deer.Fighter.Health.Max, deer.Fighter.Health.Current);
        }

        [UnityTest]
        public IEnumerator BeastModel_AttacksDiesAndRevives_WithTheBeast()
        {
            // T-085: the T-046 model follows the beast's fight: strike, death fall, back to rest at the den.
            Floor();
            Beast snake = MakeBeast("ran", new Vector3(0f, 0.05f, 0f), Progression());
            var model = new GameObject("Model");
            model.transform.SetParent(snake.Fighter.transform, false);
            var rig = model.AddComponent<LacViet.Art.BeastRig>();
            rig.kind = LacViet.Art.BeastRig.Kind.Serpent;
            var driver = snake.Fighter.gameObject.AddComponent<BeastRigDriver>();
            driver.Setup(snake.Fighter, snake.Brain, rig);
            var combat = Track(ScriptableObject.CreateInstance<CombatConfig>());
            Fighter victim = MakeFighter("Victim", new Vector3(3f, 1f, 0f), combat, out _);
            yield return null;

            bool struck = false;
            for (int i = 0; i < 60 * 8 && !struck; i++)
            {
                snake.Tick();
                struck |= rig.IsAttacking;
            }
            Assert.IsTrue(struck, "the model plays the strike when the snake attacks");

            snake.Fighter.ApplyEnvironmentDamage(10000f);
            Assert.IsTrue(rig.IsDead, "death fall on death");
            for (int i = 0; i < 70 && !snake.Fighter.IsAlive; i++) snake.Tick();
            Assert.IsTrue(snake.Fighter.IsAlive, "respawned");
            Assert.IsFalse(rig.IsDead, "model back to rest after respawn");
            Assert.IsFalse(rig.IsAttacking);
        }

        [UnityTest]
        public IEnumerator Beasts_DoNotFightEachOther()
        {
            Floor();
            var prog = Progression();
            Beast a = MakeBeast("ho", new Vector3(0f, 0.05f, 0f), prog);
            Beast b = MakeBeast("khi", new Vector3(3f, 0.05f, 0f), prog);
            yield return null;
            for (int i = 0; i < 60 * 4; i++) { a.Tick(); b.Tick(); }
            Assert.AreEqual(a.Fighter.Health.Max, a.Fighter.Health.Current);
            Assert.AreEqual(b.Fighter.Health.Max, b.Fighter.Health.Current);
            Assert.IsNull(a.Brain.Target);
        }
    }
}
