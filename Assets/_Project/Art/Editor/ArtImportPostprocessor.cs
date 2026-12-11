using UnityEditor;
using UnityEngine;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// First-import settings for third-party (Quaternius, CC0) and in-house generated art.
    /// Only applied when a file has no import settings yet, so later manual tweaks in the Inspector are kept.
    /// </summary>
    public sealed class ArtImportPostprocessor : AssetPostprocessor
    {
        private const int MobileMaxTexture = 1024;

        private void OnPreprocessModel()
        {
            if (!assetImporter.importSettingsMissing) return;
            var mi = (ModelImporter)assetImporter;

            if (assetPath.StartsWith(ArtPaths.AnimationLibrary) || assetPath.StartsWith(ArtPaths.CharacterModels))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = assetPath.StartsWith(ArtPaths.AnimationLibrary);
                mi.optimizeGameObjects = false;
                mi.importBlendShapes = false;
                mi.importCameras = false;
                mi.importLights = false;
            }
            else if (assetPath.StartsWith(ArtPaths.Hairstyles))
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
            }
            else if (assetPath.StartsWith(ArtPaths.NatureKit) || assetPath.StartsWith(ArtPaths.Weapons))
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.addCollider = false;
            }
            else if (assetPath.StartsWith(ArtPaths.Generated))
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.importNormals = ModelImporterNormals.Import;
                mi.generateSecondaryUV = true;     // lightmap UVs for baked lighting
                mi.isReadable = false;
                mi.addCollider = false;            // world agent adds simple colliders per prefab
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(ArtPaths.AnimationLibrary)) return;
            var mi = (ModelImporter)assetImporter;
            if (mi.clipAnimations != null && mi.clipAnimations.Length > 0) return; // already configured

            ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = CleanClipName(clip.name);
                bool loop = IsLoopClip(clip.name);
                clip.loopTime = loop;
                clip.loopPose = loop;
                // In-place clips: the CharacterMotor moves the character, not root motion.
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        private void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing) return;
            var ti = (TextureImporter)assetImporter;

            if (assetPath == ArtPaths.PaletteTexture)
            {
                // Flat colour swatches: keep them crisp and exact.
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }

            if (!assetPath.StartsWith(ArtPaths.Quaternius)) return;

            string lower = assetPath.ToLowerInvariant();
            if (lower.Contains("_normal")) ti.textureType = TextureImporterType.NormalMap;
            if (lower.Contains("roughness")) ti.sRGBTexture = false;
            ti.maxTextureSize = MobileMaxTexture;
            ti.mipmapEnabled = true;

            var android = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = MobileMaxTexture,
                format = TextureImporterFormat.ASTC_6x6,
            };
            ti.SetPlatformTextureSettings(android);

            var web = new TextureImporterPlatformSettings
            {
                name = "WebGL",
                overridden = true,
                maxTextureSize = MobileMaxTexture,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.Compressed,
            };
            ti.SetPlatformTextureSettings(web);
        }

        public static string CleanClipName(string raw)
        {
            int bar = raw.LastIndexOf('|');
            return bar >= 0 ? raw.Substring(bar + 1) : raw;
        }

        public static bool IsLoopClip(string clipName)
        {
            return clipName.EndsWith("_Loop") || clipName == "Sword_Idle";
        }
    }
}
