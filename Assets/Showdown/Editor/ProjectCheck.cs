using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Showdown.Game;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Showdown.EditorTools
{
    /// <summary>"Showdown" menüsü: projeyi denetler, sahneyi açar, Windows sürümü alır.</summary>
    static class ProjectCheck
    {
        const string ScenePath = "Assets/Showdown/Scenes/Showdown.unity";
        const string ReportPath = "Showdown-Denetim.txt";
        const string ShotKey = "Showdown.Shot";

        /// <summary>Proje ilk açıldığında boş sahne yerine oyunun sahnesi gelsin.</summary>
        [InitializeOnLoadMethod]
        static void OnOpen()
        {
            if (Application.isBatchMode) return;
            if (SessionState.GetBool(ShotKey, false)) EditorApplication.playModeStateChanged += TakeShot;
            if (SessionState.GetBool("Showdown.Opened", false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetBool("Showdown.Opened", true);
                Scene scene = SceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(scene.path) && !scene.isDirty) EditorSceneManager.OpenScene(ScenePath);
                List<string> problems = Check(out _);
                if (problems.Count == 0) Debug.Log("[Showdown] Proje sağlam. Play düğmesine basabilirsin.");
                else Debug.LogWarning($"[Showdown] {problems.Count} sorun bulundu:\n{string.Join("\n", problems)}\n\nRapor için: Showdown > Projeyi Denetle");

                // OYUNU-BASLAT.bat bu seçenekle açar: oyun kendiliğinden başlasın.
                if (!Environment.GetCommandLineArgs().Contains("-showdownPlay") || SceneManager.GetActiveScene().path != ScenePath) return;
                SessionState.SetBool(ShotKey, true);
                EditorApplication.playModeStateChanged += TakeShot; // Oyuna girerken kod yeniden yüklenmiyorsa bu kalır, yükleniyorsa OnOpen yeniden bağlar.
                EditorApplication.EnterPlaymode();
            };
        }

        /// <summary>Otomatik başlatılan oyundan birkaç saniye sonra bir ekran görüntüsü kaydeder; sorun bildirirken işe yarar.</summary>
        static void TakeShot(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= TakeShot;
            SessionState.SetBool(ShotKey, false);
            double at = EditorApplication.timeSinceStartup + 6;
            void Wait()
            {
                if (EditorApplication.timeSinceStartup < at) return;
                EditorApplication.update -= Wait;
                if (Application.isPlaying) ScreenCapture.CaptureScreenshot("Showdown-Ekran.png");
            }
            EditorApplication.update += Wait;
        }

        [MenuItem("Showdown/Oyun Sahnesini Aç", priority = 0)]
        static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Showdown/Projeyi Denetle", priority = 1)]
        static void Run()
        {
            List<string> problems = Check(out string info);
            var report = new StringBuilder();
            report.AppendLine(info);
            report.AppendLine(problems.Count == 0 ? "SORUN YOK" : $"{problems.Count} SORUN");
            foreach (string p in problems) report.AppendLine("- " + p);
            File.WriteAllText(ReportPath, report.ToString());
            EditorGUIUtility.systemCopyBuffer = report.ToString();
            if (problems.Count == 0) Debug.Log("[Showdown] " + report);
            else Debug.LogWarning("[Showdown] " + report);
            EditorUtility.DisplayDialog("Showdown denetimi",
                (problems.Count == 0 ? "Sorun yok." : $"{problems.Count} sorun bulundu.") + $"\n\nRapor panoya kopyalandı, sohbete yapıştırabilirsin.\nDosya: {ReportPath}", "Tamam");
        }

        [MenuItem("Showdown/Windows Sürümü Al", priority = 20)]
        static void Build()
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/Showdown.exe",
                target = BuildTarget.StandaloneWindows64
            });
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder("Builds/Windows/Showdown.exe");
            else Debug.LogError($"[Showdown] Sürüm alınamadı: {report.summary.totalErrors} hata. Üstteki kırmızı satırlara bak.");
        }

        static List<string> Check(out string info)
        {
            var problems = new List<string>();
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            info = $"Unity {Application.unityVersion}, {SystemInfo.operatingSystem}\n{SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})\nÇizim hattı: {(pipeline != null ? pipeline.name : "yok")}, renk: {PlayerSettings.colorSpace}";
            if (!Application.unityVersion.StartsWith("6000.3.")) problems.Add($"Proje Unity 6000.3 (6.3 LTS) için hazırlandı, sende {Application.unityVersion} açık.");
            if (pipeline == null) problems.Add("URP seçili değil (Edit > Project Settings > Graphics).");
            if (PlayerSettings.colorSpace != ColorSpace.Linear) problems.Add("Renk uzayı Linear değil.");
            if (EditorBuildSettings.scenes.All(s => s.path != ScenePath)) problems.Add("Oyun sahnesi Build Settings listesinde yok.");

            CheckModels(problems);
            CheckArt(problems);
            CheckInterface(problems);
            CheckScene(problems);
            info += "\nKarakterler: " + string.Join(", ", Texts.Characters.Select(name => name + " " + Character(name, problems)));
            return problems;
        }

        static void CheckModels(List<string> problems)
        {
            string file = "Tools/Art/models.json";
            if (!File.Exists(file)) return;
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"""(\w+)"":\s*\{\s*""size"":\s*\[\s*([\d.]+),\s*([\d.]+),\s*([\d.]+)"))
            {
                string name = m.Groups[1].Value;
                var prefab = Resources.Load<GameObject>("Models/" + name);
                if (prefab == null) { problems.Add("Model yüklenmedi: " + name); continue; }
                float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
                var expected = new Vector3(F(2), F(3), F(4));
                Vector3 size = Size(prefab);
                for (int i = 0; i < 3; i++)
                    if (Mathf.Abs(size[i] - expected[i]) > 0.02f + expected[i] * 0.03f) { problems.Add($"Model boyutu farklı: {name} {size:F2}, beklenen {expected:F2}"); break; }
                foreach (Material material in prefab.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials))
                    if (material == null || !AssetDatabase.GetAssetPath(material).StartsWith("Assets/Showdown/Art/Materials/"))
                    {
                        problems.Add($"Malzeme bağlı değil: {name} / {(material != null ? material.name : "boş")}");
                        break;
                    }
            }
        }

        static Vector3 Size(GameObject prefab)
        {
            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return Vector3.zero;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            return bounds.size;
        }

        static void CheckArt(List<string> problems)
        {
            foreach (string folder in new[] { "Assets/Showdown/Art/Materials", "Assets/Showdown/Resources/Base" })
                foreach (string id in AssetDatabase.FindAssets("t:Material", new[] { folder }))
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
                    if (material == null || material.shader == null || material.shader.name == "Hidden/InternalErrorShader" || ShaderUtil.ShaderHasError(material.shader))
                        problems.Add("Malzeme bozuk: " + AssetDatabase.GUIDToAssetPath(id));
                }
            foreach (string name in new[] { "Printed", "Card", "Decal", "Paint", "Glow", "Ink", "CardEdge" })
                if (Resources.Load<Material>("Base/" + name) == null) problems.Add("Eksik malzeme: Base/" + name);

            void Count<T>(string folder, int wanted) where T : UnityEngine.Object
            {
                int found = Resources.LoadAll<T>(folder).Length;
                if (found < wanted) problems.Add($"Resources/{folder}: {found} dosya yüklendi, en az {wanted} olmalı.");
            }
            Count<Texture2D>("Tiles", 32);
            Count<Texture2D>("Cards", 53);
            Count<Texture2D>("Portraits", 6);
            Count<Font>("Fonts", 3);
            Count<AudioClip>("Audio", 29);
            if (AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/Showdown/Art/Environment/room.png") == null) problems.Add("Oda görüntüsü (room.png) küp doku olarak yüklenmedi.");
        }

        static void CheckInterface(List<string> problems)
        {
            var sheet = Resources.Load<StyleSheet>("UI/showdown");
            if (sheet == null) problems.Add("Arayüz stili (showdown.uss) yüklenmedi.");
            else if (sheet.importedWithErrors) problems.Add("Arayüz stilinde (showdown.uss) hata var; Console'daki satırları gönder.");
            var theme = Resources.Load<ThemeStyleSheet>("UI/theme");
            if (theme == null) problems.Add("Arayüz teması (theme.tss) yüklenmedi.");
            var panel = Resources.Load<PanelSettings>("UI/Panel");
            if (panel == null) problems.Add("Arayüz paneli (Panel.asset) yüklenmedi.");
            else if (panel.themeStyleSheet == null && theme != null)
            {
                panel.themeStyleSheet = theme;
                EditorUtility.SetDirty(panel);
                AssetDatabase.SaveAssetIfDirty(panel);
            }
        }

        static void CheckScene(List<string> problems)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || Application.isPlaying) return;
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (Transform t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) problems.Add("Sahnede kayıp script: " + t.name);
            if (roots.All(r => r.GetComponentInChildren<GameRoot>() == null)) problems.Add("Sahnede Oyun nesnesi yok.");
            if (roots.All(r => r.GetComponentInChildren<Camera>() == null)) problems.Add("Sahnede kamera yok.");
        }

        static string Character(string name, List<string> problems)
        {
            var custom = Resources.Load<GameObject>("Characters/" + name);
            if (custom == null) return "(oyunun kendi modeli)";
            var animator = custom.GetComponentInChildren<Animator>();
            bool human = animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman;
            if (!human) problems.Add($"{name}: iskeleti insansı olarak tanınmadı, oyunda kolları ve bacakları oynamaz. Docs/KARAKTERLER.md içindeki iskelet adımına bak.");
            long triangles = 0;
            foreach (Renderer r in custom.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh != null) for (int i = 0; i < mesh.subMeshCount; i++) triangles += mesh.GetIndexCount(i) / 3;
            }
            if (triangles > 80000) problems.Add($"{name}: {triangles:N0} üçgen çok fazla, 20-40 bin yeterli.");
            return $"(senin modelin, {(human ? "iskeletli" : "iskeletsiz")}, {triangles:N0} üçgen)";
        }
    }
}
