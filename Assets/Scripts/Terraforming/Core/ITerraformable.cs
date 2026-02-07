using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public interface ITerraformable
    {
        void ApplyBrush(BrushParameters brush);
        void Smooth(Vector3 position, float radius, float strength);
        void Flatten(Vector3 position, float radius, float strength, float targetHeight);
        ComputeBuffer GetVoxelBuffer();
        ComputeBuffer GetOffsetsBuffer();
        Vector3Int GetDimensions();
        float GetGridScale();
        void RebuildMesh();
        void OnPrimitivesChanged();
    }
}
