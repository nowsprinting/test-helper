// Copyright (c) 2023-2026 Koji Hasegawa.
// This software is released under the MIT License.

// Not a built-in shader: built-in shaders are precompiled, so they never show the placeholder
// the Editor renders while a shader variant is being compiled.
Shader "TestHelper/Tests/SingleColor"
{
    SubShader
    {
        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 vert(float4 vertex : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(vertex);
            }

            // Red: every channel differs from the cyan placeholder.
            fixed4 frag() : SV_Target
            {
                return fixed4(1, 0, 0, 1);
            }
            ENDCG
        }
    }
}
