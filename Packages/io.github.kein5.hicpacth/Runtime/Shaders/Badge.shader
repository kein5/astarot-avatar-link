// ASTAROT Avatar Link (Hicpacth): the badges' shader.
//
// An unlit, alpha-blended quad that turns to face the viewer. Every badge's object sits at the
// row's center, and its mesh holds its place in the row, so the whole row faces the viewer as one
// and stays a row from any side. The pivot is the object's origin; batching is turned off so that
// it stays there. The meshes face the avatar's front (+Z) with X mirrored, as someone in front of
// the avatar sees them, so X is turned back here.
//
// Where custom shaders are blocked, VRChat draws the fallback (VRCFallback): an unlit transparent
// quad that faces the avatar's front. Whether a badge shows is set by its object being active, not
// by this shader, so the fallback shows the same state.
Shader "Hicpacth/Badge"
{
    Properties
    {
        _MainTex ("Badges (atlas)", 2D) = "white" {}
        [ToggleUI] _Billboard ("Face the viewer", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
            "VRCFallback" = "UnlitTransparent"
        }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Billboard;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // The object's scale, so that the avatar's and the animation's scale still apply.
                float2 scale = float2(
                    length(unity_ObjectToWorld._m00_m10_m20),
                    length(unity_ObjectToWorld._m01_m11_m21));
                float3 pivot = UnityObjectToViewPos(float3(0, 0, 0));
                float3 facing = pivot + float3(float2(-v.vertex.x, v.vertex.y) * scale, 0);
                float3 fixedPos = UnityObjectToViewPos(v.vertex.xyz);
                float3 viewPos = lerp(fixedPos, facing, saturate(_Billboard));

                o.pos = mul(UNITY_MATRIX_P, float4(viewPos, 1));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv);
            }
            ENDCG
        }
    }
    Fallback Off
}
