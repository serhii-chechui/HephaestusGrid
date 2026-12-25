#ifndef HEPHAESTUS_GRID_COMMON_INCLUDED
#define HEPHAESTUS_GRID_COMMON_INCLUDED

// Must match GridStyleGpu.cs.
struct GridStyleGpu
{
    float4 fill;
    float4 lineColor;
    float4 pulse; // x = amount, y = speed (rad/s), z = 1 when the focus fade applies
};

// One rendered cell, written by GridInstanceBuilder.compute and read by the procedural vertex shader.
struct GridInstance
{
    float2 center;    // cell center in the grid's local space
    float visible;    // 0 = collapse the cell's triangles
    float padding;
    float4 fill;
    float4 lineColor;
};

#define GRID_STATE_HIDDEN 0x80000000u
#define GRID_STATE_LAYERS 0x7FFFFFFFu

#endif
