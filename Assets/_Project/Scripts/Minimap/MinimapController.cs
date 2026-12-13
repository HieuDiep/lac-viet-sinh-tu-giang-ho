using System.Collections.Generic;
using LacViet.Input.Touch;
using LacViet.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LacViet.Minimap
{
    /// <summary>
    /// Corner minimap with route guidance, and a full map you open by tapping it (or M) (T-091, T-092).
    /// North-up; the arrow is where the camera looks. A dotted route along the roads leads to the current destination
    /// (the main objective by default, or any landmark tapped on the big map), with "đi hướng này · 320 m" under the
    /// minimap. The UI is built at runtime from <see cref="MinimapStyle"/>, so restyling never touches scenes.
    /// Allocation-free per frame except when the guidance text changes (every 5 m).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private MinimapStyle style;
        [SerializeField] private HaLongMapConfig map;
        [SerializeField] private Texture2D mapTexture;
        [SerializeField] private MapFrame frame;
        [Tooltip("Landmarks as resolved by the layout (offshore ones sit out at sea); used as road hubs.")]
        [SerializeField] private List<LandmarkEntry> landmarks = new List<LandmarkEntry>();
        [SerializeField] private Transform player;
        [Tooltip("Camera whose heading turns the arrows; Camera.main when empty.")]
        [SerializeField] private Transform viewCamera;
        [Tooltip("Marker id routed to when nothing else is chosen (the escape landing).")]
        [SerializeField] private string defaultTargetId;
        [SerializeField] private string mapTitle = "BẢN ĐỒ HẠ LONG";

        private const int MaxIcons = 64;
        private const int MaxDots = 48;
        private const int MaxBigDots = 140;

        private RouteGuide _guide;
        private MinimapMarker _target;
        private Font _font;

        // Corner minimap
        private RectTransform _safe;
        private RectTransform _miniRoot, _miniMap, _miniDots, _miniIcons, _miniArrow, _guideArrow;
        private float _miniInner;
        private readonly List<Image> _icons = new List<Image>();
        private readonly List<Image> _dots = new List<Image>();
        private Text _guideText;
        private int _guideKey = int.MinValue;
        private string _guideLabel;

        // Big map
        private GameObject _bigRoot;
        private RectTransform _bigMap, _bigDots, _bigIcons, _bigArrow;
        private readonly List<Image> _bigDotsPool = new List<Image>();
        private readonly List<(MinimapMarker marker, RectTransform rt, Image icon, Text text)> _bigEntries =
            new List<(MinimapMarker, RectTransform, Image, Text)>();

        public RouteGuide Guide => _guide;
        public MinimapMarker Target => _target;
        public bool BigMapOpen => _bigRoot != null && _bigRoot.activeSelf;
        public string GuideText => _guideText != null ? _guideText.text : null;
        public int VisibleIconCount { get; private set; }
        public int VisibleRouteDots { get; private set; }
        public MinimapStyle Style => style;
        public RectTransform MinimapRect => _miniRoot;

        public string DefaultTargetId { get => defaultTargetId; set => defaultTargetId = value; }

        public void Setup(MinimapStyle minimapStyle, HaLongMapConfig mapConfig, Texture2D picture, MapFrame pictureFrame,
                          List<LandmarkEntry> resolvedLandmarks, Transform playerTransform, Transform cameraTransform, string defaultTarget)
        {
            style = minimapStyle;
            map = mapConfig;
            mapTexture = picture;
            frame = pictureFrame;
            landmarks = resolvedLandmarks ?? new List<LandmarkEntry>();
            player = playerTransform;
            viewCamera = cameraTransform;
            defaultTargetId = defaultTarget;
        }

        private void Awake()
        {
            if (style == null) style = ScriptableObject.CreateInstance<MinimapStyle>();
            var resolved = new List<ResolvedLandmark>();
            foreach (LandmarkEntry e in landmarks) resolved.Add(e.ToResolved());
            HaLongMapSettings settings = map != null ? map.settings : new HaLongMapSettings();
            _guide = new RouteGuide(new RouteGraph(settings, resolved), style.arriveRadius);
            if (frame.halfExtent <= 0f) frame = MapFrame.ForMap(settings);
            _font = style.font != null ? style.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUi();
        }

        private void Start()
        {
            if (viewCamera == null && Camera.main != null) viewCamera = Camera.main.transform;
            ResetToDefaultTarget();
        }

        // ------------------------------------------------------------------ targets

        /// <summary>Routes to <paramref name="marker"/> (null = main objective).</summary>
        public void SetTarget(MinimapMarker marker)
        {
            if (marker == null || !marker.IsShown)
            {
                ResetToDefaultTarget();
                return;
            }
            _target = marker;
            _guide.SetTarget(marker.Id, Flat(marker.Position));
            _guideKey = int.MinValue;
            _guideLabel = marker.Label;
            RefreshBigMapHighlight();
        }

        public void ResetToDefaultTarget()
        {
            MinimapMarker def = MinimapMarker.Find(defaultTargetId);
            if (def == null)
            {
                // No main objective in this scene (map test scene): nearest unvisited landmark is a fine default.
                for (int i = 0; i < MinimapMarker.Active.Count; i++)
                    if (MinimapMarker.Active[i].Kind == MinimapMarkerKind.Objective) { def = MinimapMarker.Active[i]; break; }
            }
            if (def == null)
            {
                _target = null;
                _guide.ClearTarget();
                _guideLabel = null;
                _guideKey = int.MinValue;
                RefreshBigMapHighlight();
                return;
            }
            _target = def;
            _guide.SetTarget(def.Id, Flat(def.Position));
            _guideLabel = def.Label;
            _guideKey = int.MinValue;
            RefreshBigMapHighlight();
        }

        public void OpenBigMap()
        {
            if (_bigRoot == null) return;
            RebuildBigMapEntries();
            _bigRoot.SetActive(true);
            UpdateBigMap();
        }

        public void CloseBigMap()
        {
            if (_bigRoot != null) _bigRoot.SetActive(false);
        }

        public void ToggleBigMap()
        {
            if (BigMapOpen) CloseBigMap();
            else OpenBigMap();
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) ToggleBigMap();
                else if (kb.escapeKey.wasPressedThisFrame && BigMapOpen) CloseBigMap();
            }
            if (player == null) return;
            if (BigMapOpen && !PlayerAlive()) CloseBigMap(); // let the result screen show
            if (viewCamera == null && Camera.main != null) viewCamera = Camera.main.transform;

            MapPoint p = Flat(player.position);
            if (_target != null)
            {
                if (!_target.IsShown) ResetToDefaultTarget();
                else _guide.MoveTarget(Flat(_target.Position));
            }
            _guide.Update(Time.deltaTime, p);
            if (_target != null && _target.Kind == MinimapMarkerKind.Landmark && _guide.Arrived) ResetToDefaultTarget();

            float heading = viewCamera != null ? viewCamera.eulerAngles.y : player.eulerAngles.y;
            UpdateMinimap(p, heading);
            UpdateGuide(p, heading);
            if (BigMapOpen) UpdateBigMap();
        }

        private void UpdateMinimap(MapPoint p, float heading)
        {
            MapPoint uv = frame.ToUv(p);
            _miniMap.anchoredPosition = new Vector2((0.5f - uv.x) * _miniMap.sizeDelta.x, (0.5f - uv.z) * _miniMap.sizeDelta.y);
            _miniArrow.localEulerAngles = new Vector3(0f, 0f, -heading);

            // Route dots from the player outwards, until the minimap edge.
            int dot = 0;
            IReadOnlyList<MapPoint> route = _guide.Route;
            if (_guide.HasTarget && route.Count >= 2 && !_guide.Arrived)
            {
                float spacing = style.routeDotSpacing, carry = spacing * 0.6f;
                for (int i = 1; i < route.Count && dot < MaxDots; i++)
                {
                    MapPoint a = route[i - 1], b = route[i];
                    float len = MapPoint.Distance(a, b);
                    bool outside = false;
                    for (float t = carry; t < len && dot < MaxDots; t += spacing)
                    {
                        MapPoint q = a + (b - a) * (t / len);
                        if (!MapFrame.ToView(q, p, style.viewRadius, 0.92f, out MapPoint local)) { outside = true; break; }
                        Image d = _dots[dot++];
                        d.rectTransform.anchoredPosition = new Vector2(local.x, local.z) * (_miniInner * 0.5f);
                        if (!d.enabled) d.enabled = true;
                    }
                    if (outside) break;
                    carry = NextCarry(carry, len, spacing);
                }
            }
            for (int i = dot; i < _dots.Count; i++) if (_dots[i].enabled) _dots[i].enabled = false;
            VisibleRouteDots = dot;

            // Markers: within reveal distance, inside the circle; the route target is pinned to the edge when far.
            int icon = 0;
            IReadOnlyList<MinimapMarker> markers = MinimapMarker.Active;
            for (int i = 0; i < markers.Count && icon < MaxIcons; i++)
            {
                MinimapMarker m = markers[i];
                if (m == null || !m.IsShown) continue;
                MapPoint w = Flat(m.Position);
                float reveal = style.RevealRadius(m.Kind);
                if (reveal < 0f || (reveal > 0f && MapPoint.Distance(w, p) > reveal)) continue;
                bool isTarget = m == _target;
                bool inside = MapFrame.ToView(w, p, style.viewRadius, 0.9f, out MapPoint local);
                if (!inside && !isTarget) continue;
                Image img = _icons[icon++];
                float size = style.IconSize(m.Kind) * (isTarget ? 1.3f : 1f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.anchoredPosition = new Vector2(local.x, local.z) * (_miniInner * 0.5f);
                img.sprite = m.Kind == MinimapMarkerKind.Landmark ? RingSprite : CircleSprite;
                img.color = style.ColorOf(m.Kind);
                if (!img.enabled) img.enabled = true;
            }
            for (int i = icon; i < _icons.Count; i++) if (_icons[i].enabled) _icons[i].enabled = false;
            VisibleIconCount = icon;
        }

        private void UpdateGuide(MapPoint p, float heading)
        {
            bool show = _guide.HasTarget && _guideLabel != null;
            if (_guideText.transform.parent.gameObject.activeSelf != show) _guideText.transform.parent.gameObject.SetActive(show);
            if (!show) return;
            float bearing = _guide.BearingFrom(p);
            _guideArrow.localEulerAngles = new Vector3(0f, 0f, -(bearing - heading));
            int key = _guide.Arrived ? -1 : Mathf.RoundToInt(_guide.RemainingDistance / 5f);
            if (key == _guideKey) return;
            _guideKey = key;
            _guideText.text = _guide.Arrived ? _guideLabel + " · đã tới" : $"{_guideLabel} · {key * 5} m";
        }

        private void UpdateBigMap()
        {
            Vector2 size = _bigMap.rect.size;
            MapPoint p = player != null ? Flat(player.position) : new MapPoint(0f, 0f);
            _bigArrow.anchoredPosition = UvToBig(frame.ToUv(p), size);
            float heading = viewCamera != null ? viewCamera.eulerAngles.y : (player != null ? player.eulerAngles.y : 0f);
            _bigArrow.localEulerAngles = new Vector3(0f, 0f, -heading);

            int dot = 0;
            IReadOnlyList<MapPoint> route = _guide.Route;
            if (_guide.HasTarget && route.Count >= 2)
            {
                float spacing = style.bigMapRouteDotSpacing, carry = 0f;
                for (int i = 1; i < route.Count && dot < MaxBigDots; i++)
                {
                    MapPoint a = route[i - 1], b = route[i];
                    float len = MapPoint.Distance(a, b);
                    for (float t = carry; t < len && dot < MaxBigDots; t += spacing)
                    {
                        Image d = _bigDotsPool[dot++];
                        d.rectTransform.anchoredPosition = UvToBig(frame.ToUv(a + (b - a) * (t / len)), size);
                        if (!d.enabled) d.enabled = true;
                    }
                    carry = NextCarry(carry, len, spacing);
                }
            }
            for (int i = dot; i < _bigDotsPool.Count; i++) if (_bigDotsPool[i].enabled) _bigDotsPool[i].enabled = false;

            for (int i = 0; i < _bigEntries.Count; i++)
            {
                var e = _bigEntries[i];
                bool shown = e.marker != null && e.marker.IsShown && RevealedOnBigMap(e.marker, p);
                if (e.rt.gameObject.activeSelf != shown) e.rt.gameObject.SetActive(shown);
                if (shown) e.rt.anchoredPosition = UvToBig(frame.ToUv(Flat(e.marker.Position)), size);
            }
        }

        private bool RevealedOnBigMap(MinimapMarker m, MapPoint p)
        {
            float reveal = style.RevealRadius(m.Kind);
            return reveal == 0f || (reveal > 0f && MapPoint.Distance(Flat(m.Position), p) <= reveal);
        }

        /// <summary>Distance into the next segment of the first dot, so dots stay evenly spaced across corners.</summary>
        private static float NextCarry(float carry, float segmentLength, float spacing)
        {
            if (carry >= segmentLength) return carry - segmentLength;
            float placed = Mathf.Floor((segmentLength - carry) / spacing);
            float last = carry + placed * spacing;
            if (last >= segmentLength) last -= spacing;
            return last + spacing - segmentLength;
        }

        private static Vector2 UvToBig(MapPoint uv, Vector2 size) => new Vector2((uv.x - 0.5f) * size.x, (uv.z - 0.5f) * size.y);

        private LacViet.Core.IDamageable _playerLife;
        private bool _playerLifeLooked;

        private bool PlayerAlive()
        {
            if (!player.gameObject.activeInHierarchy) return false;
            if (!_playerLifeLooked)
            {
                _playerLife = player.GetComponent<LacViet.Core.IDamageable>();
                _playerLifeLooked = true;
            }
            return _playerLife == null || _playerLife.IsAlive;
        }

        private static MapPoint Flat(Vector3 v) => new MapPoint(v.x, v.z);

        // ------------------------------------------------------------------ UI construction

        private Sprite CircleSprite => style.circleSprite != null ? style.circleSprite : MinimapSprites.Circle;
        private Sprite RingSprite => style.ringSprite != null ? style.ringSprite : MinimapSprites.Ring;
        private Sprite ArrowSprite => style.arrowSprite != null ? style.arrowSprite : MinimapSprites.Arrow;

        private void BuildUi()
        {
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            _safe = CreateCanvas("MinimapCanvas", style.sortingOrder);
            BuildMinimap();
            BuildGuide();
            // The big map gets its own canvas above every HUD so nothing draws over it.
            BuildBigMap(CreateCanvas("BigMapCanvas", style.bigMapSortingOrder));
        }

        private RectTransform CreateCanvas(string name, int order)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform safe = Rect("Safe", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeArea>();
            return safe;
        }

        private void BuildMinimap()
        {
            float s = style.size;
            _miniRoot = Rect("Minimap", _safe, Vector2.one, Vector2.one, new Vector2(-style.margin.x - s, -style.margin.y - s),
                             new Vector2(-style.margin.x, -style.margin.y));
            Image frameImg = Img("Frame", _miniRoot, CircleSprite, style.frameColor, true);
            Stretch(frameImg.rectTransform, 0f);
            var button = _miniRoot.gameObject.AddComponent<Button>();
            button.targetGraphic = frameImg;
            button.onClick.AddListener(OpenBigMap);

            Image ring = Img("Accent", _miniRoot, RingSprite, style.frameAccent, false);
            Stretch(ring.rectTransform, style.borderWidth * 0.35f);

            _miniInner = s - 2f * style.borderWidth;
            Image maskImg = Img("Mask", _miniRoot, CircleSprite, Color.white, false);
            Stretch(maskImg.rectTransform, style.borderWidth);
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var raw = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(maskImg.transform, false);
            raw.texture = mapTexture;
            raw.raycastTarget = false;
            _miniMap = raw.rectTransform;
            _miniMap.anchorMin = _miniMap.anchorMax = new Vector2(0.5f, 0.5f);
            float mapUi = _miniInner * frame.Size / (2f * style.viewRadius);
            _miniMap.sizeDelta = new Vector2(mapUi, mapUi);

            _miniDots = Rect("Route", maskImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < MaxDots; i++)
            {
                Image d = Img("Dot", _miniDots, CircleSprite, style.routeColor, false);
                d.rectTransform.sizeDelta = new Vector2(7f, 7f);
                d.enabled = false;
                _dots.Add(d);
            }

            _miniIcons = Rect("Markers", _miniRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < MaxIcons; i++)
            {
                Image icon = Img("Marker", _miniIcons, CircleSprite, Color.white, false);
                icon.enabled = false;
                _icons.Add(icon);
            }

            Image arrow = Img("Player", _miniRoot, ArrowSprite, style.playerColor, false);
            _miniArrow = arrow.rectTransform;
            _miniArrow.anchorMin = _miniArrow.anchorMax = new Vector2(0.5f, 0.5f);
            _miniArrow.sizeDelta = new Vector2(26f, 26f);
            arrow.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);

            Text north = Label("North", _miniRoot, "B", style.labelFontSize - 4, TextAnchor.MiddleCenter, style.frameAccent);
            RectTransform nrt = north.rectTransform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.sizeDelta = new Vector2(30f, 30f);
            nrt.anchoredPosition = new Vector2(0f, -style.borderWidth - 10f);
        }

        private void BuildGuide()
        {
            float s = style.size;
            float top = -style.margin.y - s - 8f;
            RectTransform pill = Rect("Guide", _safe, Vector2.one, Vector2.one,
                                      new Vector2(-style.margin.x - s - 40f, top - style.guideHeight), new Vector2(-style.margin.x, top));
            Image bg = pill.gameObject.AddComponent<Image>();
            bg.color = style.guideBackground;
            bg.raycastTarget = false;

            Image arrow = Img("Arrow", pill, ArrowSprite, style.routeColor, false);
            _guideArrow = arrow.rectTransform;
            _guideArrow.anchorMin = _guideArrow.anchorMax = new Vector2(0f, 0.5f);
            _guideArrow.sizeDelta = new Vector2(style.guideHeight - 14f, style.guideHeight - 14f);
            _guideArrow.anchoredPosition = new Vector2(style.guideHeight * 0.5f + 2f, 0f);

            _guideText = Label("Text", pill, "", style.labelFontSize, TextAnchor.MiddleLeft, style.textColor);
            RectTransform t = _guideText.rectTransform;
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = new Vector2(style.guideHeight + 6f, 0f);
            t.offsetMax = new Vector2(-8f, 0f);
            _guideText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _guideText.resizeTextForBestFit = true;
            _guideText.resizeTextMinSize = 14;
            _guideText.resizeTextMaxSize = style.labelFontSize;
        }

        private void BuildBigMap(RectTransform safe)
        {
            RectTransform root = Rect("BigMap", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bigRoot = root.gameObject;
            Image dim = root.gameObject.AddComponent<Image>();
            dim.color = style.bigMapDim; // blocks touches to the game while open

            float pad = (1f - style.bigMapHeight) * 0.5f;
            Image border = Img("MapFrame", root, null, style.frameAccent, false);
            RectTransform brt = border.rectTransform;
            brt.anchorMin = new Vector2(0.5f, pad);
            brt.anchorMax = new Vector2(0.5f, 1f - pad);
            brt.sizeDelta = Vector2.zero;
            var fit = border.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = 1f;

            var raw = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
            raw.transform.SetParent(brt, false);
            raw.texture = mapTexture;
            raw.raycastTarget = false;
            _bigMap = raw.rectTransform;
            Stretch(_bigMap, 5f);

            _bigDots = Rect("Route", _bigMap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < MaxBigDots; i++)
            {
                Image d = Img("Dot", _bigDots, CircleSprite, style.routeColor, false);
                d.rectTransform.sizeDelta = new Vector2(8f, 8f);
                d.enabled = false;
                _bigDotsPool.Add(d);
            }
            _bigIcons = Rect("Markers", _bigMap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Image arrow = Img("Player", _bigMap, ArrowSprite, style.playerColor, false);
            _bigArrow = arrow.rectTransform;
            _bigArrow.anchorMin = _bigArrow.anchorMax = new Vector2(0.5f, 0.5f);
            _bigArrow.sizeDelta = new Vector2(30f, 30f);
            arrow.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);

            Text title = Label("Title", root, mapTitle + "\n<size=20>Chạm vào địa danh để được chỉ đường</size>",
                               style.labelFontSize + 6, TextAnchor.UpperLeft, style.textColor);
            title.supportRichText = true;
            RectTransform trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(30f, -24f);
            trt.sizeDelta = new Vector2(430f, 120f);

            MakeButton(root, "Close", "Đóng bản đồ", new Vector2(1f, 1f), new Vector2(-30f, -24f), CloseBigMap);
            MakeButton(root, "MainObjective", "Về mục tiêu chính", new Vector2(1f, 0f), new Vector2(-30f, 30f), () =>
            {
                ResetToDefaultTarget();
                CloseBigMap();
            });
            _bigRoot.SetActive(false);
        }

        private void MakeButton(RectTransform parent, string name, string text, Vector2 corner, Vector2 offset, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = Rect(name, parent, corner, corner, Vector2.zero, Vector2.zero);
            rt.pivot = corner;
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(300f, 76f);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.color = style.buttonColor;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.onClick.AddListener(onClick);
            Text t = Label("Text", rt, text, style.labelFontSize + 2, TextAnchor.MiddleCenter, style.textColor);
            Stretch(t.rectTransform, 0f);
        }

        /// <summary>One tappable entry per marker that is always known (landmarks, objective, jars, boss).</summary>
        private void RebuildBigMapEntries()
        {
            foreach (var e in _bigEntries) if (e.rt != null) Destroy(e.rt.gameObject);
            _bigEntries.Clear();
            IReadOnlyList<MinimapMarker> markers = MinimapMarker.Active;
            for (int i = 0; i < markers.Count; i++)
            {
                MinimapMarker m = markers[i];
                if (m == null) continue;
                bool labelled = m.Kind == MinimapMarkerKind.Landmark || m.Kind == MinimapMarkerKind.Objective || m.Kind == MinimapMarkerKind.Boss;
                RectTransform rt = Rect("Entry_" + m.Id, _bigIcons, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                float size = style.IconSize(m.Kind) * 1.25f;
                rt.sizeDelta = new Vector2(size, size);
                Image icon = rt.gameObject.AddComponent<Image>();
                icon.sprite = m.Kind == MinimapMarkerKind.Landmark ? RingSprite : CircleSprite;
                icon.color = style.ColorOf(m.Kind);
                Text text = null;
                if (labelled)
                {
                    text = Label("Name", rt, m.Label, style.bigMapLabelFontSize, TextAnchor.LowerCenter, style.textColor);
                    RectTransform lrt = text.rectTransform;
                    lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 1f);
                    lrt.pivot = new Vector2(0.5f, 0f);
                    lrt.sizeDelta = new Vector2(320f, 34f);
                    lrt.anchoredPosition = new Vector2(0f, 2f);
                    text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
                    text.raycastTarget = true; // the name is part of the tap target
                    // Generous invisible hit area for thumbs.
                    var hit = Img("Hit", rt, null, new Color(0f, 0f, 0f, 0f), true);
                    hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    hit.rectTransform.sizeDelta = new Vector2(70f, 70f);
                    var b = rt.gameObject.AddComponent<Button>();
                    b.targetGraphic = icon;
                    MinimapMarker captured = m;
                    b.onClick.AddListener(() =>
                    {
                        SetTarget(captured);
                        CloseBigMap();
                    });
                }
                else icon.raycastTarget = false;
                _bigEntries.Add((m, rt, icon, text));
            }
            _bigArrow.SetAsLastSibling();
            RefreshBigMapHighlight();
        }

        private void RefreshBigMapHighlight()
        {
            foreach (var e in _bigEntries)
            {
                if (e.text == null) continue;
                bool chosen = e.marker == _target;
                e.text.color = chosen ? style.routeColor : style.textColor;
                e.text.fontStyle = chosen ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        // ------------------------------------------------------------------ UI helpers

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private Text Label(string name, Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }
    }
}
