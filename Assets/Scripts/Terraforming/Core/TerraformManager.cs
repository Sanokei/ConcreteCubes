using System.Collections.Generic;
using UnityEngine;
using MarchingCubes.Terraforming;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MarchingCubes
{
    public sealed class TerraformManager : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] TerraformingNoiseVisualizer _visualizer = null;
        [SerializeField] PrimitivesManager _primitivesManager = null;
        [SerializeField] PrimitiveHandleController _handleController = null;
        [SerializeField] Camera _camera = null;

        [Header("Raycast")]
        [Tooltip("Layers to hit when terraforming (e.g. Terrain only). Exclude Player/Default so the brush hits the mesh, not the player.")]
        [SerializeField] LayerMask _terrainMask = ~0;
        [Tooltip("Layers to hit when picking a brush handle (e.g. UI/Handles).")]
        [SerializeField] LayerMask _handleMask = ~0;
        [SerializeField] float _maxRayDistance = 500f;

        [Header("Brush Handles")]
        [SerializeField] bool _autoCreateHandles = true;
        [SerializeField] float _defaultRadius = 0.5f;
        [SerializeField] float _defaultStrength = 1.0f;
        [SerializeField] bool _applyWhileDragging = true;
        [SerializeField] int _handleLayer = 0;

        [Header("Mode")]
        [SerializeField] private bool _primitiveEditMode = false;

        readonly List<TerraformBrushHandle> _handles = new List<TerraformBrushHandle>();
        TerraformBrushHandle _activeHandle;
        private TerraformCommandStack _commandStack;

        public bool PrimitiveEditMode
        {
            get => _primitiveEditMode;
            set => _primitiveEditMode = value;
        }

        public TerraformCommandStack CommandStack => _commandStack;
        public PrimitivesManager PrimitivesManager => _primitivesManager;

        void Start()
        {
            if (_camera == null) _camera = Camera.main;
            if (_visualizer == null) _visualizer = FindAnyObjectByType<TerraformingNoiseVisualizer>();
            if (_primitivesManager == null) _primitivesManager = FindAnyObjectByType<PrimitivesManager>();
            if (_handleController == null) _handleController = FindAnyObjectByType<PrimitiveHandleController>();

            _commandStack = new TerraformCommandStack(50);

            if (_primitivesManager != null)
            {
                _primitivesManager.OnPrimitivesChanged += OnPrimitivesChanged;
            }

            EnsureTerrainCollider();
            CacheHandles();

            // Terrain must not be a child of a brush handle or it will move when dragging
            if (_visualizer != null && _visualizer.transform.parent != null &&
                _visualizer.transform.parent.GetComponentInParent<TerraformBrushHandle>() != null)
            {
                Debug.LogWarning("TerraformManager: Terrain visualizer is under a brush handle. It will move when you drag. Reparent the terrain so it is not a child of a handle.", _visualizer);
            }

            if (_autoCreateHandles && _handles.Count == 0)
                CreateDefaultHandles();
        }

        void OnDestroy()
        {
            if (_primitivesManager != null)
            {
                _primitivesManager.OnPrimitivesChanged -= OnPrimitivesChanged;
            }
        }

        void Update()
        {
            if (_camera == null || _visualizer == null) return;

            HandleKeyboardShortcuts();

            if (_primitiveEditMode)
            {
                return;
            }

            if (GetMouseButtonDown())
                BeginDrag();

            if (GetMouseButtonUp())
                EndDrag();

            if (_activeHandle != null && GetMouseButton())
                DragActiveHandle();
        }

        void HandleKeyboardShortcuts()
        {
            // Toggle primitive edit mode with Tab
            if (GetKeyDown(KeyCode.Tab))
            {
                _primitiveEditMode = !_primitiveEditMode;
            }

            // Undo/Redo
            if (GetKey(KeyCode.LeftControl) || GetKey(KeyCode.RightControl))
            {
                if (GetKeyDown(KeyCode.Z))
                {
                    if (GetKey(KeyCode.LeftShift) || GetKey(KeyCode.RightShift))
                        _commandStack?.Redo();
                    else
                        _commandStack?.Undo();
                }
                else if (GetKeyDown(KeyCode.Y))
                {
                    _commandStack?.Redo();
                }
            }

            // Number keys for brush modes (when not in primitive edit mode)
            if (!_primitiveEditMode && _activeHandle != null)
            {
                if (GetKeyDown(KeyCode.Alpha1))
                    SetActiveHandleMode(TerraformBrushHandle.Mode.Push);
                else if (GetKeyDown(KeyCode.Alpha2))
                    SetActiveHandleMode(TerraformBrushHandle.Mode.Pull);
                else if (GetKeyDown(KeyCode.Alpha3))
                    SetActiveHandleMode(TerraformBrushHandle.Mode.Smooth);
                else if (GetKeyDown(KeyCode.Alpha4))
                    SetActiveHandleMode(TerraformBrushHandle.Mode.Flatten);
            }

            // Primitive spawning shortcuts (in primitive edit mode)
            if (_primitiveEditMode && _primitivesManager != null)
            {
                if (GetKeyDown(KeyCode.Alpha1))
                    SpawnPrimitiveAtCursor(SdfPrimitiveType.Sphere);
                else if (GetKeyDown(KeyCode.Alpha2))
                    SpawnPrimitiveAtCursor(SdfPrimitiveType.Box);
                else if (GetKeyDown(KeyCode.Alpha3))
                    SpawnPrimitiveAtCursor(SdfPrimitiveType.Capsule);
                else if (GetKeyDown(KeyCode.Alpha4))
                    SpawnPrimitiveAtCursor(SdfPrimitiveType.Cylinder);
            }
        }

        void SetActiveHandleMode(TerraformBrushHandle.Mode mode)
        {
            if (_activeHandle != null)
            {
                _activeHandle.Configure(mode, _activeHandle.Radius, _activeHandle.Strength, _activeHandle.ApplyWhileDragging);
            }
        }

        void SpawnPrimitiveAtCursor(SdfPrimitiveType type)
        {
            if (!TryRaycast(_terrainMask, out var hit)) return;

            var primitive = _primitivesManager.AddPrimitive(type, hit.point);

            if (_handleController != null)
            {
                _handleController.SelectPrimitive(primitive);
            }

            var command = new AddPrimitiveCommand(_primitivesManager, primitive);
            _commandStack?.Execute(command);
        }

        void OnPrimitivesChanged()
        {
            if (_visualizer is ITerraformable terraformable)
            {
                terraformable.OnPrimitivesChanged();
            }
        }

        void CacheHandles()
        {
            _handles.Clear();
            _handles.AddRange(FindObjectsByType<TerraformBrushHandle>(FindObjectsSortMode.None));
        }

        void CreateDefaultHandles()
        {
            CreateHandle("PushBrush", TerraformBrushHandle.Mode.Push, Color.cyan, transform.position);
            CreateHandle("PullBrush", TerraformBrushHandle.Mode.Pull, Color.magenta, transform.position + Vector3.right);
            CreateHandle("SmoothBrush", TerraformBrushHandle.Mode.Smooth, Color.yellow, transform.position + Vector3.right * 2);
            CreateHandle("FlattenBrush", TerraformBrushHandle.Mode.Flatten, Color.green, transform.position + Vector3.right * 3);
        }

        TerraformBrushHandle CreateHandle(string name, TerraformBrushHandle.Mode mode, Color color, Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = position;
            go.transform.SetParent(transform, true);

            if (_handleLayer >= 0)
                go.layer = _handleLayer;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var material = new Material(Shader.Find("Standard"));
                material.color = color;
                renderer.material = material;
            }

            var handle = go.AddComponent<TerraformBrushHandle>();
            handle.Configure(mode, _defaultRadius, _defaultStrength, _applyWhileDragging);

            _handles.Add(handle);
            return handle;
        }

        void BeginDrag()
        {
            if (!TryRaycast(_handleMask, out var hit)) return;

            var handle = hit.collider.GetComponentInParent<TerraformBrushHandle>();
            if (handle != null)
                _activeHandle = handle;
        }

        void EndDrag()
        {
            _activeHandle = null;
        }

        void DragActiveHandle()
        {
            if (!TryRaycast(_terrainMask, out var hit)) return;

            bool handleSharesTerrain = _visualizer != null &&
                                       (_activeHandle.transform == _visualizer.transform ||
                                        _activeHandle.transform.IsChildOf(_visualizer.transform) ||
                                        _visualizer.transform.IsChildOf(_activeHandle.transform));

            if (!handleSharesTerrain)
            {
                _activeHandle.transform.position = hit.point;
            }

            if (_activeHandle.ApplyWhileDragging)
            {
                var brushParams = _activeHandle.GetBrushParameters(hit.point);
                brushParams.Strength *= Time.deltaTime;

                if (_visualizer is ITerraformable terraformable)
                {
                    terraformable.ApplyBrush(brushParams);
                }
                else
                {
                    _visualizer.ApplyBrush(hit.point, _activeHandle.Radius, _activeHandle.SignedStrength * Time.deltaTime);
                }
            }
        }

        bool TryRaycast(LayerMask mask, out RaycastHit hit)
        {
            var ray = _camera.ScreenPointToRay(GetMousePosition());
            return Physics.Raycast(ray, out hit, _maxRayDistance, mask, QueryTriggerInteraction.Ignore);
        }

        void EnsureTerrainCollider()
        {
            if (_visualizer == null) return;

            var collider = _visualizer.GetComponent<MeshCollider>();
            if (collider == null)
                _visualizer.gameObject.AddComponent<MeshCollider>();
        }

        #region Input Helpers

        static bool GetMouseButtonDown()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        static bool GetMouseButtonUp()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonUp(0);
#else
            return false;
#endif
        }

        static bool GetMouseButton()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(0);
#else
            return false;
#endif
        }

        static Vector2 GetMousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector2.zero;
#endif
        }

        static bool GetKeyDown(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current[ConvertKeyCode(key)].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }

        static bool GetKey(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current[ConvertKeyCode(key)].isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(key);
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static Key ConvertKeyCode(KeyCode keyCode)
        {
            return keyCode switch
            {
                KeyCode.Tab => Key.Tab,
                KeyCode.LeftControl => Key.LeftCtrl,
                KeyCode.RightControl => Key.RightCtrl,
                KeyCode.LeftShift => Key.LeftShift,
                KeyCode.RightShift => Key.RightShift,
                KeyCode.Z => Key.Z,
                KeyCode.Y => Key.Y,
                KeyCode.Alpha1 => Key.Digit1,
                KeyCode.Alpha2 => Key.Digit2,
                KeyCode.Alpha3 => Key.Digit3,
                KeyCode.Alpha4 => Key.Digit4,
                _ => Key.None
            };
        }
#endif

        #endregion
    }
}
