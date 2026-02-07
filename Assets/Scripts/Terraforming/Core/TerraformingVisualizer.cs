using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarchingCubes.Terraforming
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TerraformingVisualizer : TerraformingNoiseVisualizer, ITerraformable
    {
        [Header("Grid Settings")]
        [SerializeField] private Vector3Int _dimensions = new Vector3Int(64, 32, 64);
        [SerializeField] private float _gridScale = 4.0f / 64;
        [SerializeField] private int _triangleBudget = 65536;
        [SerializeField] private float _targetValue = 0f;

        [Header("Compute Shaders")]
        [SerializeField] private ComputeShader _brushCompute;
        [SerializeField] private ComputeShader _builderCompute;
        [SerializeField] private ComputeShader _primitiveCompute;

        [Header("Initial State")]
        [SerializeField] private InitialShape _initialShape = InitialShape.Sphere;
        [SerializeField] private float _initialSize = 1f;

        [Header("Collision")]
        [SerializeField] private bool _updateMeshCollider = true;

        public enum InitialShape { None, Plane, Sphere, Box }

        private int VoxelCount => _dimensions.x * _dimensions.y * _dimensions.z;

        private ComputeBuffer _voxelBuffer;
        private ComputeBuffer _offsetsBuffer;
        private ComputeBuffer _baseSdfBuffer;
        private MeshBuilder _builder;
        private TerraformingBrushProcessor _brushProcessor;
        private MeshFilter _meshFilter;
        private MeshCollider _meshCollider;
        private Mesh _colliderMesh; // CPU copy used by MeshCollider; we own and destroy it
        private bool _colliderFallbackLogged;
        private bool _isDirty;
        private bool _primitivesChanged;

        public Vector3Int Dimensions => _dimensions;
        public float GridScale => _gridScale;

        private void OnValidate()
        {
            _dimensions = Vector3Int.Max(_dimensions, Vector3Int.one * 4);
            _gridScale = Mathf.Max(0.001f, _gridScale);
            _triangleBudget = Mathf.Max(1024, _triangleBudget);
        }

        private void Start()
        {
            Initialize();
        }

        public override void Initialize()
        {
            if (_builderCompute == null)
            {
                Debug.LogError($"TerraformingVisualizer '{name}' is missing the Builder Compute Shader reference!", this);
                return;
            }

            _meshFilter = GetComponent<MeshFilter>();
            _meshCollider = GetComponent<MeshCollider>();

            _voxelBuffer = new ComputeBuffer(VoxelCount, sizeof(float));
            _offsetsBuffer = new ComputeBuffer(VoxelCount, sizeof(float));
            _baseSdfBuffer = new ComputeBuffer(VoxelCount, sizeof(float));

            _builder = new MeshBuilder(_dimensions, _triangleBudget, _builderCompute);

            if (_brushCompute != null)
            {
                _brushProcessor = new TerraformingBrushProcessor(_brushCompute);
            }

            InitializeVoxelField();
            RebuildMesh();
        }

        private void InitializeVoxelField()
        {
            float[] initialData = new float[VoxelCount];
            Vector3 dimsHalf = (Vector3)_dimensions * 0.5f;

            for (int z = 0; z < _dimensions.z; z++)
            {
                for (int y = 0; y < _dimensions.y; y++)
                {
                    for (int x = 0; x < _dimensions.x; x++)
                    {
                        int index = x + _dimensions.x * (y + _dimensions.y * z);
                        Vector3 localPos = _gridScale * (new Vector3(x, y, z) + Vector3.one * 0.5f - dimsHalf);

                        initialData[index] = _initialShape switch
                        {
                            InitialShape.Plane => localPos.y,
                            InitialShape.Sphere => localPos.magnitude - _initialSize,
                            InitialShape.Box => SdfBox(localPos, Vector3.one * _initialSize * 0.5f),
                            _ => _initialSize // No shape - empty space
                        };
                    }
                }
            }

            _voxelBuffer.SetData(initialData);
            _baseSdfBuffer.SetData(initialData);

            float[] zeros = new float[VoxelCount];
            _offsetsBuffer.SetData(zeros);
        }

        private static float SdfBox(Vector3 p, Vector3 b)
        {
            Vector3 q = new Vector3(Mathf.Abs(p.x), Mathf.Abs(p.y), Mathf.Abs(p.z)) - b;
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f);
        }

        private void OnDestroy()
        {
            if (_colliderMesh != null)
            {
                Destroy(_colliderMesh);
                _colliderMesh = null;
            }
            _voxelBuffer?.Dispose();
            _offsetsBuffer?.Dispose();
            _baseSdfBuffer?.Dispose();
            _builder?.Dispose();
            _brushProcessor?.Dispose();
        }

        private void Update()
        {
            if (_isDirty || _primitivesChanged)
            {
                if (_primitivesChanged)
                {
                    RecomputeFromPrimitives();
                    _primitivesChanged = false;
                }

                RebuildMesh();
                _isDirty = false;
            }
        }

        public override void ApplyBrush(Vector3 position, float radius, float strength)
        {
            var brush = new BrushParameters
            {
                Position = transform.InverseTransformPoint(position),
                Radius = radius,
                Strength = strength,
                Mode = strength >= 0 ? BrushMode.Push : BrushMode.Pull,
                Falloff = FalloffType.Smooth,
                FalloffPower = 2f,
                FlattenHeight = 0f
            };

            ApplyBrush(brush);
        }

        public void ApplyBrush(BrushParameters brush)
        {
            if (_brushProcessor == null || _voxelBuffer == null) return;

            var localBrush = brush;
            localBrush.Position = transform.InverseTransformPoint(brush.Position);

            _brushProcessor.ApplyBrushAndBlend(localBrush, _voxelBuffer, _offsetsBuffer, _dimensions, _gridScale);
            _isDirty = true;
        }

        public void Smooth(Vector3 position, float radius, float strength)
        {
            var brush = new BrushParameters
            {
                Position = transform.InverseTransformPoint(position),
                Radius = radius,
                Strength = strength,
                Mode = BrushMode.Smooth,
                Falloff = FalloffType.Smooth,
                FalloffPower = 2f
            };

            ApplyBrush(brush);
        }

        public void Flatten(Vector3 position, float radius, float strength, float targetHeight)
        {
            var brush = new BrushParameters
            {
                Position = transform.InverseTransformPoint(position),
                Radius = radius,
                Strength = strength,
                Mode = BrushMode.Flatten,
                Falloff = FalloffType.Smooth,
                FalloffPower = 2f,
                FlattenHeight = targetHeight
            };

            ApplyBrush(brush);
        }

        public void RebuildMesh()
        {
            if (_builder == null || _voxelBuffer == null) return;

            _builder.BuildIsosurface(_voxelBuffer, _targetValue, _gridScale);

            var mesh = _builder.Mesh;
            if (mesh == null) return;

            if (_meshFilter != null)
            {
                _meshFilter.sharedMesh = mesh;
            }

            // Defer collider update to next frame so GPU has finished writing mesh data
            if (_updateMeshCollider && _meshCollider != null && mesh.vertexCount > 0)
            {
                StartCoroutine(DeferredUpdateMeshCollider(mesh));
            }
        }

        private IEnumerator DeferredUpdateMeshCollider(Mesh mesh)
        {
            yield return null; // Wait one frame for GPU to complete compute
            if (_meshCollider != null && mesh != null && mesh.vertexCount > 0)
            {
                UpdateMeshCollider(mesh);
            }
        }

        private void UpdateMeshCollider(Mesh sourceMesh)
        {
            if (sourceMesh == null || _meshCollider == null) return;

            try
            {
                if (_builder == null)
                {
                    throw new InvalidOperationException("MeshBuilder not initialized");
                }

                // Use actual triangle count from the last build; the GPU mesh buffer is larger and cleared slots are zeroed.
                int triangleCount = _builder.GetTriangleCount();
                int maxTriangles = sourceMesh.vertexCount / 3;
                triangleCount = Mathf.Min(triangleCount, maxTriangles);
                if (triangleCount <= 0)
                {
                    throw new InvalidOperationException("No triangles generated");
                }

                int vertexCount = triangleCount * 3;
                int indexCount = vertexCount;

                GraphicsBuffer vBuf = sourceMesh.GetVertexBuffer(0);
                GraphicsBuffer iBuf = sourceMesh.GetIndexBuffer();
                if (vBuf == null || iBuf == null)
                {
                    throw new InvalidOperationException("Mesh buffers unavailable");
                }

                int stride = sourceMesh.GetVertexBufferStride(0);
                int floatPerVertex = stride / sizeof(float);
                float[] vertexFloats = new float[vertexCount * floatPerVertex];
                vBuf.GetData(vertexFloats, 0, 0, vertexCount * floatPerVertex);

                Vector3[] vertices = new Vector3[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                {
                    int o = i * floatPerVertex;
                    vertices[i] = new Vector3(vertexFloats[o], vertexFloats[o + 1], vertexFloats[o + 2]);
                }

                int[] indices = new int[indexCount];
                if (sourceMesh.indexFormat == IndexFormat.UInt32)
                {
                    uint[] indicesU = new uint[indexCount];
                    iBuf.GetData(indicesU, 0, 0, indexCount);
                    for (int i = 0; i < indexCount; i++)
                        indices[i] = (int)indicesU[i];
                }
                else
                {
                    ushort[] indicesUS = new ushort[indexCount];
                    iBuf.GetData(indicesUS, 0, 0, indexCount);
                    for (int i = 0; i < indexCount; i++)
                        indices[i] = indicesUS[i];
                }

                if (_colliderMesh != null)
                    Destroy(_colliderMesh);
                _colliderMesh = new Mesh { name = "ColliderMesh" };
                _colliderMesh.SetVertices(vertices);
                _colliderMesh.SetTriangles(indices, 0);
                _colliderMesh.RecalculateBounds();

                _meshCollider.sharedMesh = null;
                _meshCollider.sharedMesh = _colliderMesh;
            }
            catch (Exception ex)
            {
                FallbackAssignCollider(sourceMesh, ex);
            }
        }

        private void FallbackAssignCollider(Mesh sourceMesh, Exception exception)
        {
            if (!_colliderFallbackLogged)
            {
                Debug.LogWarning(
                    $"TerraformingVisualizer '{name}': Collider fallback to source mesh. Reason: {exception.Message}",
                    this);
                _colliderFallbackLogged = true;
            }

            if (_colliderMesh != null)
            {
                Destroy(_colliderMesh);
                _colliderMesh = null;
            }

            _meshCollider.sharedMesh = null;
            _meshCollider.sharedMesh = sourceMesh;
        }

        public override void ResetTerrain()
        {
            if (_baseSdfBuffer != null && _voxelBuffer != null)
            {
                float[] baseData = new float[VoxelCount];
                _baseSdfBuffer.GetData(baseData);
                _voxelBuffer.SetData(baseData);

                float[] zeros = new float[VoxelCount];
                _offsetsBuffer.SetData(zeros);

                _isDirty = true;
            }
        }

        public override bool IsValid()
        {
            return _brushCompute != null && _builderCompute != null;
        }

        public ComputeBuffer GetVoxelBuffer() => _voxelBuffer;
        public ComputeBuffer GetOffsetsBuffer() => _offsetsBuffer;
        public Vector3Int GetDimensions() => _dimensions;
        public float GetGridScale() => _gridScale;

        public void OnPrimitivesChanged()
        {
            _primitivesChanged = true;
        }

        private void RecomputeFromPrimitives()
        {
            // This will be called when primitives change
            // The PrimitivesManager will update the _baseSdfBuffer
            // Then we need to reapply offsets
        }

        public void SetBaseSdfBuffer(ComputeBuffer buffer)
        {
            if (buffer == null || buffer.count != VoxelCount) return;

            float[] data = new float[VoxelCount];
            buffer.GetData(data);
            _baseSdfBuffer.SetData(data);
            _voxelBuffer.SetData(data);

            float[] offsets = new float[VoxelCount];
            _offsetsBuffer.GetData(offsets);

            for (int i = 0; i < VoxelCount; i++)
            {
                data[i] += offsets[i];
            }
            _voxelBuffer.SetData(data);

            _isDirty = true;
        }

        public float[] GetVoxelData()
        {
            if (_voxelBuffer == null) return null;

            float[] data = new float[VoxelCount];
            _voxelBuffer.GetData(data);
            return data;
        }

        public float[] GetOffsetsData()
        {
            if (_offsetsBuffer == null) return null;

            float[] data = new float[VoxelCount];
            _offsetsBuffer.GetData(data);
            return data;
        }

        public void SetOffsetsData(float[] data)
        {
            if (_offsetsBuffer == null || data == null || data.Length != VoxelCount) return;

            _offsetsBuffer.SetData(data);
            _primitivesChanged = true;
        }
    }
}
