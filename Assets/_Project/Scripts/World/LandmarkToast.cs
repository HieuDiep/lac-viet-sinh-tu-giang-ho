using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.World
{
    /// <summary>Serialised landmark (written by the scene builder from the generated layout).</summary>
    [Serializable]
    public sealed class LandmarkEntry
    {
        public string id;
        public string displayName;
        public LandmarkKind kind;
        public Vector2 center;   // x, z
        public float radius;

        public ResolvedLandmark ToResolved() => new ResolvedLandmark
        {
            Id = id, DisplayName = displayName, Kind = kind, Center = new MapPoint(center.x, center.y), Radius = radius,
        };
    }

    /// <summary>
    /// Shows the landmark name ("Làng Chài Cửa Vạn") at the top of the screen when the player walks into it, fading
    /// out after a few seconds. Checks a few times per second, allocation-free after Start.
    /// </summary>
    public sealed class LandmarkToast : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Text label;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform banner;
        [SerializeField] private float holdSeconds = 3f;
        [SerializeField] private float fadeSeconds = 0.8f;
        [SerializeField] private float checkInterval = 0.25f;
        [SerializeField] private List<LandmarkEntry> landmarks = new List<LandmarkEntry>();

        private LandmarkTracker _tracker;
        private float _shownAt = -100f;
        private float _nextCheck;

        public event Action<ResolvedLandmark> Entered;
        public LandmarkTracker Tracker => _tracker;
        public IReadOnlyList<LandmarkEntry> Entries => landmarks;
        public string CurrentText => label != null ? label.text : null;

        public void Setup(Transform player, Text text, CanvasGroup canvasGroup, RectTransform bannerRect, List<LandmarkEntry> entries)
        {
            target = player;
            label = text;
            group = canvasGroup;
            banner = bannerRect;
            landmarks = entries;
        }

        private void Start()
        {
            var list = new List<ResolvedLandmark>(landmarks.Count);
            foreach (LandmarkEntry e in landmarks) list.Add(e.ToResolved());
            _tracker = new LandmarkTracker(list);
            if (group != null) group.alpha = 0f;
            // Keep the banner below the notch / status bar.
            var canvas = GetComponentInParent<Canvas>();
            if (banner != null && canvas != null && canvas.scaleFactor > 0f)
            {
                float topInset = Screen.height - Screen.safeArea.yMax;
                banner.anchoredPosition -= new Vector2(0f, topInset / canvas.scaleFactor);
            }
        }

        private void Update()
        {
            if (_tracker == null || target == null) return;
            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + checkInterval;
                Vector3 p = target.position;
                int idx = _tracker.Update(new MapPoint(p.x, p.z));
                if (idx >= 0) Show(_tracker.Landmarks[idx]);
            }
            if (group != null)
            {
                float t = Time.time - _shownAt;
                group.alpha = t < fadeSeconds ? t / fadeSeconds
                    : t < fadeSeconds + holdSeconds ? 1f
                    : Mathf.Clamp01(1f - (t - fadeSeconds - holdSeconds) / fadeSeconds);
            }
        }

        private void Show(ResolvedLandmark lm)
        {
            if (label != null) label.text = lm.DisplayName;
            _shownAt = Time.time;
            Entered?.Invoke(lm);
        }
    }
}
