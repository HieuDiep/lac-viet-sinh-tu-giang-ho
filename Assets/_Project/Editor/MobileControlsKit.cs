using LacViet.Input.Touch;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds the styled on-screen controls (T-091): metal-rimmed round buttons with an icon, a press glow and a radial
    /// cool-down overlay, laid out by <see cref="TouchLayout"/>. Used by the M1 (move/jump/dodge/sprint) and M2
    /// (attack/block/pick up/switch) scene builders so every scene that inherits them gets the same look.
    /// Sprites come from Tools/uigen/ui_sprites.py; if they are missing the button falls back to Unity's knob sprite.
    /// </summary>
    public static class MobileControlsKit
    {
        public const string SpriteDir = "Assets/_Project/Art/UI/Resources/LacVietUI/";

        public static Sprite LoadSprite(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
            if (s == null)
            {
                Debug.LogWarning($"[MobileControlsKit] UI sprite {name} missing; run Tools/uigen/ui_sprites.py");
                s = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            }
            return s;
        }

        public static TouchButton MakeButton(RectTransform parent, TouchLayout.Slot slot)
        {
            RectTransform rt = NewRect(slot.Name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f));
            rt.sizeDelta = new Vector2(slot.Size, slot.Size);
            rt.anchoredPosition = slot.FromBottomRight;

            // Root: invisible round-ish hit area (receives the touches). Children draw glow -> frame -> icon -> cool-down.
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            RectTransform glowRt = NewRect("Glow", rt, Vector2.zero, Vector2.one);
            glowRt.offsetMin = new Vector2(-slot.Size * 0.22f, -slot.Size * 0.22f);
            glowRt.offsetMax = new Vector2(slot.Size * 0.22f, slot.Size * 0.22f);
            var glow = glowRt.gameObject.AddComponent<Image>();
            glow.sprite = LoadSprite("btn_glow");
            glow.raycastTarget = false;
            glow.enabled = false;

            RectTransform frameRt = NewRect("Frame", rt, Vector2.zero, Vector2.one);
            var frame = frameRt.gameObject.AddComponent<Image>();
            frame.sprite = LoadSprite(slot.Primary ? "btn_frame_attack" : "btn_frame");
            frame.preserveAspect = true;
            frame.raycastTarget = false;

            RectTransform iconRt = NewRect("Icon", rt, Vector2.zero, Vector2.one);
            float pad = slot.Size * (slot.Primary ? 0.2f : 0.22f);
            iconRt.offsetMin = new Vector2(pad, pad);
            iconRt.offsetMax = new Vector2(-pad, -pad);
            var icon = iconRt.gameObject.AddComponent<Image>();
            icon.sprite = LoadSprite(slot.Icon);
            icon.preserveAspect = true;

            RectTransform cdRt = NewRect("Cooldown", rt, Vector2.zero, Vector2.one);
            float inset = slot.Size * 0.09f;
            cdRt.offsetMin = new Vector2(inset, inset);
            cdRt.offsetMax = new Vector2(-inset, -inset);
            var cd = cdRt.gameObject.AddComponent<Image>();
            cd.sprite = LoadSprite("btn_cooldown");

            var button = rt.gameObject.AddComponent<TouchButton>();
            button.SetupVisuals(frame, icon, glow, cd);
            EditorUtility.SetDirty(button);
            return button;
        }

        /// <summary>Joystick visuals: metal ring base with direction ticks and a domed knob, faded while idle.</summary>
        public static void StyleJoystick(VirtualJoystick joystick, RectTransform stickBase, RectTransform knob)
        {
            stickBase.sizeDelta = new Vector2(TouchLayout.JoystickBaseSize, TouchLayout.JoystickBaseSize);
            stickBase.anchoredPosition = TouchLayout.JoystickRest;
            var baseImg = stickBase.GetComponent<Image>();
            baseImg.sprite = LoadSprite("joy_base");
            baseImg.color = Color.white;
            knob.sizeDelta = new Vector2(TouchLayout.JoystickKnobSize, TouchLayout.JoystickKnobSize);
            var knobImg = knob.GetComponent<Image>();
            knobImg.sprite = LoadSprite("joy_knob");
            knobImg.color = Color.white;
            var group = stickBase.gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = stickBase.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            joystick.Setup(stickBase, knob, TouchLayout.JoystickRadius);
            joystick.SetFade(group, 0.6f);
            EditorUtility.SetDirty(joystick);
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }
    }
}
