using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public class TerraformingBrushProcessor : System.IDisposable
    {
        private readonly ComputeShader _brushShader;
        private readonly int _applyBrushKernel;
        private readonly int _applyBrushSmoothKernel;
        private readonly int _applyBrushFlattenKernel;
        private readonly int _blendOffsetsKernel;
        private readonly int _clearOffsetsKernel;

        private static readonly int DimsId = Shader.PropertyToID("Dims");
        private static readonly int GridScaleId = Shader.PropertyToID("GridScale");
        private static readonly int BrushPosId = Shader.PropertyToID("BrushPos");
        private static readonly int BrushRadiusId = Shader.PropertyToID("BrushRadius");
        private static readonly int BrushStrengthId = Shader.PropertyToID("BrushStrength");
        private static readonly int FalloffTypeId = Shader.PropertyToID("FalloffType");
        private static readonly int FalloffPowerId = Shader.PropertyToID("FalloffPower");
        private static readonly int FlattenHeightId = Shader.PropertyToID("FlattenHeight");
        private static readonly int OffsetsId = Shader.PropertyToID("Offsets");
        private static readonly int VoxelsId = Shader.PropertyToID("Voxels");

        private bool _disposed;

        public TerraformingBrushProcessor(ComputeShader brushShader)
        {
            _brushShader = brushShader;

            _applyBrushKernel = _brushShader.FindKernel("ApplyBrush");
            _applyBrushSmoothKernel = _brushShader.FindKernel("ApplyBrushSmooth");
            _applyBrushFlattenKernel = _brushShader.FindKernel("ApplyBrushFlatten");
            _blendOffsetsKernel = _brushShader.FindKernel("BlendOffsets");
            _clearOffsetsKernel = _brushShader.FindKernel("ClearOffsets");
        }

        public void ApplyBrush(
            BrushParameters brush,
            ComputeBuffer voxelsBuffer,
            ComputeBuffer offsetsBuffer,
            Vector3Int dimensions,
            float gridScale)
        {
            SetCommonParameters(brush, dimensions, gridScale);
            SetBuffers(voxelsBuffer, offsetsBuffer);

            int kernel = GetKernelForMode(brush.Mode);
            DispatchThreads(kernel, dimensions);
        }

        public void BlendOffsets(
            ComputeBuffer voxelsBuffer,
            ComputeBuffer offsetsBuffer,
            Vector3Int dimensions)
        {
            _brushShader.SetBuffer(_blendOffsetsKernel, VoxelsId, voxelsBuffer);
            _brushShader.SetBuffer(_blendOffsetsKernel, OffsetsId, offsetsBuffer);
            _brushShader.SetInts(DimsId, dimensions.x, dimensions.y, dimensions.z);

            DispatchThreads(_blendOffsetsKernel, dimensions);
        }

        public void ClearOffsets(
            ComputeBuffer offsetsBuffer,
            Vector3Int dimensions)
        {
            _brushShader.SetBuffer(_clearOffsetsKernel, OffsetsId, offsetsBuffer);
            _brushShader.SetInts(DimsId, dimensions.x, dimensions.y, dimensions.z);

            DispatchThreads(_clearOffsetsKernel, dimensions);
        }

        public void ApplyBrushAndBlend(
            BrushParameters brush,
            ComputeBuffer voxelsBuffer,
            ComputeBuffer offsetsBuffer,
            Vector3Int dimensions,
            float gridScale)
        {
            ApplyBrush(brush, voxelsBuffer, offsetsBuffer, dimensions, gridScale);
            BlendOffsets(voxelsBuffer, offsetsBuffer, dimensions);
            ClearOffsets(offsetsBuffer, dimensions);
        }

        private void SetCommonParameters(BrushParameters brush, Vector3Int dimensions, float gridScale)
        {
            _brushShader.SetInts(DimsId, dimensions.x, dimensions.y, dimensions.z);
            _brushShader.SetFloat(GridScaleId, gridScale);
            _brushShader.SetVector(BrushPosId, brush.Position);
            _brushShader.SetFloat(BrushRadiusId, brush.Radius);
            _brushShader.SetFloat(BrushStrengthId, brush.Strength);
            _brushShader.SetInt(FalloffTypeId, (int)brush.Falloff);
            _brushShader.SetFloat(FalloffPowerId, brush.FalloffPower);
            _brushShader.SetFloat(FlattenHeightId, brush.FlattenHeight);
        }

        private void SetBuffers(ComputeBuffer voxelsBuffer, ComputeBuffer offsetsBuffer)
        {
            int kernel = _applyBrushKernel;
            _brushShader.SetBuffer(kernel, VoxelsId, voxelsBuffer);
            _brushShader.SetBuffer(kernel, OffsetsId, offsetsBuffer);

            kernel = _applyBrushSmoothKernel;
            _brushShader.SetBuffer(kernel, VoxelsId, voxelsBuffer);
            _brushShader.SetBuffer(kernel, OffsetsId, offsetsBuffer);

            kernel = _applyBrushFlattenKernel;
            _brushShader.SetBuffer(kernel, VoxelsId, voxelsBuffer);
            _brushShader.SetBuffer(kernel, OffsetsId, offsetsBuffer);
        }

        private int GetKernelForMode(BrushMode mode)
        {
            return mode switch
            {
                BrushMode.Push => _applyBrushKernel,
                BrushMode.Pull => _applyBrushKernel,
                BrushMode.Smooth => _applyBrushSmoothKernel,
                BrushMode.Flatten => _applyBrushFlattenKernel,
                _ => _applyBrushKernel
            };
        }

        private void DispatchThreads(int kernel, Vector3Int dimensions)
        {
            _brushShader.GetKernelThreadGroupSizes(kernel, out uint xc, out uint yc, out uint zc);

            int x = (dimensions.x + (int)xc - 1) / (int)xc;
            int y = (dimensions.y + (int)yc - 1) / (int)yc;
            int z = (dimensions.z + (int)zc - 1) / (int)zc;

            _brushShader.Dispatch(kernel, x, y, z);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
        }
    }
}
