using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace _02_JobSystem
{
    /// <summary>
    /// 一つのオブジェクトのパラメータが画面内に収まっているかを並列で処理する
    /// </summary>
    [BurstCompile]
    public struct TransformAndCullJob : IJobParallelFor
    {
        // ReadOnlyにすることで安全性が高いことを伝える
        [ReadOnly] public NativeArray<float3> WorldPositions;   // オブジェクトの座標配列
        [ReadOnly] public float4x4 ViewMatrix;
        [ReadOnly] public float4x4 ProjectionMatrix;
        [ReadOnly] public float2 ScreenSize;
        [ReadOnly] public float NearClip;
        [ReadOnly] public float FarClip;

        public NativeArray<ProceduralParam> Params;
  
        public void Execute(int index) // Indexが配列の各要素のIndex
        {
            // オブジェクト一つが画面内に収まっているか確認。もし収まっていなければ描画しなくて良いフラグを立てる
            var worldPos = WorldPositions[index];
            var viewPos = math.mul(ViewMatrix, new float4(worldPos, 1.0f)); // Z座標は前方 -Z に変換される
            var clipPos = math.mul(ProjectionMatrix, viewPos);
            
            // 画面内判定
            var isInScreen = 1;
            // 正規化デバイス空間に収まっているか（XYは従来どおりチェック）
            if (clipPos.w <= 0.001f) // そもそもカメラの後方にいるなら
            {
                isInScreen = 0;
            }
            else
            {
                var ndc = clipPos.xyz / clipPos.w;
                if (math.abs(ndc.x) > 1.0f || math.abs(ndc.y) > 1.0f)
                {
                    isInScreen = 0;
                }
            }

            // Zだけはビュー空間のnear/farで判定する（近すぎ／遠すぎを拾う）
            // viewPos.z は前方がマイナスなので、-NearClip <= viewPos.z <= -FarClip の範囲にあるかを見る
            var inZRange = viewPos.z <= -NearClip && viewPos.z >= -FarClip;
            if (!inZRange)
            {
                isInScreen = 0;
            }

            var ndcPos = clipPos.w > 0 ? clipPos.xyz / clipPos.w : float3.zero;
            
            // 画面内での座標を計算
            var screenPos = new float2(
                (ndcPos.x * 0.5f + 0.5f) * ScreenSize.x, // X: [-1,+1] -> [0,width]
                (1.0f - (ndcPos.y * 0.5f + 0.5f)) * ScreenSize.y // Y: [-1,+1] -> [0,height] (Y軸反転)
            );
            
            Params[index] = new ProceduralParam
            {
                WorldPosition = worldPos,
                ScreenPosition = screenPos,
                Color = new float4(1.0f, 1.0f, 1.0f, 1.0f), // 色は適当
                Depth = -viewPos.z,  // カメラ空間で深度比較する。前方がマイナスなので *-1 をしてプラスにする
                IsVisible = isInScreen,  // 今回は画面に収まってないに対して、非表示フラグも立てる
                IsInScreen = isInScreen,
            };
        }
    }
}
