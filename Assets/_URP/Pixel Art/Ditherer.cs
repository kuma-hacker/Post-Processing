using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace URP {
    public class Ditherer : ScriptableRendererFeature {
        private DithererPass m_Pass;

        public override void Create() {
            m_Pass = new DithererPass {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (renderingData.cameraData.cameraType == CameraType.Preview) return;

            var stack  = VolumeManager.instance.stack;
            var volume = stack.GetComponent<DithererVolume>();
            if (volume == null || !volume.IsActive()) return;

            renderer.EnqueuePass(m_Pass);
        }

        protected override void Dispose(bool disposing) {
            m_Pass?.Dispose();
        }

        // ─────────────────────────────────────────────────────────
        class DithererPass : ScriptableRenderPass {
            private Material m_Material;

            private class BlitPassData {
                public TextureHandle source;
                public Material      material;
                public int           passIndex;
            }

            private class DitherPassData {
                public TextureHandle source;
                public Material      material;
                public int           texWidth;
                public int           texHeight;
            }

            public DithererPass() {
                var shader = Shader.Find("Hidden/URP/Dither");
                if (shader != null)
                    m_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                else
                    Debug.LogError("Ditherer: shader 'Hidden/URP/Dither' not found.");
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) {
                if (m_Material == null) return;

                var stack  = VolumeManager.instance.stack;
                var volume = stack.GetComponent<DithererVolume>();
                if (volume == null) return;

                // ── Set material properties (main thread, before render) ──
                m_Material.SetFloat("_Spread",          volume.spread.value);
                m_Material.SetInt("_RedColorCount",     volume.redColorCount.value);
                m_Material.SetInt("_GreenColorCount",   volume.greenColorCount.value);
                m_Material.SetInt("_BlueColorCount",    volume.blueColorCount.value);
                m_Material.SetInt("_BayerLevel",        volume.bayerLevel.value);

                var resourceData = frameData.Get<UniversalResourceData>();
                var cameraData   = frameData.Get<UniversalCameraData>();

                var baseDesc = cameraData.cameraTargetDescriptor;
                baseDesc.depthBufferBits = 0;
                baseDesc.msaaSamples     = 1;

                int w = baseDesc.width, h = baseDesc.height;
                int downSamples     = volume.downSamples.value;
                bool pointFilterDown = volume.pointFilterDown.value;
                TextureHandle currentSource = resourceData.activeColorTexture;

                // ── Downsample loop ────────────────────────────
                for (int i = 0; i < downSamples; i++) {
                    int nw = w / 2, nh = h / 2;
                    if (nh < 2) break;
                    w = nw; h = nh;

                    var dsDesc = baseDesc;
                    dsDesc.width = w; dsDesc.height = h;
                    var dst = UniversalRenderer.CreateRenderGraphTexture(renderGraph, dsDesc, "_DitherDS", false);

                    var src = currentSource;
                    bool pf  = pointFilterDown;
                    using (var builder = renderGraph.AddRasterRenderPass<BlitPassData>("Ditherer_Down", out var pd)) {
                        pd.source    = src;
                        pd.material  = m_Material;
                        pd.passIndex = pf ? 1 : -1; // -1 = bilinear (no material)
                        builder.UseTexture(src);
                        builder.SetRenderAttachment(dst, 0);
                        builder.SetRenderFunc((BlitPassData data, RasterGraphContext ctx) => {
                            if (data.passIndex >= 0)
                                Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, data.passIndex);
                            else
                                Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), 0, false);
                        });
                    }
                    currentSource = dst;
                }

                // ── Dither pass at current (possibly downsampled) resolution ──
                var ditherDesc = baseDesc;
                ditherDesc.width = w; ditherDesc.height = h;
                m_Material.SetVector("_TexSize", new Vector4(w, h, 1f / w, 1f / h));
                var ditherDst = UniversalRenderer.CreateRenderGraphTexture(renderGraph, ditherDesc, "_DitherResult", false);

                var ditherSrc = currentSource;
                using (var builder = renderGraph.AddRasterRenderPass<DitherPassData>("Ditherer_Apply", out var pd)) {
                    pd.source    = ditherSrc;
                    pd.material  = m_Material;
                    pd.texWidth  = w;
                    pd.texHeight = h;
                    builder.UseTexture(ditherSrc);
                    builder.SetRenderAttachment(ditherDst, 0);
                    builder.SetRenderFunc((DitherPassData data, RasterGraphContext ctx) => {
                        data.material.SetVector("_TexSize", new Vector4(data.texWidth, data.texHeight,
                            1f / data.texWidth, 1f / data.texHeight));
                        Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, 0);
                    });
                }

                // ── Final point-filter blit to full-screen output ──
                var finalDesc = cameraData.cameraTargetDescriptor;
                finalDesc.depthBufferBits = 0;
                finalDesc.msaaSamples     = 1;
                var finalDst = UniversalRenderer.CreateRenderGraphTexture(renderGraph, finalDesc, "_DitherFinal", false);

                using (var builder = renderGraph.AddRasterRenderPass<BlitPassData>("Ditherer_Out", out var pd)) {
                    pd.source    = ditherDst;
                    pd.material  = m_Material;
                    pd.passIndex = 1;
                    builder.UseTexture(ditherDst);
                    builder.SetRenderAttachment(finalDst, 0);
                    builder.SetRenderFunc((BlitPassData data, RasterGraphContext ctx) => {
                        Blitter.BlitTexture(ctx.cmd, data.source, new Vector4(1, 1, 0, 0), data.material, data.passIndex);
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
