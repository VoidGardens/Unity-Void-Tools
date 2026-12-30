using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace VoidTools
{
    public sealed class HdrpGrayscaleBackend : IGrayscaleBackend
    {
        private GrayscalePass pass;
        public bool Supports(RenderPipelineAsset pipeline) => pipeline is HDRenderPipelineAsset;

        public void Enable(Material material)
        {
            pass = new GrayscalePass(material);
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.AfterPostProcess, pass, float.MinValue);
        }

        public void Dispose()
        {
            if (pass == null) return;
            CustomPassVolume.UnregisterGlobalCustomPass(pass);
            pass.ReleaseResources();
            pass = null;
        }

        private sealed class GrayscalePass : CustomPass
        {
            private readonly Material material;
            private RTHandle temporary;
            public GrayscalePass(Material material)
            {
                this.material = material;
                name = "VoidTools Grayscale Values";
                targetColorBuffer = TargetBuffer.Camera;
                targetDepthBuffer = TargetBuffer.None;
            }

            protected override void Execute(CustomPassContext ctx)
            {
                if (!GrayscaleView.ShouldRender(ctx.hdCamera.camera)) return;
                if (temporary == null)
                    temporary = RTHandles.Alloc(Vector2.one, slices: TextureXR.slices,
                        dimension: TextureXR.dimension, colorFormat: GraphicsFormat.R16G16B16A16_SFloat,
                        useDynamicScale: true, name: "VoidTools Grayscale Temporary");
                CoreUtils.SetKeyword(material, "VOIDTOOLS_TEXTURE_ARRAY", ctx.cameraColorBuffer.rt.dimension == TextureDimension.Tex2DArray);
                HDUtils.BlitCameraTexture(ctx.cmd, ctx.cameraColorBuffer, temporary, material, 1);
                HDUtils.BlitCameraTexture(ctx.cmd, temporary, ctx.cameraColorBuffer);
            }

            protected override void Cleanup() => ReleaseResources();
            public void ReleaseResources() { temporary?.Release(); temporary = null; }
        }
    }
}
