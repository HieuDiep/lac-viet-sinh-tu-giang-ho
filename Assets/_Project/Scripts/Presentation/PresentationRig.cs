using LacViet.CameraSystem;
using LacViet.Combat;
using LacViet.Input.Touch;
using UnityEngine;

namespace LacViet.Presentation
{
    /// <summary>
    /// One object in each combat scene (added by M2SceneBuilder, so the Sinh Tử and Hạ Long scenes inherit it) that
    /// switches on the presentation layer: player HUD, hit feedback, touch button feedback and graphics options.
    /// Pure presentation: removing it leaves gameplay identical.
    /// </summary>
    public sealed class PresentationRig : MonoBehaviour
    {
        [SerializeField] private GameObject player;
        [SerializeField] private ThirdPersonCamera orbitCamera;
        [SerializeField] private Light sun;
        [SerializeField] private TouchControls touch;
        [SerializeField] private TouchButton attackButton;
        [SerializeField] private TouchButton blockButton;
        [SerializeField] private TouchButton interactButton;
        [SerializeField] private TouchButton switchButton;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Font font;

        public PlayerHud Hud { get; private set; }
        public HitFeedback Hits { get; private set; }
        public GraphicsQuality Quality { get; private set; }
        public SettingsMenu Settings { get; private set; }
        public ControlsFeedback Controls { get; private set; }

        public void Setup(GameObject playerObject, ThirdPersonCamera orbit, Light mainLight, TouchControls controls,
            TouchButton attack, TouchButton block, TouchButton interact, TouchButton switchWeapon, Material spark, Font uiFont)
        {
            player = playerObject;
            orbitCamera = orbit;
            sun = mainLight;
            touch = controls;
            attackButton = attack;
            blockButton = block;
            interactButton = interact;
            switchButton = switchWeapon;
            sparkMaterial = spark;
            font = uiFont;
        }

        private void Start()
        {
            Fighter fighter = player != null ? player.GetComponent<Fighter>() : null;
            QingGongController qg = player != null ? player.GetComponent<QingGongController>() : null;

            Hud = gameObject.AddComponent<PlayerHud>();
            Hud.Bind(fighter, qg, font);

            Hits = gameObject.AddComponent<HitFeedback>();
            Hits.Bind(fighter, orbitCamera, sparkMaterial, font);

            Controls = gameObject.AddComponent<ControlsFeedback>();
            Controls.Bind(player, touch, attackButton, blockButton, interactButton, switchButton);

            Quality = gameObject.AddComponent<GraphicsQuality>();
            Quality.Setup(orbitCamera != null ? orbitCamera.GetComponent<Camera>() : Camera.main, sun != null ? sun : RenderSettings.sun);
            Settings = gameObject.AddComponent<SettingsMenu>();
            Settings.Bind(Quality, font);
        }
    }
}
