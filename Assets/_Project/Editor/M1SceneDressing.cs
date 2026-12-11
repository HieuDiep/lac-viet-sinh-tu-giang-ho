using System.Collections.Generic;
using LacViet.Art.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Dresses the M1 test arena with the studio's Vietnamese props and CC0 foliage, leaving the test
    /// geometry in the middle untouched. Deterministic (fixed seed) so rebuilding gives the same scene.
    /// Inside the walls every building gets mesh colliders; scenery outside the walls is unreachable and
    /// has none.
    /// </summary>
    public static class M1SceneDressing
    {
        private const float WallInner = 39.4f;   // perimeter walls are 1 m thick, centred on ±40
        private const float WaterLevel = -0.3f;
        private const float KarstSinkFraction = 0.25f; // undercut bases look like floating eggs if shown
        private const float KarstSink = 4f;      // metres of each karst tower below the water line

        // Areas the movement tests and camera tests use; nothing is placed over them.
        private static readonly Rect[] Keepout =
        {
            new Rect(-24f, -6f, 48f, 30f),      // ramps, stairs, tunnels, gaps, thin wall, spawn
            new Rect(-3f, -18f, 11f, 10f),      // jump platforms
            new Rect(-9f, -27f, 22f, 8f),       // pillars and camera corner
        };

        public static void Dress(Transform arena, Material groundMat)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(arena, false);

            BuildSurroundings(root, groundMat);
            PlaceVillage(root);
            PlaceBambooBelt(root);
            PlaceKarsts(root);
            ScatterFoliage(root);
        }

        private static void BuildSurroundings(Transform root, Material groundMat)
        {
            // A wider island around the 80 m arena so the bamboo belt stands on ground, then the bay.
            var island = GameObject.CreatePrimitive(PrimitiveType.Cube);
            island.name = "Island_Outer";
            island.transform.SetParent(root, false);
            island.transform.localPosition = new Vector3(0f, -0.52f, 0f);
            island.transform.localScale = new Vector3(150f, 1f, 150f);
            island.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
            Object.DestroyImmediate(island.GetComponent<Collider>()); // the arena floor collides; this is scenery
            island.isStatic = true;

            var waterMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtPaths.WaterMesh);
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.WaterMaterial);
            if (waterMesh == null || waterMat == null)
            {
                Debug.LogWarning("[M1SceneDressing] Water mesh/material missing; run LacViet/Art/1 and 4 first.");
                return;
            }
            // The water grid is 400 m; four tiles around the island make a bay out to the fog line.
            Vector2[] tiles = { new(0, 0), new(400, 0), new(-400, 0), new(0, 400), new(0, -400) };
            foreach (Vector2 t in tiles)
            {
                var water = new GameObject("Water");
                water.transform.SetParent(root, false);
                water.transform.localPosition = new Vector3(t.x, WaterLevel, t.y);
                water.AddComponent<MeshFilter>().sharedMesh = waterMesh;
                var mr = water.AddComponent<MeshRenderer>();
                mr.sharedMaterial = waterMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                water.isStatic = true;
            }
        }

        private static void PlaceVillage(Transform root)
        {
            var g = Group(root, "Village");
            string arch = ArtPaths.Generated + "Architecture/";
            string props = ArtPaths.Generated + "Props/";

            Solid(Inside(Place(g, arch + "House_NhaBaGian.obj", new Vector3(-31f, 0f, 32f), 180f)));
            Solid(Inside(Place(g, arch + "Pavilion_Dinh.obj", new Vector3(31f, 0f, 32f), 225f)));
            Solid(Inside(Place(g, arch + "Gate_CongLang.obj", new Vector3(-31f, 0f, -34f), 45f)));
            Solid(Place(g, props + "Prop_Gieng.obj", new Vector3(-23f, 0f, 25f), 0f));
            Solid(Place(g, props + "Prop_Chum.obj", new Vector3(-24.5f, 0f, 30.5f), 0f));
            Solid(Place(g, props + "Prop_Chum.obj", new Vector3(-23.6f, 0f, 31.2f), 70f));
            Solid(Place(g, props + "Prop_TrongDong.obj", new Vector3(26f, 0f, 27f), 20f));
        }

        private static void PlaceBambooBelt(Transform root)
        {
            var g = Group(root, "BambooBelt");
            string[] clumps = { "Bamboo_Clump_A", "Bamboo_Clump_B", "Bamboo_Clump_C" };
            var rng = new System.Random(11);
            int k = 0;
            // Just outside the perimeter walls: reads as a bamboo hedge around the village.
            for (float a = 0f; a < 360f; a += 7.5f, k++)
            {
                float rad = a * Mathf.Deg2Rad;
                float r = 47f + (float)rng.NextDouble() * 7f;
                Vector3 p = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                // Square-ish ring hugging the square arena.
                p *= r / Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) * 0.9f;
                Place(g, ArtPaths.Generated + $"Nature/{clumps[k % 3]}.obj", p, (float)rng.NextDouble() * 360f,
                    0.9f + (float)rng.NextDouble() * 0.4f);
            }
            // A few clumps inside the walls, in the free corners.
            Vector3[] inner = { new(-35f, 0f, 20f), new(35f, 0f, 18f), new(-36f, 0f, -16f), new(36f, 0f, -18f), new(20f, 0f, 35f), new(-18f, 0f, 36f) };
            foreach (Vector3 p in inner)
                Trunk(Place(g, ArtPaths.Generated + $"Nature/{clumps[k++ % 3]}.obj", p, k * 53f, 0.9f));
        }

        private static void PlaceKarsts(Transform root)
        {
            var g = Group(root, "HaLongKarsts");
            (string name, Vector3 pos, float rot, float scale)[] karsts =
            {
                ("Karst_Tower_B", new Vector3(-70f, WaterLevel, 140f), 23f, 1f),
                ("Karst_Tower_A", new Vector3(40f, WaterLevel, 160f), 63f, 1.1f),
                ("Karst_Islet", new Vector3(105f, WaterLevel, 95f), 29f, 1.2f),
                ("Karst_Tower_C", new Vector3(150f, WaterLevel, -20f), 115f, 1.3f),
                ("Karst_Tower_B", new Vector3(120f, WaterLevel, -130f), 137f, 1f),
                ("Karst_Islet", new Vector3(10f, WaterLevel, -120f), 126f, 1.4f),
                ("Karst_Tower_A", new Vector3(-110f, WaterLevel, -120f), 155f, 0.9f),
                ("Karst_Tower_C", new Vector3(-150f, WaterLevel, 10f), 52f, 1.2f),
                ("Karst_Islet", new Vector3(-100f, WaterLevel, 80f), 200f, 1f),
                ("Karst_Tower_A", new Vector3(-230f, WaterLevel, 230f), 80f, 1.5f),
                ("Karst_Tower_B", new Vector3(240f, WaterLevel, 200f), 10f, 1.5f),
            };
            foreach (var k in karsts)
            {
                GameObject go = Place(g, ArtPaths.Generated + $"Nature/{k.name}.obj", k.pos, k.rot, k.scale);
                if (go == null) continue;
                // Model pivots are not at the base: sink every tower so it rises out of the seabed.
                Bounds b = WorldBounds(go);
                go.transform.position += Vector3.up * (WaterLevel - KarstSink - KarstSinkFraction * b.size.y - b.min.y);
            }
        }

        private static void ScatterFoliage(Transform root)
        {
            var g = Group(root, "Foliage");
            var rng = new System.Random(7);
            string kit = ArtPaths.NatureKit + "FBX/";
            (string file, int count, float minScale, float maxScale)[] scatter =
            {
                ("Grass_Common_Short", 260, 0.9f, 1.4f), ("Grass_Wispy_Tall", 90, 0.8f, 1.2f),
                ("Flower_3_Group", 40, 0.4f, 0.55f), ("Flower_4_Group", 40, 0.4f, 0.55f),
                ("Bush_Common", 16, 0.9f, 1.3f), ("Fern_1", 24, 0.9f, 1.3f),
                ("Rock_Medium_1", 5, 0.6f, 1.0f), ("Rock_Medium_2", 5, 0.6f, 1.0f),
            };
            foreach (var s in scatter)
            {
                for (int i = 0; i < s.count; i++)
                {
                    float x = (float)(rng.NextDouble() * 2 - 1) * 37f;
                    float z = (float)(rng.NextDouble() * 2 - 1) * 37f;
                    if (Blocked(x, z)) continue;
                    float sc = Mathf.Lerp(s.minScale, s.maxScale, (float)rng.NextDouble());
                    GameObject go = Place(g, kit + s.file + ".fbx", new Vector3(x, 0f, z), (float)rng.NextDouble() * 360f, sc);
                    // Rocks and bushes block movement; grass and flowers do not.
                    if (go != null && (s.file.StartsWith("Rock") || s.file.StartsWith("Bush"))) Solid(go);
                }
            }
        }

        private static bool Blocked(float x, float z)
        {
            foreach (Rect r in Keepout)
                if (r.Contains(new Vector2(x, z))) return true;
            // Crate ring (radius 26) and buildings.
            float d = Mathf.Sqrt(x * x + z * z);
            if (Mathf.Abs(d - 26f) < 1.5f) return true;
            Vector2[] buildings = { new(-31f, 32f), new(31f, 32f), new(-31f, -34f) };
            foreach (Vector2 b in buildings)
                if (Vector2.Distance(b, new Vector2(x, z)) < 8.5f) return true;
            return false;
        }

        // ---------- helpers ----------

        private static Transform Group(Transform root, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }

        private static GameObject Place(Transform parent, string assetPath, Vector3 pos, float yaw, float scale = 1f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[M1SceneDressing] Missing asset {assetPath}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        /// <summary>Shifts a building so its footprint stays inside the perimeter walls.</summary>
        private static GameObject Inside(GameObject go)
        {
            if (go == null) return null;
            Bounds b = WorldBounds(go);
            Vector3 shift = Vector3.zero;
            if (b.max.x > WallInner) shift.x = WallInner - b.max.x;
            if (b.min.x < -WallInner) shift.x = -WallInner - b.min.x;
            if (b.max.z > WallInner) shift.z = WallInner - b.max.z;
            if (b.min.z < -WallInner) shift.z = -WallInner - b.min.z;
            go.transform.position += shift;
            Debug.Log($"[M1SceneDressing] {go.name} at {go.transform.position} size {b.size}");
            return go;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Static mesh colliders on every mesh so the player cannot walk through it.</summary>
        private static void Solid(GameObject go)
        {
            if (go == null) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }

        /// <summary>Bamboo clumps: a cheap capsule around the stems instead of a 10k-triangle mesh collider.</summary>
        private static void Trunk(GameObject go)
        {
            if (go == null) return;
            Bounds b = WorldBounds(go);
            var col = go.AddComponent<CapsuleCollider>();
            Vector3 s = go.transform.lossyScale;
            col.direction = 1;
            col.radius = Mathf.Min(b.extents.x, b.extents.z) * 0.45f / Mathf.Max(s.x, 1e-3f);
            col.height = b.size.y / Mathf.Max(s.y, 1e-3f);
            col.center = go.transform.InverseTransformPoint(new Vector3(b.center.x, b.center.y, b.center.z));
        }
    }
}
