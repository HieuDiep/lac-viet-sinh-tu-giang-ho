using UnityEngine;

namespace LacViet.World
{
    /// <summary>Asset holding the Hạ Long map settings (Assets/_Project/Config/World/HaLongMap.asset).</summary>
    [CreateAssetMenu(menuName = "LacViet/World/Ha Long Map Config", fileName = "HaLongMap")]
    public sealed class HaLongMapConfig : ScriptableObject
    {
        public HaLongMapSettings settings = HaLongMapSettings.CreateDefault();

        private HaLongHeightField _field;

        /// <summary>Height field for the current settings (rebuilt after Inspector edits).</summary>
        public HaLongHeightField Field => _field ?? (_field = new HaLongHeightField(settings));

        private void OnValidate() => _field = null;
    }
}
