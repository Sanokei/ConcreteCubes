using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public class PrimitivesManager : MonoBehaviour, IDisposable
    {
        [Header("Compute Shader")]
        [SerializeField] private ComputeShader _primitiveCompute;

        [Header("Settings")]
        [SerializeField] private float _baseSdfValue = 1000f;

        [Header("Debug")]
        [SerializeField] private bool _showGizmos = true;

        [SerializeReference]
        private List<SdfPrimitive> _primitives = new List<SdfPrimitive>();

        private ComputeBuffer _primitivesBuffer;
        private int _evaluateKernel;
        private bool _isDirty = true;
        private bool _disposed;

        private static readonly int DimsId = Shader.PropertyToID("Dims");
        private static readonly int GridScaleId = Shader.PropertyToID("GridScale");
        private static readonly int PrimitivesId = Shader.PropertyToID("Primitives");
        private static readonly int PrimitiveCountId = Shader.PropertyToID("PrimitiveCount");
        private static readonly int BaseSdfValueId = Shader.PropertyToID("BaseSdfValue");
        private static readonly int VoxelsId = Shader.PropertyToID("Voxels");

        public event Action OnPrimitivesChanged;

        public IReadOnlyList<SdfPrimitive> Primitives => _primitives;
        public int PrimitiveCount => _primitives.Count;
        public bool IsDirty => _isDirty;

        private void Awake()
        {
            if (_primitiveCompute != null)
            {
                _evaluateKernel = _primitiveCompute.FindKernel("EvaluateMultiplePrimitives");
            }
        }

        private void OnDestroy()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _primitivesBuffer?.Dispose();
            _primitivesBuffer = null;
        }

        public SdfPrimitive AddPrimitive(SdfPrimitiveType type, Vector3 position)
        {
            SdfPrimitive primitive = type switch
            {
                SdfPrimitiveType.Sphere => new SdfSphere { Position = position, Radius = 1f },
                SdfPrimitiveType.Box => new SdfBox { Position = position, Size = Vector3.one },
                SdfPrimitiveType.Capsule => new SdfCapsule { Position = position, Radius = 0.5f, Height = 2f },
                SdfPrimitiveType.Cylinder => new SdfCylinder { Position = position, Radius = 0.5f, Height = 2f },
                _ => new SdfSphere { Position = position, Radius = 1f }
            };

            _primitives.Add(primitive);
            MarkDirty();
            return primitive;
        }

        public void AddPrimitive(SdfPrimitive primitive)
        {
            if (primitive == null) return;
            _primitives.Add(primitive);
            MarkDirty();
        }

        public bool RemovePrimitive(string id)
        {
            int index = _primitives.FindIndex(p => p.Id == id);
            if (index >= 0)
            {
                _primitives.RemoveAt(index);
                MarkDirty();
                return true;
            }
            return false;
        }

        public bool RemovePrimitive(SdfPrimitive primitive)
        {
            if (primitive == null) return false;
            return RemovePrimitive(primitive.Id);
        }

        public SdfPrimitive GetPrimitive(string id)
        {
            return _primitives.Find(p => p.Id == id);
        }

        public SdfPrimitive GetPrimitiveAt(int index)
        {
            if (index < 0 || index >= _primitives.Count) return null;
            return _primitives[index];
        }

        public void UpdatePrimitive(SdfPrimitive primitive)
        {
            if (primitive == null) return;

            int index = _primitives.FindIndex(p => p.Id == primitive.Id);
            if (index >= 0)
            {
                _primitives[index] = primitive;
                MarkDirty();
            }
        }

        public void Clear()
        {
            _primitives.Clear();
            MarkDirty();
        }

        public void MarkDirty()
        {
            _isDirty = true;
            OnPrimitivesChanged?.Invoke();
        }

        public void EvaluatePrimitives(
            ComputeBuffer voxelBuffer,
            Vector3Int dimensions,
            float gridScale)
        {
            if (_primitiveCompute == null || voxelBuffer == null) return;

            UpdatePrimitivesBuffer();

            _primitiveCompute.SetInts(DimsId, dimensions.x, dimensions.y, dimensions.z);
            _primitiveCompute.SetFloat(GridScaleId, gridScale);
            _primitiveCompute.SetFloat(BaseSdfValueId, _baseSdfValue);
            _primitiveCompute.SetInt(PrimitiveCountId, _primitives.Count);

            if (_primitivesBuffer != null && _primitives.Count > 0)
            {
                _primitiveCompute.SetBuffer(_evaluateKernel, PrimitivesId, _primitivesBuffer);
            }

            _primitiveCompute.SetBuffer(_evaluateKernel, VoxelsId, voxelBuffer);

            DispatchThreads(_evaluateKernel, dimensions);

            _isDirty = false;
        }

        private void UpdatePrimitivesBuffer()
        {
            int count = Mathf.Max(1, _primitives.Count);

            if (_primitivesBuffer == null || _primitivesBuffer.count != count)
            {
                _primitivesBuffer?.Dispose();
                _primitivesBuffer = new ComputeBuffer(count, PrimitiveGpuData.Stride);
            }

            if (_primitives.Count > 0)
            {
                var gpuData = new PrimitiveGpuData[_primitives.Count];
                for (int i = 0; i < _primitives.Count; i++)
                {
                    gpuData[i] = _primitives[i].ToGpuData();
                }
                _primitivesBuffer.SetData(gpuData);
            }
        }

        private void DispatchThreads(int kernel, Vector3Int dimensions)
        {
            _primitiveCompute.GetKernelThreadGroupSizes(kernel, out uint xc, out uint yc, out uint zc);

            int x = (dimensions.x + (int)xc - 1) / (int)xc;
            int y = (dimensions.y + (int)yc - 1) / (int)yc;
            int z = (dimensions.z + (int)zc - 1) / (int)zc;

            _primitiveCompute.Dispatch(kernel, x, y, z);
        }

        public List<SdfPrimitive> GetPrimitivesClone()
        {
            var clones = new List<SdfPrimitive>(_primitives.Count);
            foreach (var primitive in _primitives)
            {
                clones.Add(primitive.Clone());
            }
            return clones;
        }

        public void SetPrimitives(List<SdfPrimitive> primitives)
        {
            _primitives.Clear();
            if (primitives != null)
            {
                _primitives.AddRange(primitives);
            }
            MarkDirty();
        }

        private void OnDrawGizmos()
        {
            if (!_showGizmos) return;

            foreach (var primitive in _primitives)
            {
                DrawPrimitiveGizmo(primitive);
            }
        }

        private void DrawPrimitiveGizmo(SdfPrimitive primitive)
        {
            if (primitive == null) return;

            Gizmos.color = primitive.Operation switch
            {
                SdfOperation.Union => new Color(0.2f, 0.8f, 0.2f, 0.5f),
                SdfOperation.Subtract => new Color(0.8f, 0.2f, 0.2f, 0.5f),
                SdfOperation.Intersect => new Color(0.2f, 0.2f, 0.8f, 0.5f),
                _ => Color.white
            };

            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(
                transform.TransformPoint(primitive.Position),
                transform.rotation * primitive.Rotation,
                primitive.Scale
            );

            switch (primitive)
            {
                case SdfSphere sphere:
                    Gizmos.DrawWireSphere(Vector3.zero, sphere.Radius);
                    break;
                case SdfBox box:
                    Gizmos.DrawWireCube(Vector3.zero, box.Size);
                    break;
                case SdfCapsule capsule:
                    DrawCapsuleGizmo(capsule.Radius, capsule.Height);
                    break;
                case SdfCylinder cylinder:
                    DrawCylinderGizmo(cylinder.Radius, cylinder.Height);
                    break;
            }

            Gizmos.matrix = oldMatrix;
        }

        private void DrawCapsuleGizmo(float radius, float height)
        {
            float halfHeight = height * 0.5f - radius;

            Gizmos.DrawWireSphere(Vector3.up * halfHeight, radius);
            Gizmos.DrawWireSphere(Vector3.down * halfHeight, radius);

            Vector3 top = Vector3.up * halfHeight;
            Vector3 bottom = Vector3.down * halfHeight;

            Gizmos.DrawLine(top + Vector3.right * radius, bottom + Vector3.right * radius);
            Gizmos.DrawLine(top - Vector3.right * radius, bottom - Vector3.right * radius);
            Gizmos.DrawLine(top + Vector3.forward * radius, bottom + Vector3.forward * radius);
            Gizmos.DrawLine(top - Vector3.forward * radius, bottom - Vector3.forward * radius);
        }

        private void DrawCylinderGizmo(float radius, float height)
        {
            float halfHeight = height * 0.5f;
            Vector3 top = Vector3.up * halfHeight;
            Vector3 bottom = Vector3.down * halfHeight;

            int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                float angle1 = (i / (float)segments) * Mathf.PI * 2;
                float angle2 = ((i + 1) / (float)segments) * Mathf.PI * 2;

                Vector3 p1 = new Vector3(Mathf.Cos(angle1) * radius, 0, Mathf.Sin(angle1) * radius);
                Vector3 p2 = new Vector3(Mathf.Cos(angle2) * radius, 0, Mathf.Sin(angle2) * radius);

                Gizmos.DrawLine(top + p1, top + p2);
                Gizmos.DrawLine(bottom + p1, bottom + p2);
                Gizmos.DrawLine(top + p1, bottom + p1);
            }
        }
    }
}
