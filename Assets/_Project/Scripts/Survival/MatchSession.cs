using System.Collections.Generic;
using LacViet.AI;
using LacViet.Combat;
using LacViet.Core;
using LacViet.Progression;
using LacViet.Survival.UI;
using LacViet.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LacViet.Survival
{
    public enum MatchPhase { Playing, Dead, Extracted }

    /// <summary>
    /// One "Sinh Tử" match (GAME_DESIGN §11): applies the life's talents and forged loadout to the player, tracks loot,
    /// kills and XP, opens the escape boat, and ends the match either by escape (bank everything) or by death (the whole
    /// life is wiped). The life is marked "in match" and saved before play starts, so quitting counts as dying.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class MatchSession : MonoBehaviour
    {
        [SerializeField] private ProgressionConfig config;
        [SerializeField] private Fighter player;
        [SerializeField] private WeaponHolder playerHolder;
        [SerializeField] private ExtractionPoint extraction;
        [SerializeField] private SurvivalHud hud;
        [Tooltip("Rival hiệp khách (bots). When all are down the boat opens at once and the escape counts as a clear.")]
        [SerializeField] private List<Fighter> rivals = new List<Fighter>();
        [Tooltip("Supply jars whose contents are rolled from ProgressionConfig.cacheLoot when the match starts.")]
        [SerializeField] private List<LootPickup> caches = new List<LootPickup>();
        [SerializeField] private float collectRadius = 1.6f;
        [Tooltip("Seconds between the killing blow and the result screen.")]
        [SerializeField] private float resultDelay = 2.5f;
        [SerializeField] private bool autoTick = true;
        [Tooltip("Off in tests: buttons do not load scenes.")]
        [SerializeField] private bool loadScenes = true;
        [SerializeField] private int cacheSeed = 777;

        private ProgressionService _svc;
        private MatchLoot _loot;
        private readonly ForgedWeaponFactory _factory = new ForgedWeaponFactory();
        private CombatConfig _runtimeCombat;
        private bool _cleared;
        private float _resultTimer = -1f;
        private bool _begun;

        public MatchPhase Phase { get; private set; }
        public MatchLoot Loot => _loot;
        public ProgressionService Service => _svc;
        public ExtractionPoint Extraction => extraction;
        public Fighter Player => player;
        public bool Cleared => _cleared;
        public bool ResultShown { get; private set; }
        public LifeLostReport DeathReport { get; private set; }
        public ExtractionReport EscapeReport { get; private set; }
        public bool AutoTick { get => autoTick; set => autoTick = value; }
        public bool LoadScenes { get => loadScenes; set => loadScenes = value; }

        public void Setup(ProgressionConfig progression, Fighter playerFighter, WeaponHolder holder, ExtractionPoint boat,
            SurvivalHud matchHud, List<Fighter> rivalFighters, List<LootPickup> supplyJars)
        {
            config = progression;
            player = playerFighter;
            playerHolder = holder;
            extraction = boat;
            hud = matchHud;
            rivals = rivalFighters ?? new List<Fighter>();
            caches = supplyJars ?? new List<LootPickup>();
        }

        private void Start()
        {
            if (!_begun && config != null) Begin(SurvivalGame.GetOrCreate(config));
        }

        /// <summary>Starts the match with <paramref name="service"/> (scene start, or tests with an in-memory save).</summary>
        public void Begin(ProgressionService service)
        {
            _svc = service;
            _loot = new MatchLoot();
            _begun = true;
            Phase = MatchPhase.Playing;
            List<OwnedWeapon> carried = _svc.BeginMatch();

            // Talents → a private copy of the combat rules for this player only.
            _runtimeCombat = Instantiate(player.Config);
            _runtimeCombat.name = player.Config.name + " (đời " + _svc.Life.generation + ")";
            _runtimeCombat.maxHealth += _svc.StatBonus(StatKind.MaxHealth);
            _runtimeCombat.maxStamina += _svc.StatBonus(StatKind.MaxStamina);
            float armor = _svc.StatBonus(StatKind.StartArmor);
            _runtimeCombat.startArmor += armor;
            _runtimeCombat.maxArmor = Mathf.Max(_runtimeCombat.maxArmor, _runtimeCombat.startArmor);
            WeaponConfig bareHands = _factory.Scale(player.UnarmedWeapon, _svc.BareHandsDamageMultiplier);
            player.Setup(_runtimeCombat, bareHands, player.ActionInput);

            var weapons = new List<WeaponConfig>();
            foreach (var w in carried)
            {
                WeaponConfig runtime = _factory.Create(_svc, w);
                if (runtime != null) weapons.Add(runtime);
            }
            if (playerHolder != null) playerHolder.Setup(player, player.ActionInput, weapons.ToArray());

            player.Died -= OnPlayerDied;
            player.Died += OnPlayerDied;
            player.HitLanded -= OnPlayerHit;
            player.HitLanded += OnPlayerHit;

            var rng = new System.Random(cacheSeed + _svc.Data.rngState);
            foreach (var c in caches) if (c != null) c.SetBundle(LootRoller.Roll(config != null ? config.cacheLoot : _svc.Config.cacheLoot, rng));

            if (hud != null) hud.Bind(this);
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.Died -= OnPlayerDied;
                player.HitLanded -= OnPlayerHit;
            }
            _factory.Dispose();
            if (_runtimeCombat != null) Destroy(_runtimeCombat);
        }

        private void OnPlayerHit(IDamageable target, DamageResult result)
        {
            if (result != DamageResult.Killed || Phase != MatchPhase.Playing) return;
            var f = target as Fighter;
            if (f == null) return;
            var source = f.GetComponent<ILootSource>();
            if (source != null && source.IsBeast)
            {
                _loot.AddKill(true);
                _loot.Add(new LootBundle { Xp = source.XpReward });
            }
            else if (f.GetComponent<BotController>() != null) _loot.AddKill(false);
        }

        private void OnPlayerDied()
        {
            if (Phase != MatchPhase.Playing) return;
            Phase = MatchPhase.Dead;
            DeathReport = _svc.Die(DeathCause.Killed);
            _resultTimer = resultDelay;
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (!_begun) return;
            if (Phase == MatchPhase.Playing)
            {
                Vector3 pos = player.transform.position;
                LootPickup pickup = LootPickup.FindNearest(pos, collectRadius);
                if (pickup != null) _loot.Add(pickup.Collect());

                if (!_cleared && rivals.Count > 0 && AllRivalsDown())
                {
                    _cleared = true;
                    if (extraction != null) extraction.ForceOpen();
                }
                if (extraction != null && extraction.Tick(dt, pos, player.IsAlive)) Escape();
            }

            if (_resultTimer >= 0f)
            {
                _resultTimer -= dt;
                if (_resultTimer < 0f) ShowResult();
            }
        }

        private bool AllRivalsDown()
        {
            for (int i = 0; i < rivals.Count; i++) if (rivals[i] != null && rivals[i].IsAlive) return false;
            return true;
        }

        private void Escape()
        {
            Phase = MatchPhase.Extracted;
            var kept = new List<int>();
            WeaponInventory inv = playerHolder != null ? playerHolder.Inventory : null;
            if (inv != null)
                for (int i = 0; i < inv.SlotCount; i++)
                {
                    int uid = _factory.UidOf(inv.GetSlot(i));
                    if (uid != 0) kept.Add(uid);
                }
            EscapeReport = _svc.CompleteMatch(_loot, _cleared, kept);
            player.gameObject.SetActive(false); // boarded the boat: out of the fight
            _resultTimer = 0.5f;
        }

        private void ShowResult()
        {
            ResultShown = true;
            if (hud == null) return;
            if (Phase == MatchPhase.Dead) hud.ShowDeath(DeathReport);
            else if (Phase == MatchPhase.Extracted) hud.ShowEscape(EscapeReport);
        }

        /// <summary>Result screen button: back to the forge (a new life after death).</summary>
        public void ReturnToForge()
        {
            if (loadScenes) SceneManager.LoadScene(SurvivalGame.HubScene);
        }
    }
}
