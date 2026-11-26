// Draws every cell of a grid in one draw call. The mesh has no real vertex data: each vertex derives its
// cell (SV_VertexID / vertices per cell) and its role in the cell polygon, and reads position and colour from
// the instance buffer written by GridInstanceBuilder.compute.
//
// Per cell with N corners: N fill triangles (fan over the inner polygon) followed by N outline quads
// (band between the outer and the inner polygon) = 9N vertices.
//
// Plain unlit pass without a LightMode tag, so URP (2D and Universal renderers) and the built-in pipeline
// all draw it; the MeshRenderer that carries it keeps the usual sorting layer / order.
Shader "Hephaestus/Grid/Procedural"
{
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5

            #include "UnityCG.cginc"
            #include "GridCommon.hlsl"

            StructuredBuffer<GridInstance> _Instances;
            StructuredBuffer<float2> _Corners; // [0, N) outer polygon, [N, 2N) inner polygon
            uint _CornerCount;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings Vert(uint vertexId : SV_VertexID)
            {
                Varyings output;

                uint cornerCount = _CornerCount;
                uint verticesPerCell = cornerCount * 9u;
                uint cellIndex = vertexId / verticesPerCell;
                uint local = vertexId - cellIndex * verticesPerCell;

                GridInstance instance = _Instances[cellIndex];
                if (instance.visible < 0.5)
                {
                    // Every vertex of the cell lands on the same point: zero-area triangles, no fragments.
                    output.positionCS = float4(0, 0, -2, 1);
                    output.color = 0;
                    return output;
                }

                float2 offset;
                float4 color;
                uint fillVertexCount = cornerCount * 3u;

                if (local < fillVertexCount)
                {
                    uint triangleIndex = local / 3u;
                    uint corner = local - triangleIndex * 3u;
                    offset = corner == 0u
                        ? float2(0, 0)
                        : _Corners[cornerCount + (triangleIndex + corner - 1u) % cornerCount];
                    color = instance.fill;
                }
                else
                {
                    uint outlineVertex = local - fillVertexCount;
                    uint quad = outlineVertex / 6u;
                    uint corner = outlineVertex - quad * 6u;
                    uint next = (quad + 1u) % cornerCount;

                    // Two triangles: (outer q, outer q+1, inner q+1) and (outer q, inner q+1, inner q).
                    uint polygonCorner = (corner == 1u || corner == 2u || corner == 4u) ? next : quad;
                    bool inner = corner == 2u || corner == 4u || corner == 5u;
                    offset = _Corners[(inner ? cornerCount : 0u) + polygonCorner];
                    color = instance.lineColor;
                }

                float3 positionOS = float3(instance.center + offset, 0);
                output.positionCS = UnityObjectToClipPos(positionOS);
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return input.color;
            }
            ENDHLSL
        }
    }
}
