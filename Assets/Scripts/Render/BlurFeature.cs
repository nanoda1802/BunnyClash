using Utils;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Render
{
   public class BlurFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            [Range(1, 8)] public int passCount = 3;
            public Material blurMaterial;
            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingPostProcessing;
        }

        public Settings settings = new();
        private BlurPass _pass;

        public override void Create()
        {
            _pass = new BlurPass(settings);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var cam = renderingData.cameraData.camera;
            
            if (BlurToggle.IsOn && settings.blurMaterial != null && cam.targetTexture == null)
                renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}