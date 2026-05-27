using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace URP {
    public class PixelArtFilter : ScriptableRendererFeature {
        private PixelArtFilterPass m_Pass;

        public override void Create() {
            m_Pass = new PixelArtFilterPass {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (renderingData.cameraData.cameraType == CameraType.Preview) return;

            var stack = VolumeManager.instance.stack;
            var volume = stack.GetComponent<PixelArtFilterVolume>();
            if (volume == null || !volume.IsActive()) return;

            renderer.EnqueuePass(m_Pass);
        }

        protected override void Dispose(bool disposing) {
            m_Pass?.Dispose();
        }

        // ─────────────────────────────────────────────────────────
        class PixelArtFilterPass : ScriptableRenderPass {
            private Material m_Material;

            private class PassData {
                public TextureHandle source;
                public Material material;
            }

            public PixelArtFilterPass() {
                var shader = Shader.Find("Hidden/URP/PixelArtFilter");
                if (shader != null)
                    m_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                else
                    Debug.LogError("PixelArtFilter: shader 'Hidden/URP/PixelArtFilter' not found.");
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) {
                if (m_Material == null) return;

                var stack = VolumeManager.instance.stack;
                var volume = stack.GetComponent<PixelArtFilterVolume>();
                if (volume == null || !volume.IsActive()) return;

                var resourceData = frameData.Get<UniversalResourceData>();
                var cameraData   = frameData.Get<UniversalCameraData>();

                var desc       = cameraData.cameraTargetDescriptor;
                desc.depthBufferBits = 0;
                desc.msaaSamples     = 1;

                int downSamples     = volume.downSamples.value;
                int w = desc.width, h = desc.height;
                TextureHandle currentSource = resourceData.activeColorTexture;

                // ── Downsample loop ────────────────────────────
                for (int i = 0; i < downSamples; i++) {
                    int nw = w / 2, nh = h / 2;
                    if (nh < 2) break;
                    w = nw; h = nh;

                    var dsDesc = desc;
                    dsDesc.width  = w;
                    dsDesc.height = h;
                    var dst = UniversalRenderer.CreateRenderGraphTexture(renderGraph, dsDesc, "_PixelArtDS", false);

                    var src = currentSource;
                    using (var builder = renderGraph.AddRasterRenderPass<PassData>("PixelArtFilter_Down", out var pd)) {
                        pd.source   = src;
                        pd.material = m_Material;
                        builder.UseTexture(src);
                        builder.SetRenderAttachment(dst, 0);
                        builder.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                            Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, 0);
                        });
                    }
                    currentSource = dst;
                }

                // ── Final point-filter stretch to full-screen ──
                var finalDst = UniversalRenderer.CreateRenderGraphTexture(
                    renderGraph, desc, "_PixelArtOut", false);

                var finalSrc = currentSource;
                using (var builder = renderGraph.AddRasterRenderPass<PassData>("PixelArtFilter_Out", out var pd)) {
                    pd.source   = finalSrc;
                    pd.material = m_Material;
                    builder.UseTexture(finalSrc);
                    builder.SetRenderAttachment(finalDst, 0);
                    builder.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                        Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, 0);
                    });
                }

                resourceData.cameraColor = finalDst;
            }

            public void Dispose() {
                CoreUtils.Destroy(m_Material);
                m_Material = null;
            }
        }
    }
}
