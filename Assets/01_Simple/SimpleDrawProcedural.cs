using System;
using UnityEngine;

public class SimpleDrawProcedural : MonoBehaviour
{
    [SerializeField] private Material _material;
    [SerializeField] private int _count = 3;

    // CPU -> GPUへデータを送るための入れ物
    private ComputeBuffer _positionBuffer;
    private ComputeBuffer _colorBuffer;

    private void Start()
    {
        if (_material == null) return;
        
        // 適当にCount分の位置をずらしたバッファを作成
        var positions = new Vector3[_count];
        for (var i = 0; i < _count; ++i)
        {
            // ちょい右にずらす
            positions[i] = transform.position + new Vector3(2f, 0, 0) * i;
        }
        
        // 入れ物の作成。三角形なので[float x 3]の頂点データを個数分用意
        _positionBuffer = new ComputeBuffer(_count, sizeof(float) * 3);
        _positionBuffer.SetData(positions);

        // 色定義。Colorはfloat4
        var colors = new Vector4[_count];
        colors[0] = Color.red;
        colors[1] = Color.blue;
        colors[2] = Color.green;

        _colorBuffer = new ComputeBuffer(_count, sizeof(float) * 4);
        _colorBuffer.SetData(colors);
        
        // シェーダーにデータを送る
        _material.SetBuffer("_PositionBuffer", _positionBuffer);
        _material.SetBuffer("_ColorBuffer", _colorBuffer);
    }
    
    private void Update()
    {
        if (_material == null) return;
        
        // DrawProceduralを利用して三角形を描画。頂点は3つなのでx3のデータを渡す
        Graphics.DrawProcedural(
            _material,
            new Bounds(Vector3.zero, Vector3.one * 1000f), // 覆い隠す範囲を指定
            MeshTopology.Triangles,
            3,
            _count);
    }

    private void OnDestroy()
    {
        // 開放は忘れずに
        _positionBuffer?.Dispose();
        _colorBuffer?.Dispose();
    }
}
