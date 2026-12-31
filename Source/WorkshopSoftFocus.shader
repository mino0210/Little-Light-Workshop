Shader "CircuitFlow/Workshop Soft Focus"
{
    Properties
    {
        [PerRendererData] _MainTex ("Workshop sprite", 2D) = "white" {}
        _MipBias ("Extra blur in mip levels", Range(0,5)) = 3
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float _MipBias;
            fixed4 _Color;
            float4 _ClipRect;
            struct Input { float4 position:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Output { float4 position:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float2 local:TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                o.position=UnityObjectToClipPos(v.position);
                o.uv=v.uv; o.color=v.color*_Color; o.local=v.position.xy;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                fixed4 color=tex2Dbias(_MainTex,float4(i.uv,0,_MipBias))*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
