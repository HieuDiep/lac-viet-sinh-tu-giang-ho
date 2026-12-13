using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Input.Touch
{
    /// <summary>
    /// Runtime access to the in-house UI sprites (Art/UI/Resources/LacVietUI, made by Tools/uigen/ui_sprites.py).
    /// Screens built from code (HUD, forge, settings) use this; missing sprites return null and callers fall back to
    /// flat colours, so tests without the art still run.
    /// </summary>
    public static class UiSprites
    {
        private const string Folder = "LacVietUI/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (Cache.TryGetValue(name, out Sprite s)) return s;
            s = Resources.Load<Sprite>(Folder + name);
            Cache[name] = s;
            return s;
        }
    }
}
