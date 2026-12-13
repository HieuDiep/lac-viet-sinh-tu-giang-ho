using System.Collections.Generic;
using System.IO;
using System.Linq;
using LacViet.Minimap;
using LacViet.World;
using UnityEditor;
using UnityEngine;

namespace LacViet.EditorTools
{
    /// <summary>
    /// T-091: puts the minimap into a map scene: bakes the map picture (PNG, so the phone computes nothing),
    /// creates the MinimapStyle asset once (hand edits are kept), adds a marker per landmark and the
    /// MinimapController. Used by the M3 map builder and the Sinh Tử arena builder.
    /// </summary>
    public static class MinimapSceneTools
    {
        public const string StylePath = "Assets/_Project/Config/UI/MinimapStyle.asset";
        public const string TexturePath = "Assets/_Project/Art/Maps/HaLong_Minimap.png";
        public const int TextureSize = 1024;
        private const string FontPath = "Assets/_Project/Art/Fonts/Inter-Regular.ttf";

        public static MinimapStyle EnsureStyle()
        {
            var style = AssetDatabase.LoadAssetAtPath<MinimapStyle>(StylePath);
            if (style != null) return style;
            Directory.CreateDirectory(Path.GetDirectoryName(StylePath));
            style = ScriptableObject.CreateInstance<MinimapStyle>();
            style.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            AssetDatabase.CreateAsset(style, StylePath);
            AssetDatabase.SaveAssets();
            return style;
        }

        /// <summary>Bakes the map picture from the height field and layout and imports it as a UI texture.</summary>
        public static Texture2D BakeTexture(HaLongHeightField field, HaLongLayout layout, MapFrame frame)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            byte[] rgba = MinimapBaker.Bake(field, frame, TextureSize, MinimapBaker.Roofs(layout));
            var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(TexturePath));
            File.WriteAllBytes(TexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = TextureSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            Debug.Log($"[Minimap] baked {TexturePath} ({TextureSize}², {sw.ElapsedMilliseconds} ms)");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        public static MinimapMarker AddMarker(GameObject go, string id, string label, MinimapMarkerKind kind)
        {
            var m = go.GetComponent<MinimapMarker>();
            if (m == null) m = go.AddComponent<MinimapMarker>();
            m.Setup(id, label, kind);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static List<LandmarkEntry> Entries(HaLongLayout layout) =>
            layout.Landmarks.Select(l => new LandmarkEntry
            {
                id = l.Id, displayName = l.DisplayName, kind = l.Kind, center = new Vector2(l.Center.x, l.Center.z), radius = l.Radius,
            }).ToList();

        /// <summary>
        /// Adds landmark markers under "MapMarkers" and the "Minimap" object. <paramref name="defaultTargetId"/> is the
        /// marker routed to at start (null = no route until the player picks a place on the big map).
        /// </summary>
        public static MinimapController AddMinimap(HaLongMapConfig config, HaLongLayout layout, Transform player, Camera cam,
                                                   string defaultTargetId, Transform parent = null)
        {
            MinimapStyle style = EnsureStyle();
            MapFrame frame = MapFrame.ForMap(config.settings);
            Texture2D tex = BakeTexture(layout.Field, layout, frame);

            var markers = new GameObject("MapMarkers").transform;
            if (parent != null) markers.SetParent(parent, false);
            foreach (ResolvedLandmark lm in layout.Landmarks)
            {
                var go = new GameObject("Marker_" + lm.Id);
                go.transform.SetParent(markers, false);
                go.transform.position = new Vector3(lm.Center.x, layout.Field.Height(lm.Center.x, lm.Center.z), lm.Center.z);
                AddMarker(go, lm.Id, lm.DisplayName, MinimapMarkerKind.Landmark);
            }

            var minimap = new GameObject("Minimap").AddComponent<MinimapController>();
            if (parent != null) minimap.transform.SetParent(parent, false);
            minimap.Setup(style, config, tex, frame, Entries(layout), player, cam != null ? cam.transform : null, defaultTargetId);
            EditorUtility.SetDirty(minimap);
            return minimap;
        }
    }
}
