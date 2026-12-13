using LacViet.Input.Touch;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LacViet.Presentation
{
    /// <summary>uGUI helpers for the in-match HUD (T-093). Uses the in-house sprites when present, flat colours otherwise.</summary>
    public static class HudKit
    {
        public static readonly Color Gold = new Color(0.90f, 0.72f, 0.36f, 1f);
        public static readonly Color TextLight = new Color(0.98f, 0.95f, 0.88f, 1f);
        public static readonly Color HealthColor = new Color(0.80f, 0.18f, 0.13f, 1f);
        public static readonly Color HealthChip = new Color(1f, 0.86f, 0.62f, 0.9f);
        public static readonly Color StaminaColor = new Color(0.40f, 0.74f, 0.50f, 1f);
        public static readonly Color QiColor = new Color(0.36f, 0.58f, 0.96f, 1f);
        public static readonly Color Lacquer = new Color(0.55f, 0.11f, 0.08f, 1f);

        public static RectTransform CreateCanvas(Transform parent, string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            RectTransform safe = Rect(go.transform, "SafeArea", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeArea>();
            return safe;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (Object.FindAnyObjectByType<EventSystem>() != null) return; // once at build time, not per frame
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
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

        /// <summary>Image with a sliced sprite (or a flat colour if the sprite is missing).</summary>
        public static Image Sliced(Transform parent, string name, string sprite, Color tint, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color fallback)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.gameObject.AddComponent<Image>();
            Sprite s = UiSprites.Get(sprite);
            if (s != null)
            {
                img.sprite = s;
                img.type = Image.Type.Sliced;
                img.color = tint;
            }
            else img.color = fallback;
            img.raycastTarget = false;
            return img;
        }

        public static Image Icon(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pos, float size, Color tint)
        {
            RectTransform rt = Rect(parent, name, anchor, anchor, Vector2.zero, Vector2.zero);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprites.Get(sprite);
            img.preserveAspect = true;
            img.color = img.sprite != null ? tint : new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool outline = true)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Shadow>();
                o.effectColor = new Color(0f, 0f, 0f, 0.75f);
                o.effectDistance = new Vector2(1.5f, -2f);
            }
            return t;
        }

        /// <summary>Framed horizontal bar: frame, trailing "chip" fill, main fill. Returns the main fill.</summary>
        public static Image Bar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            Color fillColor, out Image chip)
        {
            Image frame = Sliced(parent, name, "bar_frame", Color.white, anchorMin, anchorMax, offsetMin, offsetMax, new Color(0f, 0f, 0f, 0.6f));
            chip = Fill(frame.transform, "Chip", HealthChip);
            Image fill = Fill(frame.transform, "Fill", fillColor);
            return fill;
        }

        private static Image Fill(Transform frame, string name, Color color)
        {
            RectTransform rt = Rect(frame, name, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiSprites.Get("bar_fill");
            // Filled (not sliced) keeps the fill amount exact; the fill sprite is a soft gradient so stretching is fine.
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Button Button(Transform parent, string name, string label, Font font, int fontSize, bool primary,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, UnityEngine.Events.UnityAction onClick)
        {
            Image img = Sliced(parent, name, primary ? "button_lacquer" : "button_dark", Color.white, anchorMin, anchorMax, offsetMin, offsetMax,
                primary ? Lacquer : new Color(0.1f, 0.08f, 0.07f, 0.9f));
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.95f, 0.85f);
            cb.pressedColor = new Color(0.78f, 0.7f, 0.6f);
            cb.selectedColor = Color.white;
            b.colors = cb;
            Label(img.transform, "Label", label, font, fontSize, TextLight, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }
    }
}
