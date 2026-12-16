// Ters balıkgözü (pincushion): kenarlar hafifçe dışa doğru gerilir.
// Merkez (_Center) ekranın ortasına sabitlenir, resim altında kayarken mercek yerinde kalır.
Shader "Katana/UIPincushion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Strength ("Strength", Range(0, 0.3)) = 0.05
        _Center ("Center (uv)", Vector) = (0.5, 0.5, 0, 0)
        _HalfWidth ("Visible half width (uv)", Float) = 0.48
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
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
            fixed4 _Color;
            float _Strength;
            float4 _Center;
            float _HalfWidth;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 c = i.uv - _Center.xy;
                float2 p = c / _HalfWidth;                       // görünen alanın kenarı = 1
                float2 uv = _Center.xy + c * (1 - _Strength * dot(p, p));
                return tex2D(_MainTex, uv) * i.color;
            }
            ENDCG
        }
    }
}
