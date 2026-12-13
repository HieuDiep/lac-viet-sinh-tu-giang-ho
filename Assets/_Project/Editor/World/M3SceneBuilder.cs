using System.Collections.Generic;
using System.IO;
using System.Linq;
using LacViet.Art.EditorTools;
using LacViet.Gameplay;
using LacViet.Player;
using LacViet.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds the Milestone 3 map scene Assets/_Project/Scenes/Maps/M3_HaLong.unity: the ~1 km Hạ Long island
    /// (runtime-generated low-poly terrain, sea, stream, pond), 12 landmarks with their buildings and interiors,
    /// bamboo, pines, rice, grass with wind, invisible play boundary, spawn points and the landmark name toast.
    /// Player, camera, touch controls, combat, bots and weapon pickups are taken from the M2 combat scene and moved
    /// onto the island, so the map is playable with everything built so far.
    /// Menu: LacViet/Build M3 Ha Long Map. Batchmode: -executeMethod LacViet.EditorTools.M3SceneBuilder.BuildFromCommandLine -quit
    /// </summary>
    public static class M3SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Maps/M3_HaLong.unity";
        public const string ConfigPath = "Assets/_Project/Config/World/HaLongMap.asset";
        private const string FontPath = "Assets/_Project/Art/Fonts/Inter-Regular.ttf";

        [MenuItem("LacViet/Build M3 Ha Long Map")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>Batchmode entry; run with -quit (see M2SceneBuilder about EditorApplication.Exit).</summary>
        public static void BuildFromCommandLine() => Build();

        public static void Build()
        {
            ArtSetup.SetupMaterials();
            HaLongMapConfig config = LoadOrCreateConfig();
            IList<string> errors = config.settings.Validate();
            if (errors.Count > 0) throw new System.InvalidOperationException("HaLongMap config invalid: " + string.Join("; ", errors));

            if (!File.Exists(M2SceneBuilder.ScenePath)) M2SceneBuilder.Build();
            Scene scene = EditorSceneManager.OpenScene(M2SceneBuilder.ScenePath, OpenSceneMode.Single);
            DestroyRoot("Arena");
            DestroyRoot("Sun");

            var field = new HaLongHeightField(config.settings);
            HaLongLayout layout = HaLongLayout.Generate(field);

            Transform root = new GameObject("HaLong").transform;
            Light sun = SetupLighting(root);
            BuildTerrainAndSea(root, config);
            BuildBoundary(root, config.settings);
            int placed = PlaceWorld(root, layout);
            List<Vector3> spawns = BuildSpawnPoints(root, layout);
            List<CharacterMotor> motors = MoveActors(layout);
            BuildLandmarkToast(layout, motors.Count > 0 ? motors[0].transform : null);

            var guard = new GameObject("OutOfBoundsGuard").AddComponent<OutOfBoundsGuard>();
            guard.transform.SetParent(root, false);
            guard.Setup(motors, spawns, config.settings.waterLevel - config.settings.wadeDepth - config.settings.outOfBoundsDepth,
                        config.settings.BoundaryRadius + config.settings.outOfBoundsMargin);
            EditorUtility.SetDirty(guard);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.farClipPlane = 700f;
                cam.GetUniversalAdditionalCameraData().requiresDepthOption = CameraOverrideOption.On; // water depth
            }
            RenderSettings.sun = sun;

            // T-091/T-094: minimap with route guidance, shorter view distance on phones.
            MinimapSceneTools.AddMinimap(config, layout, motors.Count > 0 ? motors[0].transform : null, cam, null, root);
            var view = new GameObject("MobileViewDistance").AddComponent<MobileViewDistance>();
            view.transform.SetParent(root, false);
            view.Setup(cam, 0.7f);
            EditorUtility.SetDirty(view);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[M3SceneBuilder] Built {ScenePath}: {placed} objects, {layout.Landmarks.Count} landmarks, " +
                      $"{layout.Spawns.Count} spawn points, boundary {config.settings.BoundaryRadius} m");
        }

        // ------------------------------------------------------------------ config

        private static HaLongMapConfig LoadOrCreateConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<HaLongMapConfig>(ConfigPath);
            if (cfg != null) return cfg;
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            cfg = ScriptableObject.CreateInstance<HaLongMapConfig>();
            cfg.settings = HaLongMapSettings.CreateDefault();
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        // ------------------------------------------------------------------ environment

        private static Light SetupLighting(Transform root)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(root, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(0xff, 0xe2, 0xb8, 0xff);            // nắng chiều
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sunGo.transform.rotation = Quaternion.Euler(34f, -48f, 0f);   // low afternoon sun from the south-west

            var sky = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.SkyMaterial);
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(0x9c, 0xc3, 0xe6, 0xff);
            RenderSettings.ambientEquatorColor = new Color32(0xd8, 0xcd, 0xb0, 0xff);
            RenderSettings.ambientGroundColor = new Color32(0x6b, 0x64, 0x50, 0xff);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(0xcf, 0xd9, 0xd2, 0xff);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 520f;   // wide views from Đỉnh Bài Thơ, still hides the map edge
            return sun;
        }

        private static void BuildTerrainAndSea(Transform root, HaLongMapConfig config)
        {
            var terrainGo = new GameObject("Terrain");
            terrainGo.transform.SetParent(root, false);
            terrainGo.isStatic = false;   // chunks are generated at load
            var terrain = terrainGo.AddComponent<HaLongTerrain>();
            terrain.Setup(config, AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.PaletteMaterial));
            EditorUtility.SetDirty(terrain);

            var water = new GameObject("Sea");
            water.transform.SetParent(root, false);
            water.transform.localPosition = new Vector3(0f, config.settings.waterLevel, 0f);
            water.AddComponent<MeshFilter>().sharedMesh = GetOrCreateSeaMesh();
            var mr = water.AddComponent<MeshRenderer>();
            mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.WaterMaterial);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            water.isStatic = true;
        }

        private static Mesh GetOrCreateSeaMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtPaths.WaterMeshLarge);
            if (mesh != null) return mesh;
            const int cells = 80;
            const float size = 1600f;
            var verts = new Vector3[(cells + 1) * (cells + 1)];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            for (int z = 0, i = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++, i++)
            {
                verts[i] = new Vector3(-size / 2 + size * x / cells, 0, -size / 2 + size * z / cells);
                normals[i] = Vector3.up;
                uvs[i] = new Vector2((float)x / cells, (float)z / cells);
            }
            var tris = new int[cells * cells * 6];
            for (int z = 0, t = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int a = z * (cells + 1) + x, b = a + cells + 1;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
            mesh = new Mesh { name = "WaterGrid_1600m", vertices = verts, normals = normals, uv = uvs, triangles = tris };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 4f, size));
            AssetDatabase.CreateAsset(mesh, ArtPaths.WaterMeshLarge);
            return mesh;
        }

        /// <summary>Invisible ring of tall walls at the play boundary (out in the wading water).</summary>
        private static void BuildBoundary(Transform root, HaLongMapSettings s)
        {
            var g = new GameObject("PlayBoundary").transform;
            g.SetParent(root, false);
            const int segments = 72;
            float r = s.BoundaryRadius;
            float seg = 2f * Mathf.PI * r / segments * 1.08f;
            for (int i = 0; i < segments; i++)
            {
                float a = i * 2f * Mathf.PI / segments;
                var go = new GameObject($"Wall_{i:00}");
                go.transform.SetParent(g, false);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * (r + 1f), 30f, Mathf.Sin(a) * (r + 1f));
                go.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(seg, 80f, 2f);
                go.isStatic = true;
            }
        }

        // ------------------------------------------------------------------ objects

        private static int PlaceWorld(Transform root, HaLongLayout layout)
        {
            var world = new GameObject("World").transform;
            world.SetParent(root, false);
            var groups = new Dictionary<string, Transform>();
            var cache = new Dictionary<string, GameObject>();
            int count = 0;
            foreach (Placement p in layout.Placements)
            {
                GameObject prefab = Load(p.Asset, cache);
                if (prefab == null) continue;
                if (!groups.TryGetValue(p.Group, out Transform parent))
                {
                    parent = new GameObject(p.Group).transform;
                    parent.SetParent(world, false);
                    groups[p.Group] = parent;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.SetPositionAndRotation(new Vector3(p.X, p.Y, p.Z), Quaternion.Euler(0f, p.Yaw, 0f));
                go.transform.localScale = Vector3.one * p.Scale;
                if (p.SinkFraction > 0f)
                {
                    Bounds b = WorldBounds(go);
                    go.transform.position += Vector3.up * (p.Y - p.SinkFraction * b.size.y - b.min.y);
                }
                switch (p.Collider)
                {
                    case PlacementCollider.Mesh: Solid(go); break;
                    case PlacementCollider.Trunk: Trunk(go); break;
                }
                ApplyLod(go, p, cache);
                // Wind is computed from object-space height in LacViet/StylizedLit: static batching would bake the
                // meshes into world space and make hill-top bamboo sway from the root. Foliage stays unbatched.
                bool foliage = p.Lod == PlacementLod.Bamboo || p.Lod == PlacementLod.Grass ||
                               p.Lod == PlacementLod.Rice || p.Lod == PlacementLod.Tree || p.Lod == PlacementLod.Shrub;
                StaticEditorFlags flags = foliage
                    ? StaticEditorFlags.OccludeeStatic
                    : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
                count++;
            }
            return count;
        }

        private static GameObject Load(string key, Dictionary<string, GameObject> cache)
        {
            if (cache.TryGetValue(key, out GameObject go)) return go;
            string path = key.StartsWith("gen:") ? ArtPaths.Generated + key.Substring(4) + ".obj"
                        : key.StartsWith("kit:") ? ArtPaths.NatureKit + "FBX/" + key.Substring(4) + ".fbx"
                        : key;
            go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogWarning($"[M3SceneBuilder] Missing asset {path}");
            cache[key] = go;
            return go;
        }

        /// <summary>Distance culling per kind; bamboo also swaps to the generated LOD1 mesh (T-043).</summary>
        private static void ApplyLod(GameObject go, Placement p, Dictionary<string, GameObject> cache)
        {
            float cull;
            switch (p.Lod)
            {
                case PlacementLod.Bamboo: cull = 0.03f; break;
                case PlacementLod.Tree: cull = 0.02f; break;
                case PlacementLod.Shrub: cull = 0.025f; break;
                case PlacementLod.Grass: cull = 0.03f; break;
                case PlacementLod.Rice: cull = 0.035f; break;
                case PlacementLod.Prop: cull = 0.015f; break;
                default: return;
            }
            Renderer[] lod0 = go.GetComponentsInChildren<Renderer>();
            var group = go.AddComponent<LODGroup>();
            if (p.Lod == PlacementLod.Bamboo)
            {
                GameObject lowPrefab = Load(p.Asset + "_LOD1", cache);
                if (lowPrefab != null)
                {
                    var low = (GameObject)PrefabUtility.InstantiatePrefab(lowPrefab, go.transform);
                    low.transform.localPosition = Vector3.zero;
                    low.transform.localRotation = Quaternion.identity;
                    low.transform.localScale = Vector3.one;
                    group.SetLODs(new[]
                    {
                        new LOD(0.16f, lod0),
                        new LOD(cull, low.GetComponentsInChildren<Renderer>()),
                    });
                    group.RecalculateBounds();
                    return;
                }
            }
            group.SetLODs(new[] { new LOD(cull, lod0) });
            group.RecalculateBounds();
        }

        private static List<Vector3> BuildSpawnPoints(Transform root, HaLongLayout layout)
        {
            var g = new GameObject("SpawnPoints").transform;
            g.SetParent(root, false);
            var list = new List<Vector3>();
            for (int i = 0; i < layout.Spawns.Count; i++)
            {
                SpawnPoint s = layout.Spawns[i];
                var go = new GameObject($"SpawnPoint_{i:00}");
                go.transform.SetParent(g, false);
                go.transform.SetPositionAndRotation(new Vector3(s.X, s.Y, s.Z), Quaternion.Euler(0f, s.Yaw, 0f));
                list.Add(go.transform.position);
            }
            return list;
        }

        /// <summary>Moves the M2 player, bots and weapon pickups onto the island. Returns player first, then bots.</summary>
        private static List<CharacterMotor> MoveActors(HaLongLayout layout)
        {
            var motors = new List<CharacterMotor>();
            GameObject player = GameObject.Find("Player");
            if (player == null) throw new System.InvalidOperationException("M2 scene has no Player");
            SpawnPoint ps = layout.PlayerStart;
            player.transform.SetPositionAndRotation(new Vector3(ps.X, ps.Y, ps.Z), Quaternion.Euler(0f, ps.Yaw, 0f));
            var playerMotor = player.GetComponent<CharacterMotor>();
            if (playerMotor == null) throw new System.InvalidOperationException("M2 Player has no CharacterMotor");
            motors.Add(playerMotor);

            string[] bots = { "Bot_De", "Bot_Thuong", "Bot_Kho" };
            for (int i = 0; i < bots.Length; i++)
            {
                GameObject bot = GameObject.Find(bots[i]);
                if (bot == null) { Debug.LogWarning($"[M3SceneBuilder] {bots[i]} not found"); continue; }
                SpawnPoint s = layout.BotSpots[i % layout.BotSpots.Count];
                bot.transform.SetPositionAndRotation(new Vector3(s.X, s.Y, s.Z), Quaternion.Euler(0f, s.Yaw, 0f));
                var m = bot.GetComponent<CharacterMotor>();
                if (m != null) motors.Add(m);
            }

            GameObject pickups = GameObject.Find("WeaponPickups");
            if (pickups != null)
            {
                for (int i = 0; i < pickups.transform.childCount && i < layout.PickupSpots.Count; i++)
                {
                    SpawnPoint s = layout.PickupSpots[i];
                    Transform t = pickups.transform.GetChild(i);
                    t.position = new Vector3(s.X, s.Y + 0.4f, s.Z);
                }
            }
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 back = Quaternion.Euler(0f, ps.Yaw, 0f) * new Vector3(0f, 2.5f, -5f);
                cam.transform.position = new Vector3(ps.X, ps.Y, ps.Z) + back;
                cam.transform.LookAt(new Vector3(ps.X, ps.Y + 1.5f, ps.Z));
            }
            return motors;
        }

        private static void BuildLandmarkToast(HaLongLayout layout, Transform player)
        {
            var canvasGo = new GameObject("LandmarkToast", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Banner", typeof(RectTransform));
            panel.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -110f);
            rt.sizeDelta = new Vector2(1100f, 110f);
            var group = panel.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var textGo = new GameObject("Name", typeof(RectTransform));
            textGo.transform.SetParent(panel.transform, false);
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 60;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(0xf6, 0xee, 0xd8, 0xff);
            text.raycastTarget = false;
            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.08f, 0.04f, 0.85f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            var entries = layout.Landmarks.Select(l => new LandmarkEntry
            {
                id = l.Id, displayName = l.DisplayName, kind = l.Kind, center = new Vector2(l.Center.x, l.Center.z), radius = l.Radius,
            }).ToList();
            var toast = canvasGo.AddComponent<LandmarkToast>();
            toast.Setup(player, text, group, rt, entries);
            EditorUtility.SetDirty(toast);
        }

        // ------------------------------------------------------------------ helpers

        private static void DestroyRoot(string name)
        {
            foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) Object.DestroyImmediate(go);
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static void Solid(GameObject go)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }

        /// <summary>Capsule around the lower stems/trunk (cheaper than a mesh collider on foliage).</summary>
        private static void Trunk(GameObject go)
        {
            Bounds b = WorldBounds(go);
            var col = go.AddComponent<CapsuleCollider>();
            Vector3 s = go.transform.lossyScale;
            col.direction = 1;
            float trunkRadius = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.18f, 0.25f, 0.9f);
            col.radius = trunkRadius / Mathf.Max(s.x, 1e-3f);
            float height = Mathf.Min(b.size.y, 6f);
            col.height = height / Mathf.Max(s.y, 1e-3f);
            Vector3 centerWorld = new Vector3(go.transform.position.x, b.min.y + height * 0.5f, go.transform.position.z);
            col.center = go.transform.InverseTransformPoint(centerWorld);
        }

        /// <summary>Adds the map to the build without reordering: the first scene stays the game's entry
        /// (Lò Rèn hub of the Sinh Tử mode), which loads scenes by name.</summary>
        private static void AddSceneToBuildSettings(string path)
        {
            if (EditorBuildSettings.scenes.Any(s => s.path == path)) return;
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
