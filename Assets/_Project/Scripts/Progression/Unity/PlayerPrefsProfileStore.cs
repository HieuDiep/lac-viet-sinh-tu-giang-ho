using UnityEngine;

namespace LacViet.Progression
{
    /// <summary>Save in PlayerPrefs as JSON: works on Android, Windows and Web (IndexedDB) without file permissions.</summary>
    public sealed class PlayerPrefsProfileStore : IProfileStore
    {
        public const string DefaultKey = "lacviet.survival.save";
        private readonly string _key;

        public PlayerPrefsProfileStore(string key = DefaultKey) { _key = key; }

        public SaveData Load()
        {
            if (!PlayerPrefs.HasKey(_key)) return null;
            string json = PlayerPrefs.GetString(_key);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<SaveData>(json); }
            catch (System.Exception e)
            {
                Debug.LogError("[Progression] Corrupt save, starting a new life: " + e.Message);
                return null;
            }
        }

        public void Save(SaveData data)
        {
            PlayerPrefs.SetString(_key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }
    }
}
