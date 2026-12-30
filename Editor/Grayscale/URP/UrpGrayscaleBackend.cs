using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace VoidTools
{
    public sealed class UrpGrayscaleBackend : IGrayscaleBackend
    {
        private GrayscalePass pass;
        public bool Supports(RenderPipelineAsset pipeline) => pipeline is UniversalRenderPipelineAsset;

        public void Enable(Material material)
        {
            pass = new GrayscalePass(material);
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        private void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (!GrayscaleView.ShouldRender(camera)) return;
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return;
            var renderer = camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)
                ? data.scriptableRenderer : asset.scriptableRenderer;
            renderer.EnqueuePass(pass);
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            pass?.Dispose();
            pass = null;
        }

        private sealed class GrayscalePass : ScriptableRenderPass
        {
            private readonly Material material;
            private RTHandle temporary;

            public GrayscalePass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var camera = frameData.Get<UniversalCameraData>();
                // Convert a camera stack only once, after its last camera's grading.
                if (!camera.resolveFinalTarget || !GrayscaleView.ShouldRender(camera.camera)) return;
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var descriptor = graph.GetTextureDesc(source);
                descriptor.name = "VoidTools Grayscale Values";
                descriptor.clearBuffer = false;
                descriptor.depthBufferBits = DepthBits.None;
                var destination = graph.CreateTexture(descriptor);
                CoreUtils.SetKeyword(material, "VOIDTOOLS_TEXTURE_ARRAY", descriptor.dimension == TextureDimension.Tex2DArray);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 1),
                    passName: "VoidTools Grayscale Values");
                resources.cameraColor = destination;
            }

            // URP's optional Compatibility Mode still uses Execute, not Render Graph.
            #pragma warning disable CS0618, CS0672
            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var camera = renderingData.cameraData;
                if (!camera.resolveFinalTarget || !GrayscaleView.ShouldRender(camera.camera)) return;
                var source = camera.renderer.cameraColorTargetHandle;
                var descriptor = camera.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                RenderingUtils.ReAllocateHandleIfNeeded(ref temporary, descriptor, FilterMode.Point,
                    TextureWrapMode.Clamp, name: "VoidTools Grayscale Temporary");
                CoreUtils.SetKeyword(material, "VOIDTOOLS_TEXTURE_ARRAY", descriptor.dimension == TextureDimension.Tex2DArray);
                var cmd = CommandBufferPool.Get("VoidTools Grayscale Values");
                try
                {
                    Blitter.BlitCameraTexture(cmd, source, temporary, material, 1);
                    Blitter.BlitCameraTexture(cmd, temporary, source);
                    context.ExecuteCommandBuffer(cmd);
                }
                finally { CommandBufferPool.Release(cmd); }
            }
            #pragma warning restore CS0618, CS0672

            public void Dispose() { temporary?.Release(); temporary = null; }
        }
    }
}
