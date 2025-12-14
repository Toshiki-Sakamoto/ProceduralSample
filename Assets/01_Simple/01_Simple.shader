Shader "Custom/01_Sample"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _TriangleSize ("Triangle Size", Float) = 1.0
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType"="Opaque" 
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Geometry"
        }
        
        Pass
        {
            Name "ForwardLit"
            Tags {"LightMode" = "UniversalForward"}
            
            Cull Off
            ZWrite On
            ZTest LEqual
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            
            // CPUから送られてきたデータを格納するバッファ
            StructuredBuffer<float3> _PositionBuffer;
            StructuredBuffer<float4> _ColorBuffer;
            
            float _TriangleSize;
            
            struct Attributes
            {
                uint vertexID : SV_VertexID;        // 頂点Index(三角形なので、0,1,2)
                uint instanceID : SV_InstanceID;    // インスタンスIndex
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
            };
            
            Varyings vert(Attributes input)
            {
                Varyings output;
                
                // 三角形の頂点を定義（ローカル座標）
                // input.vertexID [三角形の頂点Index(0, 1, 2)] を利用して頂点を決定
                float3 triangleVertices[3];
                triangleVertices[0] = float3(0, 0.5f, 0);      // 上
                triangleVertices[1] = float3(-0.5f, -0.5f, 0); // 左下
                triangleVertices[2] = float3(0.5f, -0.5f, 0);  // 右下
                float3 localVertex = triangleVertices[input.vertexID];
                
                // インスタンスのIndexを使って位置バッファから位置を取得
                float3 instancePosition = _PositionBuffer[input.instanceID];
                
                // ワールド位置を計算
                float3 worldPosition = instancePosition + localVertex;
                
                // クリップ空間に変換
                output.positionCS = TransformWorldToHClip(worldPosition);
                
                // 色も同じくバッファから取る
                output.color = _ColorBuffer[input.instanceID];
                
                return output;
            }
            
            float4 frag(Varyings input) : SV_Target
            {
                // 色返すだけ
                return input.color;
            }
            
            ENDHLSL
        }
    }
}