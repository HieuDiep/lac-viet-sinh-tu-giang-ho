using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// One-click art setup: shared materials, material remaps for in-house and Quaternius models,
    /// mobile post-processing profiles and mobile URP pipeline assets.
    /// Menu: LacViet/Art/...  Batchmode: -executeMethod LacViet.Art.EditorTools.ArtSetup.RunAllFromCommandLine
    /// </summary>
    public static class ArtSetup
    {
        // ------------------------------------------------------------------ menu
        [MenuItem("LacViet/Art/1. Setup Materials (palette, nature, water, sky)")]
        public static void SetupMaterialsMenu() => SetupMaterials();

        [MenuItem("LacViet/Art/2. Create Post-Processing Profiles (mobile)")]
        public static void CreatePostProfilesMenu() => CreatePostProcessingProfiles(ArtPaths.PostHigh, ArtPaths.PostLow);

        [MenuItem("LacViet/Art/3. Create URP Mobile Assets (copies of current)")]
        public static void CreateUrpAssetsMenu() => CreateMobilePipelineAssets();

        public static void RunAllFromCommandLine()
        {
            try
            {
                SetupMaterials();
                CreatePostProcessingProfiles(ArtPaths.PostHigh, ArtPaths.PostLow);
                CreateMobilePipelineAssets();
                ArtShowcaseBuilder.Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ------------------------------------------------------------------ materials
        public static void SetupMaterials()
        {
            EnsureFolder(ArtPaths.Materials);
            EnsureFolder(ArtPaths.NatureMaterials);

            Shader lit = RequireShader(ArtPaths.LitShader);
            Shader water = RequireShader(ArtPaths.WaterShader);
            Shader sky = RequireShader(ArtPaths.SkyShader);

            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.PaletteTexture);
            if (palette == null) Debug.LogWarning($"[LacViet.Art] Palette texture missing at {ArtPaths.PaletteTexture}");

            Material paletteMat = GetOrCreateMaterial(ArtPaths.PaletteMaterial, lit);
            paletteMat.SetTexture("_BaseMap", palette);

            Material windMat = GetOrCreateMaterial(ArtPaths.PaletteWindMaterial, lit);
            windMat.SetTexture("_BaseMap", palette);
            windMat.SetFloat("_WindStrength", 0.35f);
            windMat.SetFloat("_WindHeight", 10f);

            Material windLowMat = GetOrCreateMaterial(ArtPaths.PaletteWindLowMaterial, lit);
            windLowMat.SetTexture("_BaseMap", palette);
            windLowMat.SetFloat("_WindStrength", 0.3f);
            windLowMat.SetFloat("_WindHeight", 1f);
            windLowMat.SetFloat("_Cull", (float)CullMode.Off);

            Material ground = GetOrCreateMaterial(ArtPaths.GroundMaterial, lit);
            ground.SetColor("_BaseColor", new Color32(0x7a, 0xa6, 0x4a, 0xff));
            Material sand = GetOrCreateMaterial(ArtPaths.SandMaterial, lit);
            sand.SetColor("_BaseColor", new Color32(0xd9, 0xc9, 0x9e, 0xff));

            GetOrCreateMaterial(ArtPaths.WaterMaterial, water);
            GetOrCreateMaterial(ArtPaths.SkyMaterial, sky);

            RemapGeneratedModels(paletteMat, windMat, windLowMat);
            ConvertNatureKitMaterials(lit);

            AssetDatabase.SaveAssets();
            Debug.Log("[LacViet.Art] Materials ready.");
        }

        private static void RemapGeneratedModels(Material paletteMat, Material windMat, Material windLowMat)
        {
            foreach (string path in FindModels(ArtPaths.Generated))
            {
                string file = Path.GetFileName(path);
                Material target = file.StartsWith("Bamboo_") ? windMat : file.StartsWith("Rice_") ? windLowMat : paletteMat;
                RemapAllEmbeddedMaterials(path, _ => target);
            }
        }

        /// <summary>Quaternius nature materials -> LacViet/StylizedLit so the whole world shares one lighting model.</summary>
        private static void ConvertNatureKitMaterials(Shader lit)
        {
            foreach (string path in FindModels(ArtPaths.NatureKit))
            {
                RemapAllEmbeddedMaterials(path, source =>
                {
                    string matPath = ArtPaths.NatureMaterials + Sanitize(source.name) + ".mat";
                    Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (m == null)
                    {
                        m = new Material(lit) { name = source.name };
                        Texture tex = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : source.mainTexture;
                        m.SetTexture("_BaseMap", tex);
                        Color c = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
                        m.SetColor("_BaseColor", c);
                        string n = source.name.ToLowerInvariant();
                        bool foliage = n.Contains("leaf") || n.Contains("leaves") || n.Contains("grass") ||
                                       n.Contains("flower") || n.Contains("petal") || n.Contains("fern") ||
                                       n.Contains("clover") || n.Contains("plant");
                        if (foliage)
                        {
                            m.SetFloat("_AlphaClip", 1f);
                            m.EnableKeyword("_ALPHATEST_ON");
                            m.SetFloat("_Cutoff", 0.4f);
                            m.SetFloat("_Cull", (float)CullMode.Off);
                            m.SetFloat("_WindStrength", n.Contains("grass") || n.Contains("flower") ? 0.25f : 0.12f);
                            m.SetFloat("_WindHeight", n.Contains("grass") || n.Contains("flower") ? 1f : 6f);
                            m.renderQueue = (int)RenderQueue.AlphaTest;
                        }
                        AssetDatabase.CreateAsset(m, matPath);
                    }
                    return m;
                });
            }
        }

        private static void RemapAllEmbeddedMaterials(string modelPath, System.Func<Material, Material> pick)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null) return;
            bool changed = false;
            var existing = importer.GetExternalObjectMap();
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>())
            {
                var id = new AssetImporter.SourceAssetIdentifier(embedded);
                Material target = pick(embedded);
                if (target == null) continue;
                if (existing.TryGetValue(id, out Object current) && current == target) continue;
                importer.AddRemap(id, target);
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ post-processing
        /// <summary>
        /// High: neutral tonemap + grade + light bloom + vignette. Low (Web / low Android): grade only (LUT cost).
        /// </summary>
        public static void CreatePostProcessingProfiles(string highPath, string lowPath)
        {
            EnsureFolder(Path.GetDirectoryName(highPath)?.Replace('\\', '/') + "/");

            VolumeProfile high = RecreateProfile(highPath);
            AddGrade(high);
            var bloom = high.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(false);
            var vignette = high.Add<Vignette>();
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.45f);
            SaveProfile(high);

            VolumeProfile low = RecreateProfile(lowPath);
            AddGrade(low);
            SaveProfile(low);
            Debug.Log("[LacViet.Art] Post-processing profiles ready.");
        }

        private static void AddGrade(VolumeProfile p)
        {
            var tone = p.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);
            var grade = p.Add<ColorAdjustments>();
            grade.postExposure.Override(0.15f);
            grade.contrast.Override(10f);
            grade.saturation.Override(12f);
            var wb = p.Add<WhiteBalance>();
            wb.temperature.Override(6f);   // warm afternoon light over the bay
        }

        private static VolumeProfile RecreateProfile(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static void SaveProfile(VolumeProfile profile)
        {
            foreach (VolumeComponent c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ URP assets
        /// <summary>
        /// Copies the project's active URP asset into two mobile tiers and tunes them.
        /// Does NOT assign them: the optimization agent wires quality levels after device measurement.
        /// </summary>
        public static void CreateMobilePipelineAssets()
        {
            var current = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (current == null)
            {
                Debug.LogError("[LacViet.Art] No URP asset in Graphics settings; create the URP project first (T-002).");
                return;
            }
            string src = AssetDatabase.GetAssetPath(current);
            EnsureFolder(ArtPaths.Settings);
            Tune(CopyAsset(src, ArtPaths.UrpHigh), renderScale: 1f, msaa: 2, hdr: true, shadowDistance: 60f,
                 shadowRes: 2048, cascades: 2, softShadows: true, additionalLights: 2 /* LightRenderingMode.PerVertex */);
            Tune(CopyAsset(src, ArtPaths.UrpLow), renderScale: 0.8f, msaa: 1, hdr: false, shadowDistance: 35f,
                 shadowRes: 1024, cascades: 1, softShadows: false, additionalLights: 0 /* LightRenderingMode.Disabled */);
            AssetDatabase.SaveAssets();
            Debug.Log("[LacViet.Art] URP_Mobile_High / URP_Mobile_Low created (not assigned).");
        }

        private static Object CopyAsset(string src, string dst)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(dst) != null) AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(src, dst);
            return AssetDatabase.LoadAssetAtPath<Object>(dst);
        }

        private static void Tune(Object asset, float renderScale, int msaa, bool hdr, float shadowDistance,
                                 int shadowRes, int cascades, bool softShadows, int additionalLights)
        {
            var so = new SerializedObject(asset);
            SetFloat(so, "m_RenderScale", renderScale);
            SetInt(so, "m_MSAA", msaa);
            SetBool(so, "m_SupportsHDR", hdr);
            SetBool(so, "m_RequireDepthTexture", true);       // stylized water needs scene depth
            SetBool(so, "m_RequireOpaqueTexture", false);
            SetFloat(so, "m_ShadowDistance", shadowDistance);
            SetInt(so, "m_MainLightShadowmapResolution", shadowRes);
            SetInt(so, "m_ShadowCascadeCount", cascades);
            SetBool(so, "m_SoftShadowsSupported", softShadows);
            SetInt(so, "m_AdditionalLightsRenderingMode", additionalLights);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_UseSRPBatcher", true);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(SerializedObject so, string name, float v)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning($"[LacViet.Art] URP field {name} not found; set it by hand."); return; }
            p.floatValue = v;
        }

        private static void SetInt(SerializedObject so, string name, int v)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning($"[LacViet.Art] URP field {name} not found; set it by hand."); return; }
            p.intValue = v; // enums: underlying value (e.g. ShadowResolution 2048, MsaaQuality 2)
        }

        private static void SetBool(SerializedObject so, string name, bool v)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning($"[LacViet.Art] URP field {name} not found; set it by hand."); return; }
            p.boolValue = v;
        }

        // ------------------------------------------------------------------ helpers
        public static IEnumerable<string> FindModels(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder.TrimEnd('/'))) yield break;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { folder.TrimEnd('/') }))
                yield return AssetDatabase.GUIDToAssetPath(guid);
        }

        public static Material GetOrCreateMaterial(string path, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader)
            {
                m.shader = shader;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Shader RequireShader(string name)
        {
            Shader s = Shader.Find(name);
            if (s == null) throw new System.InvalidOperationException($"[LacViet.Art] Shader '{name}' not found (compile error?).");
            return s;
        }

        public static void EnsureFolder(string folder)
        {
            folder = folder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }
    }
}
