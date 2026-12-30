using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace VoidTools
{
    /// <summary>Session-only value preview; never creates scene objects or modifies assets.</summary>
    [InitializeOnLoad]
    public static class GrayscaleView
    {
        private const string Root = "VoidGardens/Grayscale/";
        private const string Key = "VoidTools.Grayscale.";
        private static GrayscalePass pass;

        public static bool Enabled => SessionState.GetBool(Key + "Enabled", false);
        public static bool SceneEnabled => SessionState.GetBool(Key + "Scene", true);
        public static bool GameEnabled => SessionState.GetBool(Key + "Game", true);

        static GrayscaleView()
        {
            EditorApplication.delayCall += Rebuild;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.quitting += Release;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem(Root + "Toggle Grayscale", false, 0)]
        [Shortcut("VoidGardens/Toggle Grayscale", KeyCode.G, ShortcutModifiers.Action | ShortcutModifiers.Shift)]
        public static void Toggle()
        {
            if (!Enabled && !(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset))
            {
                Debug.LogWarning("Grayscale View requires HDRP 17 or newer.");
                return;
            }
            SessionState.SetBool(Key + "Enabled", !Enabled);
            Rebuild();
        }

        [MenuItem(Root + "Scene View", false, 20)]
        public static void ToggleScene()
        {
            SessionState.SetBool(Key + "Scene", !SceneEnabled);
            Repaint();
        }

        [MenuItem(Root + "Game View", false, 21)]
        public static void ToggleGame()
        {
            SessionState.SetBool(Key + "Game", !GameEnabled);
            Repaint();
        }

        [MenuItem(Root + "Toggle Grayscale", true)]
        private static bool ValidateToggle() { Menu.SetChecked(Root + "Toggle Grayscale", Enabled); return true; }
        [MenuItem(Root + "Scene View", true)]
        private static bool ValidateScene() { Menu.SetChecked(Root + "Scene View", SceneEnabled); return true; }
        [MenuItem(Root + "Game View", true)]
        private static bool ValidateGame() { Menu.SetChecked(Root + "Game View", GameEnabled); return true; }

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
            if (Enabled)
            {
                var shader = Shader.Find("Hidden/VoidTools/GrayscaleView");
                if (shader == null || !shader.isSupported)
                {
                    SessionState.SetBool(Key + "Enabled", false);
                    Debug.LogError("Grayscale View shader is missing or unsupported. Check shader import errors.");
                }
                else
                {
                    pass = new GrayscalePass(shader);
                    CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.AfterPostProcess, pass, float.MinValue);
                }
            }
            Repaint();
        }

        private static void Release()
        {
            if (pass == null) return;
            CustomPassVolume.UnregisterGlobalCustomPass(pass);
            pass.ReleaseResources();
            pass = null;
        }

        private static void Repaint()
        {
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private sealed class GrayscalePass : CustomPass
        {
            private readonly Shader shader;
            private Material material;
            private RTHandle temporary;

            public GrayscalePass(Shader shader)
            {
                this.shader = shader;
                name = "VoidTools Grayscale Values";
                targetColorBuffer = TargetBuffer.Camera;
                targetDepthBuffer = TargetBuffer.None;
            }

            protected override void Execute(CustomPassContext ctx)
            {
                var type = ctx.hdCamera.camera.cameraType;
                if (!Enabled || (type != CameraType.SceneView && type != CameraType.Game)) return;
                if (type == CameraType.SceneView ? !SceneEnabled : !GameEnabled) return;

                // Lazy allocation also handles pipeline recreation without a domain reload.
                if (material == null) material = CoreUtils.CreateEngineMaterial(shader);
                if (temporary == null)
                    temporary = RTHandles.Alloc(Vector2.one, slices: TextureXR.slices,
                        dimension: TextureXR.dimension, colorFormat: GraphicsFormat.R16G16B16A16_SFloat,
                        useDynamicScale: true, name: "VoidTools Grayscale Temporary");

                // Separate read/write targets: sampling the camera while writing it is undefined.
                HDUtils.BlitCameraTexture(ctx.cmd, ctx.cameraColorBuffer, temporary, material, 0);
                HDUtils.BlitCameraTexture(ctx.cmd, temporary, ctx.cameraColorBuffer);
            }

            protected override void Cleanup() => ReleaseResources();

            public void ReleaseResources()
            {
                CoreUtils.Destroy(material);
                material = null;
                temporary?.Release();
                temporary = null;
            }
        }
    }
}
