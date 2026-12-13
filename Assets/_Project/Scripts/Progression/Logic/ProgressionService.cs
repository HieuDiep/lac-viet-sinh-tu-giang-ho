using System;
using System.Collections.Generic;

namespace LacViet.Progression
{
    public enum ActionResult
    {
        Ok,
        NotEnough,        // thiếu bạc / nguyên liệu
        ForgeTooLow,      // lò rèn chưa đủ cấp
        MaxLevel,         // đã tối đa
        ArmoryFull,       // kho đầy
        UnknownBlueprint, // chưa biết bí kíp
        Invalid,
        InMatch,          // không thao tác lò rèn khi đang trong trận
        LoadoutFull,
    }

    public enum DeathCause { Killed, Abandoned }

    /// <summary>Summary of a life that just ended, for the "Tử trận" screen.</summary>
    public sealed class LifeLostReport
    {
        public DeathCause Cause;
        public int Generation;
        public int Level;
        public int Silver;
        public int MaterialTotal;
        public int Weapons;
        public int ForgeLevel;
        public int MatchesSurvived;
    }

    /// <summary>Summary of a successful escape, for the result screen.</summary>
    public sealed class ExtractionReport
    {
        public LootBundle Banked = new LootBundle();
        public int LevelsGained;
        public readonly List<string> LearnedBlueprints = new List<string>();
        public readonly List<int> LostWeaponUids = new List<int>();
        public bool Cleared;
    }

    /// <summary>
    /// The one-life survival loop (GAME_DESIGN §11) as pure C#: forge, forge upgrades, refining, levels/talents,
    /// match entry, escape (bank loot) and death (wipe the life, keep only blueprint knowledge and records).
    /// Every mutation is saved immediately so quitting cannot undo a death.
    /// </summary>
    public sealed class ProgressionService
    {
        private readonly ProgressionConfig _cfg;
        private readonly IProfileStore _store;
        private SaveData _data;

        public ProgressionService(ProgressionConfig config, IProfileStore store)
        {
            _cfg = config ?? throw new ArgumentNullException(nameof(config));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            Load();
        }

        public event Action Changed;

        public ProgressionConfig Config => _cfg;
        public LifeData Life => _data.life;
        public LegacyData Legacy => _data.legacy;
        public SaveData Data => _data;
        /// <summary>Set when a life ended (death or abandoned match) and not yet acknowledged by the UI.</summary>
        public LifeLostReport LastLifeLost { get; private set; }
        public ExtractionReport LastExtraction { get; private set; }

        // ---------------- Save / life cycle ----------------

        public void Load()
        {
            _data = _store.Load();
            if (_data == null || _data.life == null || _data.legacy == null)
            {
                _data = new SaveData();
                StartNewLife();
                return;
            }
            Sanitize();
            if (_data.life.inMatch && _cfg.abandonCountsAsDeath) Die(DeathCause.Abandoned);
            else if (_data.life.inMatch) { _data.life.inMatch = false; Save(); }
        }

        private void Sanitize()
        {
            LifeData l = _data.life;
            if (l.materials == null) l.materials = new List<MaterialStack>();
            if (l.weapons == null) l.weapons = new List<OwnedWeapon>();
            if (l.loadout == null) l.loadout = new List<int>();
            if (l.talents == null) l.talents = new List<string>();
            if (l.offeredTalents == null) l.offeredTalents = new List<string>();
            if (_data.legacy.knownBlueprints == null) _data.legacy.knownBlueprints = new List<string>();
            if (l.forgeLevel < 1) l.forgeLevel = 1;
            if (l.forgeLevel > _cfg.MaxForgeLevel) l.forgeLevel = _cfg.MaxForgeLevel;
            if (l.level < 1) l.level = 1;
            l.loadout.RemoveAll(uid => FindWeapon(uid) == null);
            EnsureStarterBlueprints();
        }

        private void StartNewLife()
        {
            int lives = _data.legacy.lives + 1;
            _data.legacy.lives = lives;
            _data.life = new LifeData { generation = lives };
            Grant(_cfg.startingKit, 1f);
            EnsureStarterBlueprints();
            Save();
        }

        private void EnsureStarterBlueprints()
        {
            if (_cfg.blueprints == null) return;
            foreach (var b in _cfg.blueprints)
                if (b != null && b.knownFromStart && !_data.legacy.knownBlueprints.Contains(b.id))
                    _data.legacy.knownBlueprints.Add(b.id);
        }

        private void Save()
        {
            _store.Save(_data);
            Changed?.Invoke();
        }

        public void AcknowledgeReports()
        {
            LastLifeLost = null;
            LastExtraction = null;
        }

        // ---------------- Wallet ----------------

        public int GetMaterial(string id)
        {
            foreach (var m in _data.life.materials) if (m.materialId == id) return m.amount;
            return 0;
        }

        private void AddMaterial(string id, int amount)
        {
            if (amount == 0 || string.IsNullOrEmpty(id)) return;
            foreach (var m in _data.life.materials)
            {
                if (m.materialId != id) continue;
                m.amount = Math.Max(0, m.amount + amount);
                return;
            }
            if (amount > 0) _data.life.materials.Add(new MaterialStack { materialId = id, amount = amount });
        }

        public static int Scaled(int amount, float multiplier) => (int)Math.Ceiling(amount * multiplier - 1e-4);

        public bool CanAfford(Cost cost, float multiplier = 1f)
        {
            if (cost == null) return true;
            if (_data.life.silver < Scaled(cost.silver, multiplier)) return false;
            if (cost.materials != null)
                foreach (var m in cost.materials)
                    if (GetMaterial(m.materialId) < Scaled(m.amount, multiplier)) return false;
            return true;
        }

        private void Pay(Cost cost, float multiplier)
        {
            if (cost == null) return;
            _data.life.silver -= Scaled(cost.silver, multiplier);
            if (cost.materials != null)
                foreach (var m in cost.materials) AddMaterial(m.materialId, -Scaled(m.amount, multiplier));
        }

        private void Grant(Cost cost, float multiplier)
        {
            if (cost == null) return;
            _data.life.silver += Scaled(cost.silver, multiplier);
            if (cost.materials != null)
                foreach (var m in cost.materials) AddMaterial(m.materialId, Scaled(m.amount, multiplier));
        }

        // ---------------- Forge (lò rèn) ----------------

        public int ForgeLevel => _data.life.forgeLevel;
        public bool ForgeAtMax => ForgeLevel >= _cfg.MaxForgeLevel;

        /// <summary>Price of the next forge level, or null at max.</summary>
        public Cost NextForgeCost => ForgeAtMax ? null : _cfg.forgeLevels[ForgeLevel].upgradeCost;

        public ActionResult UpgradeForge()
        {
            if (_data.life.inMatch) return ActionResult.InMatch;
            if (ForgeAtMax) return ActionResult.MaxLevel;
            Cost cost = NextForgeCost;
            if (!CanAfford(cost)) return ActionResult.NotEnough;
            Pay(cost, 1f);
            _data.life.forgeLevel++;
            Save();
            return ActionResult.Ok;
        }

        public bool KnowsBlueprint(string blueprintId) => _data.legacy.knownBlueprints.Contains(blueprintId);

        public float ForgeCostMultiplier(string blueprintId)
        {
            BlueprintDef b = _cfg.FindBlueprint(blueprintId);
            return b != null ? b.costMultiplier : 1f;
        }

        /// <summary>Why forging <paramref name="blueprintId"/> in <paramref name="tierId"/> is (not) possible right now.</summary>
        public ActionResult CanForge(string blueprintId, string tierId)
        {
            if (_data.life.inMatch) return ActionResult.InMatch;
            BlueprintDef b = _cfg.FindBlueprint(blueprintId);
            WeaponTierDef t = _cfg.FindTier(tierId);
            if (b == null || t == null) return ActionResult.Invalid;
            if (!KnowsBlueprint(blueprintId)) return ActionResult.UnknownBlueprint;
            if (ForgeLevel < t.requiredForgeLevel) return ActionResult.ForgeTooLow;
            if (_data.life.weapons.Count >= _cfg.armorySize) return ActionResult.ArmoryFull;
            if (!CanAfford(t.forgeCost, b.costMultiplier)) return ActionResult.NotEnough;
            return ActionResult.Ok;
        }

        public ActionResult Forge(string blueprintId, string tierId, out OwnedWeapon weapon)
        {
            weapon = null;
            ActionResult r = CanForge(blueprintId, tierId);
            if (r != ActionResult.Ok) return r;
            BlueprintDef b = _cfg.FindBlueprint(blueprintId);
            WeaponTierDef t = _cfg.FindTier(tierId);
            Pay(t.forgeCost, b.costMultiplier);
            weapon = new OwnedWeapon { uid = _data.life.nextWeaponUid++, blueprintId = blueprintId, tierId = tierId, refine = 0 };
            _data.life.weapons.Add(weapon);
            if (_data.life.loadout.Count < _cfg.loadoutSlots) _data.life.loadout.Add(weapon.uid);
            Save();
            return ActionResult.Ok;
        }

        public OwnedWeapon FindWeapon(int uid)
        {
            foreach (var w in _data.life.weapons) if (w.uid == uid) return w;
            return null;
        }

        /// <summary>Melts a weapon down: returns half of the tier's forge materials (rounded down). Frees an armoury slot.</summary>
        public ActionResult Salvage(int uid)
        {
            if (_data.life.inMatch) return ActionResult.InMatch;
            OwnedWeapon w = FindWeapon(uid);
            if (w == null) return ActionResult.Invalid;
            WeaponTierDef t = _cfg.FindTier(w.tierId);
            if (t != null && t.forgeCost?.materials != null)
                foreach (var m in t.forgeCost.materials) AddMaterial(m.materialId, m.amount / 2);
            _data.life.weapons.Remove(w);
            _data.life.loadout.Remove(uid);
            Save();
            return ActionResult.Ok;
        }

        // ---------------- Refining (tinh luyện) ----------------

        public int RefineCap => ForgeLevel * _cfg.refineCapPerForgeLevel;

        /// <summary>Price of refining the weapon to its next level (n = refine + 1).</summary>
        public Cost RefineCost(OwnedWeapon w)
        {
            if (w == null) return null;
            WeaponTierDef t = _cfg.FindTier(w.tierId);
            int n = w.refine + 1;
            var cost = new Cost(_cfg.refineSilverBase * n);
            if (t != null && !string.IsNullOrEmpty(t.refineMaterialId) && _cfg.refineMaterialBase > 0)
                cost.materials = new[] { new MaterialAmount(t.refineMaterialId, _cfg.refineMaterialBase * n) };
            return cost;
        }

        public ActionResult CanRefine(int uid)
        {
            if (_data.life.inMatch) return ActionResult.InMatch;
            OwnedWeapon w = FindWeapon(uid);
            if (w == null) return ActionResult.Invalid;
            if (w.refine >= RefineCap) return ForgeAtMax ? ActionResult.MaxLevel : ActionResult.ForgeTooLow;
            if (!CanAfford(RefineCost(w))) return ActionResult.NotEnough;
            return ActionResult.Ok;
        }

        public ActionResult Refine(int uid)
        {
            ActionResult r = CanRefine(uid);
            if (r != ActionResult.Ok) return r;
            OwnedWeapon w = FindWeapon(uid);
            Pay(RefineCost(w), 1f);
            w.refine++;
            Save();
            return ActionResult.Ok;
        }

        // ---------------- Loadout (hành trang) ----------------

        public bool InLoadout(int uid) => _data.life.loadout.Contains(uid);

        public ActionResult ToggleLoadout(int uid)
        {
            if (_data.life.inMatch) return ActionResult.InMatch;
            if (FindWeapon(uid) == null) return ActionResult.Invalid;
            if (_data.life.loadout.Remove(uid)) { Save(); return ActionResult.Ok; }
            if (_data.life.loadout.Count >= _cfg.loadoutSlots) return ActionResult.LoadoutFull;
            _data.life.loadout.Add(uid);
            Save();
            return ActionResult.Ok;
        }

        // ---------------- Stats ----------------

        public float StatBonus(StatKind stat)
        {
            float sum = 0f;
            foreach (var id in _data.life.talents)
            {
                TalentDef t = _cfg.FindTalent(id);
                if (t != null && t.stat == stat) sum += t.amount;
            }
            return sum;
        }

        /// <summary>Final damage multiplier of a forged weapon: tier × refine × Lực tay.</summary>
        public float WeaponDamageMultiplier(OwnedWeapon w)
        {
            WeaponTierDef t = w != null ? _cfg.FindTier(w.tierId) : null;
            float tier = t != null ? t.damageMultiplier : 1f;
            float refine = 1f + (w != null ? w.refine : 0) * _cfg.refineDamagePerLevel;
            return tier * refine * BareHandsDamageMultiplier;
        }

        /// <summary>Damage multiplier from talents only (applies to bare hands too).</summary>
        public float BareHandsDamageMultiplier => 1f + StatBonus(StatKind.DamagePercent) / 100f;

        public string WeaponName(OwnedWeapon w)
        {
            if (w == null) return "";
            BlueprintDef b = _cfg.FindBlueprint(w.blueprintId);
            WeaponTierDef t = _cfg.FindTier(w.tierId);
            string name = (b != null ? b.displayName : w.blueprintId) + " " + (t != null ? t.displayName : w.tierId);
            return w.refine > 0 ? name + " +" + w.refine : name;
        }

        // ---------------- Levels & talents (tu luyện) ----------------

        public int XpToNext => _cfg.XpToNext(_data.life.level);
        public bool AtMaxLevel => _data.life.level >= _cfg.maxLevel;

        /// <summary>Adds banked XP; returns levels gained. Each level grants one talent pick.</summary>
        private int AddXp(int amount)
        {
            if (amount <= 0) return 0;
            LifeData l = _data.life;
            l.xp += amount;
            int gained = 0;
            while (l.level < _cfg.maxLevel && l.xp >= _cfg.XpToNext(l.level))
            {
                l.xp -= _cfg.XpToNext(l.level);
                l.level++;
                l.pendingTalentPicks++;
                gained++;
            }
            if (l.level >= _cfg.maxLevel) l.xp = 0;
            return gained;
        }

        /// <summary>The talents offered for the next pick (rolled once, then kept until chosen).</summary>
        public IReadOnlyList<string> OfferedTalents
        {
            get
            {
                LifeData l = _data.life;
                if (l.pendingTalentPicks > 0 && l.offeredTalents.Count == 0 && _cfg.talents != null && _cfg.talents.Length > 0)
                {
                    var rng = NextRng();
                    var pool = new List<string>();
                    foreach (var t in _cfg.talents) if (t != null) pool.Add(t.id);
                    int n = Math.Min(_cfg.talentChoices, pool.Count);
                    for (int i = 0; i < n; i++)
                    {
                        int k = rng.Next(pool.Count);
                        l.offeredTalents.Add(pool[k]);
                        pool.RemoveAt(k);
                    }
                    Save();
                }
                return l.offeredTalents;
            }
        }

        public ActionResult ChooseTalent(int index)
        {
            if (_data.life.inMatch) return ActionResult.InMatch;
            IReadOnlyList<string> offered = OfferedTalents;
            if (_data.life.pendingTalentPicks <= 0 || index < 0 || index >= offered.Count) return ActionResult.Invalid;
            _data.life.talents.Add(offered[index]);
            _data.life.offeredTalents.Clear();
            _data.life.pendingTalentPicks--;
            Save();
            return ActionResult.Ok;
        }

        private Random NextRng()
        {
            _data.rngState = unchecked(_data.rngState * 1103515245 + 12345) & 0x7fffffff;
            return new Random(_data.rngState);
        }

        // ---------------- Match ----------------

        /// <summary>The weapons carried in. Marks the life as "in match" and saves BEFORE the match starts.</summary>
        public List<OwnedWeapon> BeginMatch()
        {
            var carried = new List<OwnedWeapon>();
            foreach (int uid in _data.life.loadout)
            {
                OwnedWeapon w = FindWeapon(uid);
                if (w != null) carried.Add(w);
            }
            _data.life.inMatch = true;
            Save();
            return carried;
        }

        /// <summary>
        /// The player reached the boat alive: bank silver, materials and XP, learn blueprints from scrolls,
        /// and lose the carried weapons that were dropped or swapped during the match.
        /// </summary>
        public ExtractionReport CompleteMatch(MatchLoot loot, bool cleared, ICollection<int> keptWeaponUids)
        {
            var report = new ExtractionReport { Cleared = cleared };
            if (!_data.life.inMatch) return report;
            LifeData l = _data.life;

            LootBundle bank = report.Banked;
            if (loot != null)
            {
                bank.Add(loot.Carried);
                bank.Silver += loot.BotKills * _cfg.silverPerBotKill;
                bank.Xp += loot.BotKills * _cfg.xpPerBotKill;
                l.kills += loot.BotKills;
                l.beastKills += loot.BeastKills;
            }
            bank.Silver += _cfg.extractSilver + (cleared ? _cfg.clearBonusSilver : 0);

            l.silver += bank.Silver;
            foreach (var m in bank.Materials) AddMaterial(m.materialId, m.amount);
            report.LevelsGained = AddXp(bank.Xp);

            var rng = NextRng();
            for (int s = 0; s < bank.Scrolls; s++)
            {
                var unknown = new List<string>();
                foreach (var b in _cfg.blueprints) if (b != null && !KnowsBlueprint(b.id)) unknown.Add(b.id);
                if (unknown.Count == 0) { l.silver += _cfg.extractSilver; continue; } // nothing left to learn: sold
                string learned = unknown[rng.Next(unknown.Count)];
                _data.legacy.knownBlueprints.Add(learned);
                report.LearnedBlueprints.Add(learned);
            }

            if (keptWeaponUids != null)
            {
                foreach (int uid in l.loadout.ToArray())
                {
                    if (keptWeaponUids.Contains(uid)) continue;
                    report.LostWeaponUids.Add(uid);
                    l.weapons.RemoveAll(w => w.uid == uid);
                    l.loadout.Remove(uid);
                }
            }

            l.matchesSurvived++;
            l.inMatch = false;
            UpdateRecords();
            LastExtraction = report;
            Save();
            return report;
        }

        /// <summary>The player died: the whole life is wiped. Only blueprint knowledge and records remain.</summary>
        public LifeLostReport Die(DeathCause cause = DeathCause.Killed)
        {
            LifeData l = _data.life;
            int mats = 0;
            foreach (var m in l.materials) mats += m.amount;
            var report = new LifeLostReport
            {
                Cause = cause,
                Generation = l.generation,
                Level = l.level,
                Silver = l.silver,
                MaterialTotal = mats,
                Weapons = l.weapons.Count,
                ForgeLevel = l.forgeLevel,
                MatchesSurvived = l.matchesSurvived,
            };
            UpdateRecords();
            _data.legacy.deaths++;
            LastLifeLost = report;
            StartNewLife();
            return report;
        }

        private void UpdateRecords()
        {
            LegacyData g = _data.legacy;
            LifeData l = _data.life;
            g.bestMatchesSurvived = Math.Max(g.bestMatchesSurvived, l.matchesSurvived);
            g.bestLevel = Math.Max(g.bestLevel, l.level);
            g.bestKills = Math.Max(g.bestKills, l.kills);
        }
    }
}
