using UnityEngine;

namespace LacViet.World
{
    /// <summary>
    /// T-094: on phones (iPhone Safari WebGL, Android) pulls the fog and the camera far plane in, so the open map
    /// draws less at once; HaLongTerrain hides chunks past the fog by itself. Desktop keeps the full view.
    /// </summary>
    public sealed class MobileViewDistance : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [Tooltip("Multiplies fog start/end and the far clip plane on mobile.")]
        [Range(0.3f, 1f)] [SerializeField] private float mobileScale = 0.7f;
        [Tooltip("Apply even on desktop (to preview the phone view in the Editor).")]
        [SerializeField] private bool forceInEditor;

        public bool Applied { get; private set; }

        public void Setup(Camera cam, float scale)
        {
            targetCamera = cam;
            mobileScale = scale;
        }

        private void Start()
        {
            if (!Application.isMobilePlatform && !forceInEditor) return;
            Apply();
        }

        public void Apply()
        {
            if (Applied) return;
            Applied = true;
            RenderSettings.fogStartDistance *= mobileScale;
            RenderSettings.fogEndDistance *= mobileScale;
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null) cam.farClipPlane = Mathf.Max(RenderSettings.fogEndDistance + 30f, cam.farClipPlane * mobileScale);
        }
    }
}
