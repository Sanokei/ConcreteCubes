using UnityEngine;
using MarchingCubes.Terraforming;

namespace MarchingCubes
{
    public sealed class TerraformBrushHandle : MonoBehaviour
    {
        public enum Mode
        {
            Push,
            Pull,
            Smooth,
            Flatten
        }

        [Header("Brush Settings")]
        [SerializeField] private Mode _mode = Mode.Push;
        [SerializeField] private float _radius = 1.0f;
        [SerializeField] private float _strength = 1.0f;
        [SerializeField] private bool _applyWhileDragging = true;

        [Header("Falloff Settings")]
        [SerializeField] private FalloffType _falloffType = FalloffType.Smooth;
        [SerializeField, Range(0.1f, 10f)] private float _falloffPower = 2.0f;

        [Header("Flatten Settings")]
        [SerializeField] private float _flattenHeight = 0f;

        [Header("Visual Feedback")]
        [SerializeField] private bool _showRadius = true;
        [SerializeField] private Color _radiusColor = Color.cyan;
        [SerializeField] private int _circleSegments = 32;

        // Properties
        public Mode BrushMode => _mode;
        public float Radius => _radius;
        public float Strength => _strength;
        public float SignedStrength => _mode == Mode.Push ? _strength : -_strength;
        public bool ApplyWhileDragging => _applyWhileDragging;
        public FalloffType Falloff => _falloffType;
        public float FalloffPower => _falloffPower;
        public float FlattenHeight => _flattenHeight;

        // Private fields
        private Transform _transform;

        void Awake()
        {
            _transform = transform;
            ValidateComponents();
        }

        void OnEnable()
        {
            ValidateComponents();
        }

        void OnValidate()
        {
            _radius = Mathf.Max(0.1f, _radius);
            _strength = Mathf.Max(0.1f, _strength);
            _circleSegments = Mathf.Clamp(_circleSegments, 8, 128);
        }

        public void Configure(Mode mode, float radius, float strength, bool applyWhileDragging)
        {
            _mode = mode;
            _radius = Mathf.Max(0.1f, radius);
            _strength = Mathf.Max(0.1f, strength);
            _applyWhileDragging = applyWhileDragging;

            UpdateVisuals();
        }

        public void Configure(Mode mode, float radius, float strength, bool applyWhileDragging,
            FalloffType falloff, float falloffPower, float flattenHeight = 0f)
        {
            Configure(mode, radius, strength, applyWhileDragging);
            _falloffType = falloff;
            _falloffPower = falloffPower;
            _flattenHeight = flattenHeight;
        }

        public BrushParameters GetBrushParameters()
        {
            return new BrushParameters
            {
                Position = _transform != null ? _transform.position : Vector3.zero,
                Radius = _radius,
                Strength = SignedStrength,
                Mode = (BrushMode)(int)_mode,
                Falloff = _falloffType,
                FalloffPower = _falloffPower,
                FlattenHeight = _flattenHeight
            };
        }

        public BrushParameters GetBrushParameters(Vector3 position)
        {
            var parameters = GetBrushParameters();
            parameters.Position = position;
            return parameters;
        }

        private void ValidateComponents()
        {
            if (_transform == null)
            {
                _transform = transform;
            }

            if (GetComponent<Collider>() == null)
            {
                Debug.LogWarning($"TerraformBrushHandle '{name}' is missing a collider! Adding a SphereCollider.", this);
                var sphereCollider = gameObject.AddComponent<SphereCollider>();
                sphereCollider.radius = _radius;
                sphereCollider.isTrigger = true;
            }

            if (GetComponent<MeshRenderer>() == null)
            {
                Debug.LogWarning($"TerraformBrushHandle '{name}' is missing a renderer! Creating a basic sphere.", this);
                CreateDefaultVisuals();
            }

            EnsureWritablePrimitive();

            var collider = GetComponent<SphereCollider>();
            if (collider != null)
            {
                collider.radius = _radius * 0.5f;
            }
        }

        private void CreateDefaultVisuals()
        {
            var meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null)
            {
                meshFilter = gameObject.AddComponent<MeshFilter>();
            }

            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null)
            {
                meshRenderer = gameObject.AddComponent<MeshRenderer>();
            }

            meshFilter.mesh = CreateSphereMesh(0.5f, 16, 16);
            meshFilter.mesh.name = $"{name}_BrushMesh";
            meshFilter.mesh.MarkDynamic();

            var material = new Material(Shader.Find("Sprites/Default"));
            material.color = GetModeColor();
            meshRenderer.material = material;
        }

        private void EnsureWritablePrimitive()
        {
            var meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null)
            {
                return;
            }

            if (meshFilter.mesh == meshFilter.sharedMesh)
            {
                meshFilter.mesh = Instantiate(meshFilter.sharedMesh);
            }

            meshFilter.mesh.name = $"{name}_BrushMesh";
            meshFilter.mesh.MarkDynamic();

            var meshCollider = GetComponent<MeshCollider>();
            if (meshCollider != null)
            {
                meshCollider.sharedMesh = meshFilter.mesh;
            }
        }

        private void UpdateVisuals()
        {
            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer != null && meshRenderer.material != null)
            {
                meshRenderer.material.color = GetModeColor();
            }

            _transform.localScale = Vector3.one * (_radius * 0.1f);
        }

        private Color GetModeColor()
        {
            return _mode switch
            {
                Mode.Push => Color.cyan,
                Mode.Pull => Color.magenta,
                Mode.Smooth => Color.yellow,
                Mode.Flatten => Color.green,
                _ => Color.white,
            };
        }

        private Mesh CreateSphereMesh(float radius, int latSegments, int lonSegments)
        {
            var mesh = new Mesh();
            var vertices = new Vector3[(latSegments + 1) * (lonSegments + 1)];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[latSegments * lonSegments * 6];

            int vertIndex = 0;
            for (int lat = 0; lat <= latSegments; lat++)
            {
                float latAngle = Mathf.PI * lat / latSegments;
                float sinLat = Mathf.Sin(latAngle);
                float cosLat = Mathf.Cos(latAngle);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float lonAngle = 2 * Mathf.PI * lon / lonSegments;
                    float sinLon = Mathf.Sin(lonAngle);
                    float cosLon = Mathf.Cos(lonAngle);

                    float x = cosLon * sinLat;
                    float y = cosLat;
                    float z = sinLon * sinLat;

                    vertices[vertIndex] = new Vector3(x, y, z) * radius;
                    normals[vertIndex] = new Vector3(x, y, z);
                    uv[vertIndex] = new Vector2((float)lon / lonSegments, (float)lat / latSegments);
                    vertIndex++;
                }
            }

            int triIndex = 0;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int current = lat * (lonSegments + 1) + lon;
                    int next = current + lonSegments + 1;

                    triangles[triIndex++] = current;
                    triangles[triIndex++] = next;
                    triangles[triIndex++] = current + 1;

                    triangles[triIndex++] = current + 1;
                    triangles[triIndex++] = next;
                    triangles[triIndex++] = next + 1;
                }
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            return mesh;
        }

        void OnDrawGizmos()
        {
            if (_showRadius && _transform != null)
            {
                Gizmos.color = _radiusColor;
                Gizmos.DrawWireSphere(_transform.position, _radius);
            }
        }

        public bool IsValid()
        {
            return _transform != null && _radius > 0 && _strength > 0;
        }
    }
}
