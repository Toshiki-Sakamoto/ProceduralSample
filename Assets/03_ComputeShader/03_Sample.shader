Shader "Custom/03_Sample"
{
    Properties
    {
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
            ZTest Always  // ComputeShaderでの遮蔽判定の可視化のためZTestは常に許可状態にする
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // オブジェクトデータ構造（C#側の構造体と並びを一致させる）
            struct ProceduralParam
            {
                float3 worldPosition;
                float2 screenPosition;
                float4 color;
                float Depth;
                int isVisible;
                int isInScreen;
            };
            StructuredBuffer<ProceduralParam> _ParamBuffer;
            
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
                
                // 一つのパラメータデータを取得
                ProceduralParam param = _ParamBuffer[input.instanceID];
                
                // ワールド位置を計算
                float3 worldPosition = param.worldPosition + localVertex;
                
                output.positionCS = TransformWorldToHClip(worldPosition);
                output.color = param.color;

                // 可視性チェックをデバッグで色を暗くしてみる
                if (param.isVisible == 0)
                {
                    output.color *= 0.3; // 暗くする
                }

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