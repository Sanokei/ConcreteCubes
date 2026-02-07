using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public class BrushStrokeCommand : ITerraformCommand
    {
        private readonly ITerraformable _terraformable;
        private readonly float[] _voxelDelta;
        private readonly Vector3Int _dimensions;

        public string Description => "Brush Stroke";

        public BrushStrokeCommand(ITerraformable terraformable, float[] beforeData, float[] afterData)
        {
            _terraformable = terraformable;
            _dimensions = terraformable.GetDimensions();

            int count = _dimensions.x * _dimensions.y * _dimensions.z;
            _voxelDelta = new float[count];

            for (int i = 0; i < count; i++)
            {
                _voxelDelta[i] = afterData[i] - beforeData[i];
            }
        }

        public void Execute()
        {
            ApplyDelta(1f);
        }

        public void Undo()
        {
            ApplyDelta(-1f);
        }

        private void ApplyDelta(float sign)
        {
            var buffer = _terraformable.GetVoxelBuffer();
            if (buffer == null) return;

            int count = _dimensions.x * _dimensions.y * _dimensions.z;
            float[] currentData = new float[count];
            buffer.GetData(currentData);

            for (int i = 0; i < count; i++)
            {
                currentData[i] += _voxelDelta[i] * sign;
            }

            buffer.SetData(currentData);
            _terraformable.RebuildMesh();
        }
    }
}
