using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace _02_JobSystem
{
    /// <summary>
    /// オブジェクト一つのデータ構造
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ProceduralParam
    {
        public float3 WorldPosition;    // 表示座標
        public float2 ScreenPosition;   // スクリーン上の座標
        public float4 Color;            // 色
        public float Depth;             // 奥行きの値
        public int IsVisible;           // 可視状態
        public int IsInScreen;          // スクリーン内の判定
    };
}