Shader "Mapeamento/CameraFundo"
{
    Properties { _MainTex ("Imagem", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _VideoTransform;
            float _Mirror;
            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 p = (input.uv - .5) * _VideoTransform.xy;
                float c = _VideoTransform.z, s = _VideoTransform.w;
                float2 uv = float2(p.x*c-p.y*s, p.x*s+p.y*c) + .5;
                uv.y = lerp(uv.y, 1-uv.y, _Mirror);
                return tex2D(_MainTex, uv);
            }
            ENDCG
        }
    }
}
