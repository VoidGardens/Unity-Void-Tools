using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VoidTools
{
    public sealed class BuiltinGrayscaleBackend : IGrayscaleBackend
    {
        private readonly Dictionary<Camera, CommandBuffer> buffers = new Dictionary<Camera, CommandBuffer>();
        private readonly List<Camera> deadCameras = new List<Camera>();
        private static readonly int Temporary = Shader.PropertyToID("_VoidGrayscaleTemporary");
        private Material material;

        public bool Supports(RenderPipelineAsset pipeline) => pipeline == null;

        public void Enable(Material value)
        {
            material = value;
            Camera.onPreCull += PrepareCamera;
        }

        private void PrepareCamera(Camera camera)
        {
            deadCameras.Clear();
            foreach (var entry in buffers)
                if (entry.Key == null) { entry.Value.Release(); deadCameras.Add(entry.Key); }
            foreach (var dead in deadCameras) buffers.Remove(dead);

            if (GraphicsSettings.currentRenderPipeline != null || !GrayscaleView.ShouldRender(camera)) return;
            if (!buffers.TryGetValue(camera, out var cmd))
            {
                cmd = new CommandBuffer { name = "VoidTools Grayscale Values" };
                buffers.Add(camera, cmd);
                camera.AddCommandBuffer(CameraEvent.AfterEverything, cmd);
            }
            cmd.Clear();
            cmd.GetTemporaryRT(Temporary, camera.pixelWidth, camera.pixelHeight, 0, FilterMode.Point,
                RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            cmd.Blit(BuiltinRenderTextureType.CameraTarget, Temporary, material, 0);
            cmd.Blit(Temporary, BuiltinRenderTextureType.CameraTarget);
            cmd.ReleaseTemporaryRT(Temporary);
        }

        public void Dispose()
        {
            Camera.onPreCull -= PrepareCamera;
            foreach (var entry in buffers)
            {
                if (entry.Key != null) entry.Key.RemoveCommandBuffer(CameraEvent.AfterEverything, entry.Value);
                entry.Value.Release();
            }
            buffers.Clear();
        }
    }
}
