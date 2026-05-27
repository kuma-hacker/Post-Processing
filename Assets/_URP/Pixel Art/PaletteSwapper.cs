using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace URP {
    public class PaletteSwapper : ScriptableRendererFeature {
        private PaletteSwapperPass m_Pass;

        public override void Create() {
            m_Pass = new PaletteSwapperPass {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (renderingData.cameraData.cameraType == CameraType.Preview) return;

            var stack  = VolumeManager.instance.stack;
            var volume = stack.GetComponent<PaletteSwapperVolume>();
            if (volume == null || !volume.IsActive()) return;

            renderer.EnqueuePass(m_Pass);
        }

        protected override void Dispose(bool disposing) {
            m_Pass?.Dispose();
        }

        // ─────────────────────────────────────────────────────────
        class PaletteSwapperPass : ScriptableRenderPass {
            private Material m_Material;

            private class PassData {
                public TextureHandle source;
                public Material      material;
            }

            public PaletteSwapperPass() {
                var shader = Shader.Find("Hidden/URP/PaletteSwapper");
                if (shader != null)
                    m_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                else
                    Debug.LogError("PaletteSwapper: shader 'Hidden/URP/PaletteSwapper' not found.");
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) {
                if (m_Material == null) return;

                var stack  = VolumeManager.instance.stack;
                var volume = stack.GetComponent<PaletteSwapperVolume>();
                if (volume == null || !volume.IsActive()) return;

                // ── Set material properties on the main thread ──
                m_Material.SetTexture("_ColorPalette", volume.colorPalette.value);
                m_Material.SetInt("_Invert", volume.invert.value ? 1 : 0);

                var resourceData = frameData.Get<UniversalResourceData>();
                var cameraData   = frameData.Get<UniversalCameraData>();

                var desc = cameraData.cameraTargetDescriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples     = 1;

                TextureHandle source = resourceData.activeColorTexture;
                TextureHandle dest   = UniversalRenderer.CreateRenderGraphTexture(renderGraph, desc, "_PaletteSwapOut", false);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("PaletteSwapper", out var pd)) {
                    pd.source   = source;
                    pd.material = m_Material;
                    builder.UseTexture(source);
                    builder.SetRenderAttachment(dest, 0);
                    builder.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                        Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, 0);
                    });
                }

                resourceData.cameraColor = dest;
            }

            public void Dispose() {
                CoreUtils.Destroy(m_Material);
                m_Material = null;
            }
        }
    }
}
