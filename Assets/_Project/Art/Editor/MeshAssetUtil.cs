using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LacViet.Art.EditorTools
{
    /// <summary>Writes a freshly built mesh over an existing mesh asset.</summary>
    public static class MeshAssetUtil
    {
        /// <summary>
        /// Saves <paramref name="mesh"/> at <paramref name="path"/>, keeping the asset (and its GUID) if it exists so
        /// prefabs keep their reference. Data is copied through the Mesh API rather than EditorUtility.CopySerialized:
        /// CopySerialized changed the asset on disk but left the GPU copy stale, so evidence captured in the same run
        /// still rendered the previous build's shape.
        /// </summary>
        public static Mesh SaveInPlace(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            string name = existing.name;
            existing.Clear();
            existing.indexFormat = mesh.vertexCount > 65535 ? IndexFormat.UInt32 : mesh.indexFormat;
            existing.vertices = mesh.vertices;
            existing.normals = mesh.normals;
            existing.tangents = mesh.tangents;
            existing.colors32 = mesh.colors32;
            for (int ch = 0; ch < 4; ch++)
            {
                var uvs = new System.Collections.Generic.List<Vector4>();
                mesh.GetUVs(ch, uvs);
                if (uvs.Count > 0) existing.SetUVs(ch, uvs);
            }
            existing.bindposes = mesh.bindposes;
            existing.boneWeights = mesh.boneWeights;
            existing.subMeshCount = mesh.subMeshCount;
            for (int s = 0; s < mesh.subMeshCount; s++)
                existing.SetTriangles(mesh.GetTriangles(s), s, false);
            existing.bounds = mesh.bounds;
            existing.name = name;
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
