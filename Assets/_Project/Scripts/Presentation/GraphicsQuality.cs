using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LacViet.Presentation
{
    public enum GraphicsTier { Low = 0, Medium = 1, High = 2 }

    /// <summary>Numbers behind one quality tier. Pure data so it can be unit-tested.</summary>
    public readonly struct TierSettings
    {
        /// <summary>Rendered vertical resolution the render scale aims for (phones have 2-3x pixel density).</summary>
        public readonly int TargetHeight;
        public readonly int Msaa;
        public readonly float ShadowDistance;
        public readonly bool SoftShadows;
        public readonly bool PostProcessing;
        public readonly int TargetFps;
        public readonly float LodBias;

        public TierSettings(int targetHeight, int msaa, float shadowDistance, bool softShadows, bool post, int fps, float lodBias)
        {
            TargetHeight = targetHeight;
            Msaa = msaa;
            ShadowDistance = shadowDistance;
            SoftShadows = softShadows;
            PostProcessing = post;
            TargetFps = fps;
            LodBias = lodBias;
        }

        public static TierSettings For(GraphicsTier tier)
        {
            switch (tier)
            {
                case GraphicsTier.Low: return new TierSettings(540, 1, 25f, false, false, 30, 0.7f);
                case GraphicsTier.High: return new TierSettings(1080, 4, 60f, true, true, 60, 1.5f);
                default: return new TierSettings(720, 2, 40f, true, true, 60, 1f);
            }
        }

        /// <summary>Render scale for a screen of the given pixel height, clamped to [0.4, 1].</summary>
        public float RenderScale(int screenHeight)
            => screenHeight <= 0 ? 1f : Mathf.Clamp(TargetHeight / (float)screenHeight, 0.4f, 1f);
    }

    /// <summary>
    /// Thấp / Trung bình / Cao graphics options (T-094). Applies render scale, MSAA, shadow distance and softness,
    /// post-processing, LOD bias and the frame-rate cap; remembers the choice in PlayerPrefs. Phones and the Web
    /// default to Medium, desktops to High. In the Editor the URP asset is left untouched (it is a project file).
    /// No FPS figure is claimed here: the on-screen counter (<see cref="FpsCounter"/>) is how a device is measured.
    /// </summary>
    public sealed class GraphicsQuality : MonoBehaviour
    {
        public const string PrefKey = "lv_gfx_tier";

        [SerializeField] private Camera targetCamera;
        [SerializeField] private Light sun;

        private int _appliedHeight = -1;

        public GraphicsTier Tier { get; private set; } = GraphicsTier.Medium;
        public static GraphicsQuality Instance { get; private set; }
        public event System.Action<GraphicsTier> Changed;

        public static GraphicsTier DefaultTier =>
            Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? GraphicsTier.Medium : GraphicsTier.High;

        public void Setup(Camera cam, Light mainLight)
        {
            targetCamera = cam;
            sun = mainLight;
        }

        private void Awake()
        {
            Instance = this;
            int saved = PlayerPrefs.GetInt(PrefKey, (int)DefaultTier);
            Tier = (GraphicsTier)Mathf.Clamp(saved, 0, 2);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start() => Apply(Tier, false);

        private void Update()
        {
            // Rotating the phone or resizing the browser changes the pixel height the render scale is based on.
            if (Screen.height != _appliedHeight) ApplyResolution(TierSettings.For(Tier));
        }

        public void SetTier(GraphicsTier tier) => Apply(tier, true);

        private void Apply(GraphicsTier tier, bool save)
        {
            Tier = tier;
            if (save)
            {
                PlayerPrefs.SetInt(PrefKey, (int)tier);
                PlayerPrefs.Save();
            }
            TierSettings s = TierSettings.For(tier);
            QualitySettings.lodBias = s.LodBias;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = s.TargetFps;

            if (sun == null) sun = RenderSettings.sun;
            if (sun != null && sun.shadows != LightShadows.None)
                sun.shadows = s.SoftShadows ? LightShadows.Soft : LightShadows.Hard;

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                var data = targetCamera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = s.PostProcessing;
                // MSAA handles edges on Medium/High; Low skips anti-aliasing entirely to save fill rate.
                data.antialiasing = AntialiasingMode.None;
                targetCamera.allowMSAA = s.Msaa > 1;
            }
            ApplyResolution(s);
            Changed?.Invoke(tier);
        }

        private void ApplyResolution(TierSettings s)
        {
            _appliedHeight = Screen.height;
#if !UNITY_EDITOR
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = s.RenderScale(Screen.height);
                urp.msaaSampleCount = s.Msaa;
                urp.shadowDistance = s.ShadowDistance;
            }
#endif
        }

        public static string Label(GraphicsTier tier)
        {
            switch (tier)
            {
                case GraphicsTier.Low: return "Thấp";
                case GraphicsTier.High: return "Cao";
                default: return "Trung bình";
            }
        }
    }
}
