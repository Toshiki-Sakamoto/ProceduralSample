using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace _02_JobSystem
{
    public class JobSystemTest : MonoBehaviour
    {
        [SerializeField] private Material _material;
        [SerializeField] private int _count = 100;
        
        private ComputeBuffer _paramBuffer; // Shader内部で利用するのでComputeBuffer
        private NativeArray<ProceduralParam> _params;   // JobSystemで利用する配列はNativeArrayで定義
        private NativeArray<float3> _worldPositions;
        private JobHandle _jobHandle;
        private Camera _camera; // カメラをキャッシュ
        
        private void Start()
        {
            _paramBuffer = new ComputeBuffer(_count, Marshal.SizeOf<ProceduralParam>());
            _params = new NativeArray<ProceduralParam>(_count, Allocator.Persistent);
            _worldPositions = new NativeArray<float3>(_count, Allocator.Persistent);
            
            // 一つの頂点座標を画面中央からランダムに散らして生成
            for (var i = 0; i < _count; ++i)
            {
                var t = (float)i / _count;
                
                // ランダムな角度と距離で画面中央から散らす
                var angle = UnityEngine.Random.Range(0f, 2f * Mathf.PI);
                var distance = UnityEngine.Random.Range(0f, 10f);
                
                var x = Mathf.Cos(angle) * distance;
                var z = Mathf.Sin(angle) * distance;
                var y = UnityEngine.Random.Range(-10f, 10f); // Y軸もランダムに

                _worldPositions[i] = new float3(x, y, z);
            }
            
            _camera = Camera.main; // カメラをキャッシュ
        }

        private void Update()
        {
            if (_paramBuffer == null) return;
            if (_camera == null) return; // カメラがnullの場合は処理を停止
            
            // Jobを実行する
            var job = new TransformAndCullJob()
            {
                WorldPositions = _worldPositions,
                ViewMatrix = _camera.worldToCameraMatrix,
                ProjectionMatrix = _camera.projectionMatrix,
                ScreenSize = new float2(_camera.pixelWidth, _camera.pixelHeight),
                Params = _params,   // これに書き込んでもらう
            };

            // Count分処理してもらう。第二引数はバッチ数で1回の処理単位(1回のCPUコアに渡される数)。
            _jobHandle = job.Schedule(_count, 1);
            _jobHandle.Complete(); // 計算が終わるまで同期的に待機
            
            // JobSystemで計算した結果をComputeBufferに転送
            _paramBuffer.SetData(_params);
            
            // Sample01と同じように描画
            _material.SetBuffer("_ParamBuffer", _paramBuffer); // パラメータ構造体を渡す
            
            // DrawProceduralを利用して三角形を描画。頂点は3つなのでx3のデータを渡す
            Graphics.DrawProcedural(
                _material,
                new Bounds(Vector3.zero, Vector3.one * 10000f), // 覆い隠す範囲を雑に指定
                MeshTopology.Triangles,
                3,
                _count);
        }

        private void OnDestroy()
        {
            // 後処理を忘れずに
            _paramBuffer?.Release();
            
            if (_params.IsCreated) _params.Dispose();
            if (_worldPositions.IsCreated) _worldPositions.Dispose();
        }
    }
}