Shader "CyberSiege/LockedPortrait"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tower", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Fragment
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Fragment vert(Vertex v)
            {
                Fragment o;
                o.position = UnityObjectToClipPos(v.position);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 frag(Fragment i) : SV_Target
            {
                half4 texel = tex2D(_MainTex, i.uv);
                half gray = dot(texel.rgb, half3(.213h, .715h, .072h));
                return half4(gray, gray, gray, texel.a * .74h) * i.color;
            }
            ENDCG
        }
    }
}
