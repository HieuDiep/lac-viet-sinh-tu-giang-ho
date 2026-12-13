using LacViet.Input.Touch;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LacViet.Survival.UI
{
    /// <summary>
    /// Small helpers that build uGUI from code (screens are created at runtime so they need no prefab and are easy to test).
    /// Every button is a real <see cref="Button"/> at least <see cref="MinTouch"/> px tall on a 1920×1080 reference canvas.
    /// </summary>
    public static class UiKit
    {
        public const float MinTouch = 88f;
        public static readonly Color Ink = new Color(0.12f, 0.08f, 0.05f, 0.92f);
        public static readonly Color Paper = new Color(0.93f, 0.86f, 0.70f, 0.97f);
        public static readonly Color Lacquer = new Color(0.55f, 0.11f, 0.08f, 1f);
        public static readonly Color Gold = new Color(0.86f, 0.66f, 0.25f, 1f);
        public static readonly Color Disabled = new Color(0.45f, 0.42f, 0.38f, 1f);
        public static readonly Color TextLight = new Color(0.98f, 0.95f, 0.88f, 1f);
        public static readonly Color TextDark = new Color(0.16f, 0.10f, 0.06f, 1f);

        /// <summary>Overlay canvas scaled for phones (1920×1080 reference) with a safe-area child; returns the safe area.</summary>
        public static RectTransform CreateCanvas(Transform parent, string name, int sortOrder, out Canvas canvas)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var safe = new GameObject("SafeArea", typeof(RectTransform));
            var rt = (RectTransform)safe.transform;
            rt.SetParent(go.transform, false);
            Stretch(rt);
            safe.AddComponent<SafeArea>();
            return rt;
        }

        /// <summary>Makes sure the scene has an EventSystem driven by the Input System (touch + mouse).</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (Object.FindAnyObjectByType<EventSystem>() != null) return; // called once at screen creation, not per frame
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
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

        public static Image Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(12, size / 2);
            t.resizeTextMaxSize = size;
            return t;
        }

        /// <summary>
        /// T-091 look: rounded fill (still tinted by <see cref="Image.color"/>, so state colours keep working) plus a gold
        /// bevel rim on top. No-op when the in-house sprites are not present (e.g. stripped test builds).
        /// </summary>
        public static Image Decorate(Image img, bool rim = true)
        {
            Sprite fill = UiSprites.Get("fill_rounded");
            if (img == null || fill == null) return img;
            img.sprite = fill;
            img.type = Image.Type.Sliced;
            if (rim && UiSprites.Get("rim_gold") != null)
            {
                RectTransform r = Rect(img.transform, "Rim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var rimImg = r.gameObject.AddComponent<Image>();
                rimImg.sprite = UiSprites.Get("rim_gold");
                rimImg.type = Image.Type.Sliced;
                rimImg.raycastTarget = false;
            }
            return img;
        }

        public static Button MakeButton(Transform parent, string name, string label, Font font, int fontSize, UnityAction onClick,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            Image img = Decorate(Panel(parent, name, Lacquer, anchorMin, anchorMax, offsetMin, offsetMax));
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.92f, 0.8f);
            cb.pressedColor = new Color(0.8f, 0.7f, 0.6f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            b.colors = cb;
            Text t = Label(img.transform, "Label", label, font, fontSize, TextLight, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
            sh.effectDistance = new Vector2(1.5f, -2f);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static void SetButton(Button b, string label, bool interactable, Color? color = null)
        {
            if (b == null) return;
            b.interactable = interactable;
            var img = b.targetGraphic as Image;
            if (img != null) img.color = interactable ? (color ?? Lacquer) : Disabled;
            Text t = b.GetComponentInChildren<Text>(true);
            if (t != null && label != null) t.text = label;
        }

        public static string ButtonLabel(Button b)
        {
            Text t = b != null ? b.GetComponentInChildren<Text>(true) : null;
            return t != null ? t.text : null;
        }
    }
}
