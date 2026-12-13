using UnityEngine;
using UnityEngine.UI;

namespace LacViet.Presentation
{
    /// <summary>
    /// On-screen frame-rate readout for measuring on a real phone (T-094). Averages over half a second and shows the
    /// average FPS and the worst frame time in that window. Updates the text twice a second (no per-frame strings).
    /// </summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        public const string PrefKey = "lv_show_fps";
        [SerializeField] private Text label;
        [SerializeField] private float window = 0.5f;

        private float _elapsed;
        private int _frames;
        private float _worst;

        public float LastFps { get; private set; }
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 0) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public void Setup(Text text) => label = text;

        private void Update()
        {
            if (label == null) return;
            bool on = Enabled;
            if (label.enabled != on) label.enabled = on;
            if (!on) return;
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            _frames++;
            if (dt > _worst) _worst = dt;
            if (_elapsed < window) return;
            LastFps = _frames / _elapsed;
            label.text = Mathf.RoundToInt(LastFps) + " FPS · chậm nhất " + Mathf.RoundToInt(_worst * 1000f) + " ms";
            label.color = LastFps >= 55f ? new Color(0.6f, 1f, 0.6f) : LastFps >= 28f ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.5f, 0.45f);
            _elapsed = 0f;
            _frames = 0;
            _worst = 0f;
        }
    }
}
