using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LacViet.World
{
    /// <summary>
    /// Builds the island's low-poly terrain chunks (mesh + collider) from <see cref="HaLongMapConfig"/> when enabled.
    /// Nothing is serialised into the scene: in the Editor the chunks are preview objects (HideFlags.DontSave), in Play
    /// mode and builds they are generated at load. Keeps the scene file and the Web download small, and the terrain
    /// always matches the config and the EditMode-tested height function.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-1000)] // before any character moves
    public sealed class HaLongTerrain : MonoBehaviour
    {
        [SerializeField] private HaLongMapConfig config;
        [SerializeField] private Material material;
        [SerializeField] private bool buildColliders = true;

        private readonly List<GameObject> _chunks = new List<GameObject>();
        private readonly List<Mesh> _meshes = new List<Mesh>();

        public HaLongMapConfig Config => config;
        public int ChunkCount => _chunks.Count;
        public int TriangleCount { get; private set; }
        public float LastBuildMilliseconds { get; private set; }

        public void Setup(HaLongMapConfig mapConfig, Material terrainMaterial)
        {
            config = mapConfig;
            material = terrainMaterial;
            if (isActiveAndEnabled) Generate();
        }

        private void OnEnable()
        {
            if (_chunks.Count == 0) Generate();
        }

        private void OnDisable() => Clear();

        public void Generate()
        {
            Clear();
            if (config == null) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var builder = new TerrainChunkBuilder(config.Field);
            int n = config.settings.ChunksPerSide;
            bool preview = !Application.isPlaying;
            int tris = 0;
            for (int cz = 0; cz < n; cz++)
            for (int cx = 0; cx < n; cx++)
            {
                TerrainChunkData data = builder.Build(cx, cz);
                Mesh mesh = ToMesh(data);
                var go = new GameObject($"Terrain_{cx:00}_{cz:00}");
                if (preview) go.hideFlags = HideFlags.DontSave;
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(data.OriginX, 0f, data.OriginZ);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                mr.shadowCastingMode = ShadowCastingMode.On;
                // Colliders only when playing: cooking 100 chunks on every Editor recompile slows the Editor down.
                if (buildColliders && !preview) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                _chunks.Add(go);
                _meshes.Add(mesh);
                tris += data.TriangleCount;
            }
            TriangleCount = tris;
            LastBuildMilliseconds = (float)sw.Elapsed.TotalMilliseconds;
        }

        private static Mesh ToMesh(TerrainChunkData d)
        {
            int vc = d.VertexCount;
            var verts = new Vector3[vc];
            var normals = new Vector3[vc];
            var uvs = new Vector2[vc];
            for (int i = 0; i < vc; i++)
            {
                verts[i] = new Vector3(d.Positions[i * 3], d.Positions[i * 3 + 1], d.Positions[i * 3 + 2]);
                normals[i] = new Vector3(d.Normals[i * 3], d.Normals[i * 3 + 1], d.Normals[i * 3 + 2]);
                uvs[i] = new Vector2(d.Uvs[i * 2], d.Uvs[i * 2 + 1]);
            }
            var mesh = new Mesh
            {
                name = $"HaLongTerrain_{d.ChunkX}_{d.ChunkZ}",
                hideFlags = HideFlags.DontSave,
                indexFormat = vc > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(d.Indices, 0, true);
            mesh.UploadMeshData(false); // keep readable for MeshCollider cooking
            return mesh;
        }

        private void Clear()
        {
            foreach (GameObject go in _chunks)
                if (go != null) DestroyNow(go);
            foreach (Mesh m in _meshes)
                if (m != null) DestroyNow(m);
            _chunks.Clear();
            _meshes.Clear();
            TriangleCount = 0;
        }

        private static void DestroyNow(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
