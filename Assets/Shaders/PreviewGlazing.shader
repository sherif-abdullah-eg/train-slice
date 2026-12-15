Shader "Ramses/PreviewGlazing"
{
    Properties { _Color("Glass tint", Color) = (0.48, 0.65, 0.77, 0.32) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Back
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = WorldSpaceViewDir(v.vertex);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float angle = 1.0 - saturate(abs(dot(normalize(i.normal), normalize(i.view))));
                float haze = pow(angle, 2.0);
                return fixed4(lerp(_Color.rgb, float3(0.67,0.78,0.84), haze * 0.3), min(0.64, _Color.a + 0.30 * haze));
            }
            ENDCG
        }
    }
}
