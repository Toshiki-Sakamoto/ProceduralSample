using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace _03_ComputeShader
{
    /// <summary>
    /// DepthTextureを利用して遮蔽判定を行うComputeShaderを実行する
    ///
    /// パスの組み立て役
    /// </summary>
    public class DepthTestFeature : ScriptableRendererFeature
    {
        /// <summary>
        /// 値をまとめたstruct：Passにセットする為のもの
        /// </summary>
        public class Param
        {
            public int ObjectCount;
            public ComputeBuffer ParamBuffer; 
            public ComputeShader DepthTestShader;
            public Material DrawMaterial;
        }
        
        [SerializeField] private ComputeShader _computeShader;  // 遮蔽判定用ComputeShader

        private readonly Param _param = new();
        private DepthTestRenderPass _renderPass;
        
        public override void Create()
        {
            _renderPass = new DepthTestRenderPass();
            _renderPass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        }

        /// <summary>
        /// 処理に必要なパラメータを渡す
        /// </summary>
        public void SetParameter(ComputeBuffer paramBuffer, int objectCount, Material drawMaterial)
        {
            _param.ParamBuffer = paramBuffer;
            _param.ObjectCount = objectCount;
            _param.DrawMaterial = drawMaterial;
        }

        /// <summary>
        /// フレーム単位で描画キューを組み立てる（カメラ毎）
        /// </summary>
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!Application.isPlaying) return;
            if (_param.ObjectCount <= 0) return;
            
            // 処理前に実行に必要なパラメータを渡す
            _param.DepthTestShader = _computeShader;
            _renderPass.Param = _param;
            
            renderer.EnqueuePass(_renderPass);
        }

        protected override void Dispose(bool disposing)
        {
            _renderPass?.Disable();
            
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// 実際のレンダリングパス
    /// </summary>
    public class DepthTestRenderPass : ScriptableRenderPass
    {
        public DepthTestFeature.Param Param;
        
        private RTHandle _depthTextureHandle;

        // RenderGraph用のパスデータ
        private class DepthTestPassData
        {
            public TextureHandle DepthTexture;
            public DepthTestFeature.Param Param;
        }

        // 描画用のパスデータ
        private class DrawPassData
        {
            public DepthTestFeature.Param Param;
        }

        public DepthTestRenderPass()
        {
            profilingSampler = new ProfilingSampler("DepthTest");
        }

        public void Disable()
        {
            _depthTextureHandle?.Release();
        }

        /// <summary>
        /// RenderGraphを組み立てる際に呼び出される。描画に関する設定から実行までを行う
        /// リソース利用宣言や依存関係などが解決される
        /// </summary>
        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            // URPのリソース情報とカメラ情報の取得
            var resourceData = frameData.Get<UniversalResourceData>();
            
            // pass 1: 遮蔽判定
            {
                // どういうリソースを利用するか、実行者の登録。など
                using var builder = renderGraph.AddComputePass<DepthTestPassData>("Depth Test", out var passData);
                builder.AllowPassCulling(false); // 書き込みがないパスはカリング処理されてスキップされるので、これで副作用あり扱いにしてRenderGraphのカリングを止める
                
                // カメラDepthは通常「不透明のみ」(cameraDepthTexture)
                // 今回は”テスト用”で、透明ZWriteも拾ってほしいため実際の深度ターゲットを読む（activeDepthTexture）
//                passData.DepthTexture = resourceData.cameraDepthTexture;
                passData.DepthTexture = resourceData.activeDepthTexture;
                passData.Param = Param;

                // 深度テスト用のテクスチャを読み込み専用で利用することを宣言
                builder.UseTexture(passData.DepthTexture, AccessFlags.Read);    

                builder.SetRenderFunc(static (DepthTestPassData data, ComputeGraphContext context) =>
                {
                    var param = data.Param;
                    var cmd = context.cmd;
                    
                    // ComputeBufferを実行
                    var kernel = param.DepthTestShader.FindKernel("DepthTest");
                    cmd.SetComputeTextureParam(param.DepthTestShader, kernel, "_DepthTexture", data.DepthTexture);  // 深度テクスチャの設定
                    cmd.SetComputeBufferParam(param.DepthTestShader, kernel, "_ObjectParamBuffer", param.ParamBuffer);  // オブジェクトのパラメータデータを設定
                    cmd.SetComputeIntParam(param.DepthTestShader, "_ObjectCount", param.ObjectCount);   // オブジェクト数の設定

                    // ComputeShaderの実行処理
                    var threadGroups = Mathf.CeilToInt(param.ObjectCount / 32.0f);
                    cmd.DispatchCompute(param.DepthTestShader, kernel, threadGroups, 1, 1);
                });
            }

            // pass 2 : 通常の描画（ラスタライズ）
            {
                using var drawPassBuilder = renderGraph.AddRasterRenderPass<DrawPassData>("Draw Procedural Objects", out var passData);

                passData.Param = Param;
                
                // 描画結果先のテクスチャ設定 : どのテクスチャのどのIndexに書き込むか
                drawPassBuilder.SetRenderAttachment(resourceData.activeColorTexture, 0); // カメラのカラーテクスチャ（バッファ）に描画
                drawPassBuilder.SetRenderAttachmentDepth(resourceData.activeDepthTexture); // 深度テクスチャ

                drawPassBuilder.SetRenderFunc(static (DrawPassData data, RasterGraphContext context) =>
                {
                    var param = data.Param;

                    // ComputeBuffer 描画シェーダーにパラメータを送る
                    param.DrawMaterial.SetBuffer("_ParamBuffer", param.ParamBuffer); 
            
                    // DrawProceduralを利用して三角形を描画。頂点は3つなのでx3のデータを渡す。
                    // URPのコマンドバッファに統合するためにcontext.cmdで描画
                    context.cmd.DrawProcedural(
                        Matrix4x4.identity,
                        param.DrawMaterial,
                        0,
                        MeshTopology.Triangles,
                        3,
                        param.ObjectCount);
                });
            }
        }
    }
}
