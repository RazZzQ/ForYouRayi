using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class SceneColorFeature : ScriptableRendererFeature
{
    class SceneColorPass : ScriptableRenderPass
    {
        static readonly int _SceneColorID = Shader.PropertyToID("_SceneColorTexture");

        RTHandle sceneColorRT;
        RTHandle sourceRT;

        public SceneColorPass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            // AQUÍ SÍ EXISTE cameraColorTargetHandle (solo en compat mode)
            sourceRT = renderingData.cameraData.renderer.cameraColorTargetHandle;

            var desc = renderingData.cameraData.cameraTargetDescriptor;
            desc.depthBufferBits = 0;

            RenderingUtils.ReAllocateIfNeeded(
                ref sceneColorRT,
                desc,
                FilterMode.Bilinear,
                TextureWrapMode.Clamp,
                name: "_SceneColorTexture"
            );

            ConfigureTarget(sceneColorRT);
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.isSceneViewCamera)
                return;

            CommandBuffer cmd = CommandBufferPool.Get("Copy SceneColor");

            // Copia cámara RT
            Blitter.BlitCameraTexture(cmd, sourceRT, sceneColorRT);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        public override void OnCameraCleanup(CommandBuffer cmd)
        {
            // Exponer textura al shader
            Shader.SetGlobalTexture("_SceneColorTexture", sceneColorRT);
        }
    }

    SceneColorPass pass;

    public override void Create()
    {
        pass = new SceneColorPass();
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(pass);
    }
}
