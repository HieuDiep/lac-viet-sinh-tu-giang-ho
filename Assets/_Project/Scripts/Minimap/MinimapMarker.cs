using System.Collections.Generic;
using LacViet.Core;
using UnityEngine;

namespace LacViet.Minimap
{
    public enum MinimapMarkerKind
    {
        /// <summary>Main goal of the match (escape landing). Always shown; default route target.</summary>
        Objective,
        /// <summary>Named place (village, pagoda...). Always shown, tap on the big map to route there.</summary>
        Landmark,
        /// <summary>Supply jar or other loot.</summary>
        Loot,
        /// <summary>Rival hiệp khách (bot or player). Shown only nearby.</summary>
        Rival,
        Beast,
        Boss,
    }

    /// <summary>
    /// Puts its GameObject on the minimap and the big map (T-091). Hidden while the object is inactive, or when the
    /// object (or a parent) is an <see cref="IDamageable"/> that has died. How far away each kind is revealed is set
    /// in <see cref="MinimapStyle"/>, not per marker.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinimapMarker : MonoBehaviour
    {
        private static readonly List<MinimapMarker> s_Active = new List<MinimapMarker>();
        public static IReadOnlyList<MinimapMarker> Active => s_Active;

        [SerializeField] private string id;
        [SerializeField] private string label;
        [SerializeField] private MinimapMarkerKind kind;

        private IDamageable _life;
        private bool _lifeLooked;

        public string Id => id;
        public string Label => label;
        public MinimapMarkerKind Kind => kind;
        public Vector3 Position => transform.position;

        /// <summary>Visible on the map now (enabled and, if it can die, alive).</summary>
        public bool IsShown
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                if (!_lifeLooked)
                {
                    _life = GetComponentInParent<IDamageable>();
                    _lifeLooked = true;
                }
                return _life == null || _life.IsAlive;
            }
        }

        public void Setup(string markerId, string displayLabel, MinimapMarkerKind markerKind)
        {
            id = markerId;
            label = displayLabel;
            kind = markerKind;
        }

        public static MinimapMarker Find(string markerId)
        {
            if (string.IsNullOrEmpty(markerId)) return null;
            for (int i = 0; i < s_Active.Count; i++)
                if (s_Active[i] != null && s_Active[i].id == markerId) return s_Active[i];
            return null;
        }

        private void OnEnable()
        {
            if (!s_Active.Contains(this)) s_Active.Add(this);
        }

        private void OnDisable() => s_Active.Remove(this);
    }
}
