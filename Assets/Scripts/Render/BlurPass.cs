using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Render
{
    public class BlurPass : ScriptableRenderPass
    {
        private class PassData
        {
            public TextureHandle Source;
            public Material Material;
        }
        
        private readonly BlurFeature.Settings _settings;
        private static readonly int s_BlitTextureID = Shader.PropertyToID("_BlitTexture");
        
        public BlurPass(BlurFeature.Settings settings)
        {
            _settings = settings;
            renderPassEvent = settings.passEvent;
        }
    
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            var cameraColorHandle = resourceData.activeColorTexture;

            var desc = renderGraph.GetTextureDesc(cameraColorHandle);
            desc.name = "_TempBlurRT";
            desc.depthBufferBits = 0;
            var tempHandle = renderGraph.CreateTexture(desc);

            for (int i = 0; i < _settings.passCount; i++)
            {
                using (var builder = renderGraph.AddRasterRenderPass<PassData>($"BlurPass_H_{i}", out var passData))
                {
                    passData.Source = cameraColorHandle;
                    passData.Material = _settings.blurMaterial;

                    builder.UseTexture(cameraColorHandle, AccessFlags.Read);
                    builder.SetRenderAttachment(tempHandle, 0, AccessFlags.Write);

                    builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                    {
                        data.Material.SetTexture(s_BlitTextureID, data.Source);
                        Blitter.BlitTexture(ctx.cmd, data.Source, Vector2.one, data.Material, 0);
                    });
                }

                using (var builder = renderGraph.AddRasterRenderPass<PassData>($"BlurPass_V_{i}", out var passData2))
                {
                    passData2.Source = tempHandle;
                    passData2.Material = _settings.blurMaterial;

                    builder.UseTexture(tempHandle, AccessFlags.Read);
                    builder.SetRenderAttachment(cameraColorHandle, 0, AccessFlags.Write);

                    builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                    {
                        data.Material.SetTexture(s_BlitTextureID, data.Source);
                        Blitter.BlitTexture(ctx.cmd, data.Source, Vector2.one, data.Material, 1);
                    });
                }
            }
        }
    }
}