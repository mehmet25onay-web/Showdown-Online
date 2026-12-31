using System.IO;
using UnityEditor;
using UnityEngine;

namespace Showdown.EditorTools
{
    /// <summary>
    /// Resources/Characters altına konan modelleri kendiliğinden ayarlar: insansı iskelet, doku ve mat yüzey.
    /// Rocker.fbx yanında Rocker.png varsa renk dokusu, Rocker_n.png varsa normal dokusu olarak kullanılır.
    /// Doku FBX'in içindeyse dışarı çıkarılır.
    /// </summary>
    sealed class CharacterImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/Showdown/Resources/Characters/";
        const string Extracted = "Assets/Showdown/Art/Characters/";

        static bool IsCharacter(string path) =>
            path.StartsWith(Folder) && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        static string Side(string model, string suffix)
        {
            string stem = Folder + Path.GetFileNameWithoutExtension(model) + suffix;
            foreach (string extension in new[] { ".png", ".jpg", ".jpeg", ".tga" })
                if (File.Exists(stem + extension)) return stem + extension;
            return null;
        }

        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!IsCharacter(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) && !assetPath.StartsWith(Extracted)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 2048;
            if (Path.GetFileNameWithoutExtension(assetPath).EndsWith("_n")) importer.textureType = TextureImporterType.NormalMap;
        }

        void OnPostprocessModel(GameObject model)
        {
            if (!IsCharacter(assetPath)) return;
            string color = Side(assetPath, ""), normal = Side(assetPath, "_n");
            foreach (string path in new[] { color, normal }) if (path != null) context.DependsOnArtifact(path);
            Texture2D colorMap = color != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(color) : null;
            Texture2D normalMap = normal != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normal) : null;

            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null) continue;
                    if (colorMap != null)
                    {
                        material.SetTexture("_BaseMap", colorMap);
                        material.SetColor("_BaseColor", Color.white);
                    }
                    if (normalMap != null)
                    {
                        material.SetTexture("_BumpMap", normalMap);
                        material.EnableKeyword("_NORMALMAP");
                    }
                    // Yapay zekâ modelleri çoğu zaman plastik gibi parlak gelir.
                    material.SetFloat("_Metallic", 0);
                    material.SetFloat("_Smoothness", 0.2f);
                }
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported)
            {
                if (!IsCharacter(path) || Side(path, "") != null) continue;
                string target = Extracted + Path.GetFileNameWithoutExtension(path);
                if (Directory.Exists(target)) continue;
                string model = path;
                EditorApplication.delayCall += () => ExtractTextures(model, target);
            }
        }

        static void ExtractTextures(string model, string target)
        {
            if (Directory.Exists(target) || !(AssetImporter.GetAtPath(model) is ModelImporter importer)) return;
            Directory.CreateDirectory(target);
            importer.ExtractTextures(target);
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(model, ImportAssetOptions.ForceUpdate);
        }
    }
}
