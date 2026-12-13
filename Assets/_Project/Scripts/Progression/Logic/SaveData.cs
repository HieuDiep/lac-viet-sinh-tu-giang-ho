using System;
using System.Collections.Generic;

namespace LacViet.Progression
{
    [Serializable]
    public sealed class MaterialStack
    {
        public string materialId;
        public int amount;
    }

    /// <summary>A weapon forged at the village forge.</summary>
    [Serializable]
    public sealed class OwnedWeapon
    {
        public int uid;
        public string blueprintId;
        public string tierId;
        public int refine;
    }

    /// <summary>
    /// Everything that belongs to the current life (đời). Lost completely on death — "một mạng".
    /// </summary>
    [Serializable]
    public sealed class LifeData
    {
        public int generation = 1;
        public int silver;
        public List<MaterialStack> materials = new List<MaterialStack>();
        public int forgeLevel = 1;
        public List<OwnedWeapon> weapons = new List<OwnedWeapon>();
        public int nextWeaponUid = 1;
        /// <summary>Uids of weapons carried into the next match.</summary>
        public List<int> loadout = new List<int>();
        public int level = 1;
        public int xp;
        public int pendingTalentPicks;
        public List<string> talents = new List<string>();
        /// <summary>Choices currently offered for the next pick (kept so re-opening the game cannot re-roll them).</summary>
        public List<string> offeredTalents = new List<string>();
        public int matchesSurvived;
        public int kills;
        public int beastKills;
        /// <summary>True between entering a match and its result. Still true on load = the game was quit mid-match.</summary>
        public bool inMatch;
    }

    /// <summary>What survives death (truyền thừa): blueprint knowledge and records only. No items, no silver.</summary>
    [Serializable]
    public sealed class LegacyData
    {
        public List<string> knownBlueprints = new List<string>();
        public int lives;
        public int deaths;
        public int bestMatchesSurvived;
        public int bestLevel = 1;
        public int bestKills;
    }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public LifeData life = new LifeData();
        public LegacyData legacy = new LegacyData();
        /// <summary>Monotonic seed so talent offers and scroll picks differ between sessions but stay reproducible in tests.</summary>
        public int rngState = 12345;
    }

    /// <summary>Where the save lives. PlayerPrefs on device (Android, Web IndexedDB), memory in tests.</summary>
    public interface IProfileStore
    {
        /// <summary>Null when there is no save yet.</summary>
        SaveData Load();
        void Save(SaveData data);
        void Delete();
    }

    public sealed class MemoryProfileStore : IProfileStore
    {
        public SaveData Stored;
        public int SaveCount;

        public SaveData Load() => Stored;

        public void Save(SaveData data)
        {
            Stored = data;
            SaveCount++;
        }

        public void Delete() => Stored = null;
    }
}
