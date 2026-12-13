using UnityEngine;

namespace LacViet.Input.Touch
{
    /// <summary>
    /// Thumb-friendly layout of the on-screen controls on the 1920×1080 reference canvas (T-091).
    /// Right cluster: the attack button is the biggest and sits nearest the right thumb's resting spot; the
    /// moves used together with it (dodge, block, jump, sprint) ring it, pick-up and weapon swap sit one ring out.
    /// Positions are button centres measured from the bottom-right corner of the safe area. Pure data, unit-tested.
    /// </summary>
    public static class TouchLayout
    {
        public readonly struct Slot
        {
            public readonly string Name;
            public readonly string Icon;
            public readonly Vector2 FromBottomRight;
            public readonly float Size;
            public readonly bool Primary;

            public Slot(string name, string icon, Vector2 fromBottomRight, float size, bool primary = false)
            {
                Name = name;
                Icon = icon;
                FromBottomRight = fromBottomRight;
                Size = size;
                Primary = primary;
            }
        }

        public static readonly Vector2 AttackCentre = new Vector2(-250f, 230f);
        private const float InnerRing = 205f;
        private const float OuterRing = 365f;

        public static readonly Slot Attack = new Slot("AttackButton", "ic_attack", AttackCentre, 230f, true);
        public static readonly Slot Dodge = Around("DodgeButton", "ic_dodge", InnerRing, 185f, 130f);
        public static readonly Slot Block = Around("BlockButton", "ic_block", InnerRing, 140f, 140f);
        public static readonly Slot Jump = Around("JumpButton", "ic_jump", InnerRing, 95f, 150f);
        public static readonly Slot Sprint = Around("SprintButton", "ic_sprint", InnerRing, 40f, 110f);
        public static readonly Slot Interact = Around("InteractButton", "ic_pickup", OuterRing, 150f, 115f);
        public static readonly Slot Switch = Around("SwitchButton", "ic_switch", OuterRing, 112f, 105f);

        public static readonly Slot[] All = { Attack, Dodge, Block, Jump, Sprint, Interact, Switch };

        /// <summary>Joystick base rest position relative to the move area's centre, and its sizes.</summary>
        public static readonly Vector2 JoystickRest = new Vector2(-130f, -150f);
        public const float JoystickBaseSize = 300f;
        public const float JoystickKnobSize = 140f;
        public const float JoystickRadius = 115f;

        private static Slot Around(string name, string icon, float ring, float degrees, float size)
        {
            float rad = degrees * Mathf.Deg2Rad;
            Vector2 p = AttackCentre + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * ring;
            return new Slot(name, icon, new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)), size);
        }

        public static bool TryGet(string name, out Slot slot)
        {
            foreach (Slot s in All)
            {
                if (s.Name != name) continue;
                slot = s;
                return true;
            }
            slot = default;
            return false;
        }
    }
}
