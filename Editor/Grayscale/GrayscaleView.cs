using System;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VoidTools
{
    // Optional adapters keep SRP packages out of the common assembly.
    public interface IGrayscaleBackend : IDisposable
    {
        bool Supports(RenderPipelineAsset pipeline);
        void Enable(Material material);
    }

    [InitializeOnLoad]
    public static class GrayscaleView
    {
        private const string Root = "VoidGardens/Grayscale/";
        private const string Key = "VoidTools.Grayscale.";
        private static IGrayscaleBackend backend;
        private static Material material;
        private static RenderPipelineAsset pipeline;

        public static bool Enabled => SessionState.GetBool(Key + "Enabled", false);
        public static bool SceneEnabled => SessionState.GetBool(Key + "Scene", true);
        public static bool GameEnabled => SessionState.GetBool(Key + "Game", true);

        static GrayscaleView()
        {
            EditorApplication.delayCall += Rebuild;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.quitting += Release;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += CheckPipeline;
        }

        public static bool ShouldRender(Camera camera)
        {
            if (!Enabled || camera == null) return false;
            return camera.cameraType == CameraType.SceneView ? SceneEnabled :
                camera.cameraType == CameraType.Game && GameEnabled;
        }

        [MenuItem(Root + "Toggle Grayscale", false, 0)]
        [Shortcut("VoidGardens/Toggle Grayscale", KeyCode.G, ShortcutModifiers.Action | ShortcutModifiers.Shift)]
        public static void Toggle()
        {
            SessionState.SetBool(Key + "Enabled", !Enabled);
            Rebuild();
        }

        [MenuItem(Root + "Scene View", false, 20)]
        public static void ToggleScene()
        {
            SessionState.SetBool(Key + "Scene", !SceneEnabled);
            Rebuild();
        }

        [MenuItem(Root + "Game View", false, 21)]
        public static void ToggleGame()
        {
            SessionState.SetBool(Key + "Game", !GameEnabled);
            Rebuild();
        }

        [MenuItem(Root + "Toggle Grayscale", true)]
        private static bool ValidateToggle() { Menu.SetChecked(Root + "Toggle Grayscale", Enabled); return true; }
        [MenuItem(Root + "Scene View", true)]
        private static bool ValidateScene() { Menu.SetChecked(Root + "Scene View", SceneEnabled); return true; }
        [MenuItem(Root + "Game View", true)]
        private static bool ValidateGame() { Menu.SetChecked(Root + "Game View", GameEnabled); return true; }

        private static void CheckPipeline()
        {
            if (Enabled && pipeline != GraphicsSettings.currentRenderPipeline) Rebuild();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
                Release();
            else
                Rebuild();
        }

        private static void Rebuild()
        {
            Release();
            pipeline = GraphicsSettings.currentRenderPipeline;
            if (Enabled)
            {
                try
                {
                    var shader = Shader.Find("Hidden/VoidTools/GrayscaleView");
                    if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("The grayscale shader is missing or unsupported. Check shader import errors.");
                    foreach (var type in TypeCache.GetTypesDerivedFrom<IGrayscaleBackend>())
                    {
                        if (type.IsAbstract || type.IsInterface) continue;
                        var candidate = (IGrayscaleBackend)Activator.CreateInstance(type);
                        if (candidate.Supports(pipeline)) { backend = candidate; break; }
                        candidate.Dispose();
                    }
                    if (backend == null)
                        throw new InvalidOperationException("Supported pipelines: Built-in, URP 17+, and HDRP 17+. No adapter is installed for the active pipeline.");
                    material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    material.SetFloat("_VoidGrayscaleGamma", QualitySettings.activeColorSpace == ColorSpace.Gamma ? 1f : 0f);
                    backend.Enable(material);
                }
                catch (Exception exception)
                {
                    Release();
                    SessionState.SetBool(Key + "Enabled", false);
                    Debug.LogWarning("Grayscale View: " + exception.Message);
                }
            }
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private static void Release()
        {
            backend?.Dispose();
            backend = null;
            if (material != null) UnityEngine.Object.DestroyImmediate(material);
            material = null;
        }
    }
}
