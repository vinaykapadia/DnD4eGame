using System.IO;
using System.Linq;
using DnD4e.Presentation;
using DnD4e.Presentation.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace DnD4e.EditorTools
{
    /// <summary>
    /// Generates the project's render settings, presentation assets and scenes, so nothing is hand-edited
    /// (CLAUDE.md §4; Brief 06 §3.2, D2–D4). Every method can run in batch mode with <c>-executeMethod</c>.
    /// </summary>
    public static class SandboxTools
    {
        private const string SettingsDir = "Assets/Settings";
        private const string StyleDir = "Assets/Presentation";
        private const string ScenePath = "Assets/Scenes/CombatSandbox.unity";

        [MenuItem("DnD4e/Configure Project (URP, Input System)")]
        public static void ConfigureProject()
        {
            EnsureFolder(SettingsDir);
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{SettingsDir}/URP.asset");
            if (rp == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, $"{SettingsDir}/URP_Renderer.asset");
                rp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(rp, $"{SettingsDir}/URP.asset");
            }
            rp.supportsHDR = true;
            rp.shadowDistance = 40f;
            EditorUtility.SetDirty(rp);
            GraphicsSettings.defaultRenderPipeline = rp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
            }
            QualitySettings.SetQualityLevel(current, false);

            // Input System only (Brief 06 D3). The value is stored in ProjectSettings.asset: 1 = Input System package.
            var player = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (player != null)
            {
                var so = new SerializedObject(player);
                var handler = so.FindProperty("activeInputHandler");
                if (handler != null && handler.intValue != 1)
                {
                    handler.intValue = 1;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("DnD4e: project configured for URP and the Input System.");
        }

        [MenuItem("DnD4e/Build Combat Sandbox Scene")]
        public static void BuildSandboxScene()
        {
            if (GraphicsSettings.defaultRenderPipeline == null) ConfigureProject();
            var style = EnsureStyle();

            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.07f);
            cam.fieldOfView = 40f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<CameraRig>();

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.36f, 0.42f);

            var combat = new GameObject("Combat");
            var panel = combat.AddComponent<PanelRenderer>();
            panel.panelSettings = style.Panel;
            var controller = combat.AddComponent<CombatController>();
            controller.Style = style;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"DnD4e: built {ScenePath}.");
        }

        /// <summary>Builds a Windows player of the sandbox and copies the content JSON beside it (StreamingAssets).</summary>
        [MenuItem("DnD4e/Build Windows Sandbox Player")]
        public static void BuildWindowsPlayer()
        {
            BuildSandboxScene();
            string exe = Path.GetFullPath("Builds/Sandbox/DnD4eSandbox.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception($"Build failed: {report.summary.result}");
            string dest = Path.Combine(Path.GetDirectoryName(exe), "DnD4eSandbox_Data", "StreamingAssets", "Content");
            CopyJson("Assets/Content", dest);
            Debug.Log($"DnD4e: built {exe}.");
        }

        private static void CopyJson(string from, string to)
        {
            if (Directory.Exists(to)) Directory.Delete(to, true);
            foreach (var file in Directory.GetFiles(from, "*.json", SearchOption.AllDirectories))
            {
                string rel = file.Substring(from.Length).TrimStart('/', '\\');
                string target = Path.Combine(to, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }

        private static BoardStyle EnsureStyle()
        {
            EnsureFolder(StyleDir);
            EnsureFolder($"{StyleDir}/Materials");
            var style = AssetDatabase.LoadAssetAtPath<BoardStyle>($"{StyleDir}/BoardStyle.asset");
            if (style == null)
            {
                style = ScriptableObject.CreateInstance<BoardStyle>();
                AssetDatabase.CreateAsset(style, $"{StyleDir}/BoardStyle.asset");
            }
            style.Floor = Mat("Floor", "Universal Render Pipeline/Lit", new Color(0.42f, 0.4f, 0.36f));
            style.Wall = Mat("Wall", "Universal Render Pipeline/Lit", new Color(0.3f, 0.29f, 0.3f));
            style.Difficult = Mat("Difficult", "Universal Render Pipeline/Lit", new Color(0.3f, 0.36f, 0.22f));
            style.GridLine = Mat("GridLine", "Universal Render Pipeline/Unlit", new Color(0.1f, 0.1f, 0.1f));
            style.Highlight = Mat("Highlight", "Universal Render Pipeline/Unlit", Color.white);
            style.Creature = Mat("Creature", "Universal Render Pipeline/Lit", Color.white);
            style.Panel = EnsurePanel();
            EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
            return style;
        }

        private static Material Mat(string name, string shader, Color color)
        {
            string path = $"{StyleDir}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find(shader);
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static PanelSettings EnsurePanel()
        {
            string themePath = $"{StyleDir}/SandboxTheme.tss";
            if (!File.Exists(themePath))
            {
                File.WriteAllText(themePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(themePath);
            }
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
            string panelPath = $"{StyleDir}/SandboxPanel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, panelPath);
            }
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
