using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MarchingCubes.Terraforming
{
    public enum HandleMode
    {
        None,
        Move,
        Rotate,
        Scale
    }

    public enum HandleAxis
    {
        None,
        X,
        Y,
        Z,
        All
    }

    public class PrimitiveHandleController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera _camera;
        [SerializeField] private PrimitivesManager _primitivesManager;

        [Header("Settings")]
        [SerializeField] private float _handleSize = 0.5f;
        [SerializeField] private float _rotationSensitivity = 1f;
        [SerializeField] private float _scaleSensitivity = 0.01f;
        [SerializeField] private bool _snapToGrid = false;
        [SerializeField] private float _gridSize = 0.5f;

        [Header("Colors")]
        [SerializeField] private Color _xAxisColor = Color.red;
        [SerializeField] private Color _yAxisColor = Color.green;
        [SerializeField] private Color _zAxisColor = Color.blue;
        [SerializeField] private Color _selectedColor = Color.yellow;

        private SdfPrimitive _selectedPrimitive;
        private HandleMode _currentMode = HandleMode.Move;
        private HandleAxis _constrainedAxis = HandleAxis.None;

        private Vector3 _dragStartPosition;
        private Vector3 _dragStartPrimitivePosition;
        private Quaternion _dragStartRotation;
        private Vector3 _dragStartScale;
        private bool _isDragging;

        public event Action<SdfPrimitive> OnPrimitiveSelected;
        public event Action<SdfPrimitive> OnPrimitiveTransformed;

        public SdfPrimitive SelectedPrimitive => _selectedPrimitive;
        public HandleMode CurrentMode => _currentMode;

        private void Start()
        {
            if (_camera == null) _camera = Camera.main;
            if (_primitivesManager == null) _primitivesManager = FindAnyObjectByType<PrimitivesManager>();
        }

        private void Update()
        {
            HandleInput();
            HandleDragging();
        }

        private void HandleInput()
        {
            // Mode switching with G, R, S keys
            if (GetKeyDown(KeyCode.G))
            {
                _currentMode = HandleMode.Move;
                _constrainedAxis = HandleAxis.None;
            }
            else if (GetKeyDown(KeyCode.R))
            {
                _currentMode = HandleMode.Rotate;
                _constrainedAxis = HandleAxis.None;
            }
            else if (GetKeyDown(KeyCode.S))
            {
                _currentMode = HandleMode.Scale;
                _constrainedAxis = HandleAxis.None;
            }

            // Axis constraints
            if (GetKeyDown(KeyCode.X))
            {
                _constrainedAxis = _constrainedAxis == HandleAxis.X ? HandleAxis.None : HandleAxis.X;
            }
            else if (GetKeyDown(KeyCode.Y))
            {
                _constrainedAxis = _constrainedAxis == HandleAxis.Y ? HandleAxis.None : HandleAxis.Y;
            }
            else if (GetKeyDown(KeyCode.Z))
            {
                _constrainedAxis = _constrainedAxis == HandleAxis.Z ? HandleAxis.None : HandleAxis.Z;
            }

            // Selection and dragging
            if (GetMouseButtonDown(0))
            {
                if (_selectedPrimitive != null && _currentMode != HandleMode.None)
                {
                    BeginDrag();
                }
                else
                {
                    TrySelectPrimitive();
                }
            }

            if (GetMouseButtonUp(0))
            {
                EndDrag();
            }

            // Delete selected primitive
            if (GetKeyDown(KeyCode.Delete) || GetKeyDown(KeyCode.Backspace))
            {
                DeleteSelectedPrimitive();
            }

            // Escape to deselect
            if (GetKeyDown(KeyCode.Escape))
            {
                DeselectPrimitive();
            }
        }

        private void HandleDragging()
        {
            if (!_isDragging || _selectedPrimitive == null) return;

            Ray ray = _camera.ScreenPointToRay(GetMousePosition());
            Plane dragPlane = GetDragPlane();

            if (dragPlane.Raycast(ray, out float distance))
            {
                Vector3 hitPoint = ray.GetPoint(distance);

                switch (_currentMode)
                {
                    case HandleMode.Move:
                        HandleMove(hitPoint);
                        break;
                    case HandleMode.Rotate:
                        HandleRotate(hitPoint);
                        break;
                    case HandleMode.Scale:
                        HandleScale(hitPoint);
                        break;
                }

                _primitivesManager.MarkDirty();
            }
        }

        private void HandleMove(Vector3 hitPoint)
        {
            Vector3 delta = hitPoint - _dragStartPosition;
            delta = ApplyAxisConstraint(delta);

            Vector3 newPosition = _dragStartPrimitivePosition + delta;

            if (_snapToGrid)
            {
                newPosition = SnapToGrid(newPosition);
            }

            _selectedPrimitive.Position = newPosition;
            OnPrimitiveTransformed?.Invoke(_selectedPrimitive);
        }

        private void HandleRotate(Vector3 hitPoint)
        {
            Vector3 delta = hitPoint - _dragStartPosition;
            float angle = delta.magnitude * _rotationSensitivity * 100f;

            Vector3 axis = _constrainedAxis switch
            {
                HandleAxis.X => Vector3.right,
                HandleAxis.Y => Vector3.up,
                HandleAxis.Z => Vector3.forward,
                _ => _camera.transform.forward
            };

            float sign = Vector3.Dot(Vector3.Cross(_dragStartPosition - _selectedPrimitive.Position, delta), axis) > 0 ? 1 : -1;
            _selectedPrimitive.Rotation = _dragStartRotation * Quaternion.AngleAxis(angle * sign, axis);
            OnPrimitiveTransformed?.Invoke(_selectedPrimitive);
        }

        private void HandleScale(Vector3 hitPoint)
        {
            Vector3 delta = hitPoint - _dragStartPosition;
            float scaleDelta = delta.magnitude * _scaleSensitivity;

            if (Vector3.Dot(delta, hitPoint - _selectedPrimitive.Position) < 0)
            {
                scaleDelta = -scaleDelta;
            }

            Vector3 scaleChange = Vector3.one * scaleDelta;

            if (_constrainedAxis != HandleAxis.None && _constrainedAxis != HandleAxis.All)
            {
                scaleChange = _constrainedAxis switch
                {
                    HandleAxis.X => new Vector3(scaleDelta, 0, 0),
                    HandleAxis.Y => new Vector3(0, scaleDelta, 0),
                    HandleAxis.Z => new Vector3(0, 0, scaleDelta),
                    _ => scaleChange
                };
            }

            Vector3 newScale = _dragStartScale + scaleChange;
            newScale = Vector3.Max(newScale, Vector3.one * 0.1f);

            _selectedPrimitive.Scale = newScale;
            OnPrimitiveTransformed?.Invoke(_selectedPrimitive);
        }

        private Plane GetDragPlane()
        {
            Vector3 normal = _constrainedAxis switch
            {
                HandleAxis.X => Vector3.right,
                HandleAxis.Y => Vector3.up,
                HandleAxis.Z => Vector3.forward,
                _ => -_camera.transform.forward
            };

            return new Plane(normal, _selectedPrimitive.Position);
        }

        private Vector3 ApplyAxisConstraint(Vector3 delta)
        {
            return _constrainedAxis switch
            {
                HandleAxis.X => new Vector3(delta.x, 0, 0),
                HandleAxis.Y => new Vector3(0, delta.y, 0),
                HandleAxis.Z => new Vector3(0, 0, delta.z),
                _ => delta
            };
        }

        private Vector3 SnapToGrid(Vector3 position)
        {
            return new Vector3(
                Mathf.Round(position.x / _gridSize) * _gridSize,
                Mathf.Round(position.y / _gridSize) * _gridSize,
                Mathf.Round(position.z / _gridSize) * _gridSize
            );
        }

        private void BeginDrag()
        {
            if (_selectedPrimitive == null) return;

            Ray ray = _camera.ScreenPointToRay(GetMousePosition());
            Plane dragPlane = GetDragPlane();

            if (dragPlane.Raycast(ray, out float distance))
            {
                _dragStartPosition = ray.GetPoint(distance);
                _dragStartPrimitivePosition = _selectedPrimitive.Position;
                _dragStartRotation = _selectedPrimitive.Rotation;
                _dragStartScale = _selectedPrimitive.Scale;
                _isDragging = true;
            }
        }

        private void EndDrag()
        {
            _isDragging = false;
        }

        private void TrySelectPrimitive()
        {
            if (_primitivesManager == null) return;

            Ray ray = _camera.ScreenPointToRay(GetMousePosition());
            SdfPrimitive closest = null;
            float closestDist = float.MaxValue;

            foreach (var primitive in _primitivesManager.Primitives)
            {
                float dist = GetDistanceToPrimitive(ray, primitive);
                if (dist < closestDist && dist < _handleSize * 2f)
                {
                    closestDist = dist;
                    closest = primitive;
                }
            }

            SelectPrimitive(closest);
        }

        private float GetDistanceToPrimitive(Ray ray, SdfPrimitive primitive)
        {
            Vector3 toCenter = primitive.Position - ray.origin;
            float projection = Vector3.Dot(toCenter, ray.direction);
            Vector3 closestPoint = ray.origin + ray.direction * Mathf.Max(0, projection);
            return Vector3.Distance(closestPoint, primitive.Position);
        }

        public void SelectPrimitive(SdfPrimitive primitive)
        {
            _selectedPrimitive = primitive;
            _currentMode = primitive != null ? HandleMode.Move : HandleMode.None;
            OnPrimitiveSelected?.Invoke(primitive);
        }

        public void DeselectPrimitive()
        {
            SelectPrimitive(null);
        }

        public void DeleteSelectedPrimitive()
        {
            if (_selectedPrimitive != null && _primitivesManager != null)
            {
                _primitivesManager.RemovePrimitive(_selectedPrimitive);
                DeselectPrimitive();
            }
        }

        public void SetMode(HandleMode mode)
        {
            _currentMode = mode;
        }

        private void OnDrawGizmos()
        {
            if (_selectedPrimitive == null) return;

            Vector3 position = _selectedPrimitive.Position;
            float size = _handleSize;

            switch (_currentMode)
            {
                case HandleMode.Move:
                    DrawMoveGizmos(position, size);
                    break;
                case HandleMode.Rotate:
                    DrawRotateGizmos(position, size);
                    break;
                case HandleMode.Scale:
                    DrawScaleGizmos(position, size);
                    break;
            }
        }

        private void DrawMoveGizmos(Vector3 position, float size)
        {
            Gizmos.color = _constrainedAxis == HandleAxis.X ? _selectedColor : _xAxisColor;
            Gizmos.DrawLine(position, position + Vector3.right * size);
            Gizmos.DrawSphere(position + Vector3.right * size, size * 0.1f);

            Gizmos.color = _constrainedAxis == HandleAxis.Y ? _selectedColor : _yAxisColor;
            Gizmos.DrawLine(position, position + Vector3.up * size);
            Gizmos.DrawSphere(position + Vector3.up * size, size * 0.1f);

            Gizmos.color = _constrainedAxis == HandleAxis.Z ? _selectedColor : _zAxisColor;
            Gizmos.DrawLine(position, position + Vector3.forward * size);
            Gizmos.DrawSphere(position + Vector3.forward * size, size * 0.1f);
        }

        private void DrawRotateGizmos(Vector3 position, float size)
        {
            int segments = 32;

            DrawCircle(position, Vector3.right, size, _constrainedAxis == HandleAxis.X ? _selectedColor : _xAxisColor, segments);
            DrawCircle(position, Vector3.up, size, _constrainedAxis == HandleAxis.Y ? _selectedColor : _yAxisColor, segments);
            DrawCircle(position, Vector3.forward, size, _constrainedAxis == HandleAxis.Z ? _selectedColor : _zAxisColor, segments);
        }

        private void DrawScaleGizmos(Vector3 position, float size)
        {
            float cubeSize = size * 0.15f;

            Gizmos.color = _constrainedAxis == HandleAxis.X ? _selectedColor : _xAxisColor;
            Gizmos.DrawLine(position, position + Vector3.right * size);
            Gizmos.DrawCube(position + Vector3.right * size, Vector3.one * cubeSize);

            Gizmos.color = _constrainedAxis == HandleAxis.Y ? _selectedColor : _yAxisColor;
            Gizmos.DrawLine(position, position + Vector3.up * size);
            Gizmos.DrawCube(position + Vector3.up * size, Vector3.one * cubeSize);

            Gizmos.color = _constrainedAxis == HandleAxis.Z ? _selectedColor : _zAxisColor;
            Gizmos.DrawLine(position, position + Vector3.forward * size);
            Gizmos.DrawCube(position + Vector3.forward * size, Vector3.one * cubeSize);
        }

        private void DrawCircle(Vector3 center, Vector3 axis, float radius, Color color, int segments)
        {
            Gizmos.color = color;
            Vector3 perpendicular = Vector3.Cross(axis, axis == Vector3.up ? Vector3.forward : Vector3.up).normalized;
            Vector3 perpendicular2 = Vector3.Cross(axis, perpendicular);

            for (int i = 0; i < segments; i++)
            {
                float angle1 = (i / (float)segments) * Mathf.PI * 2;
                float angle2 = ((i + 1) / (float)segments) * Mathf.PI * 2;

                Vector3 p1 = center + (perpendicular * Mathf.Cos(angle1) + perpendicular2 * Mathf.Sin(angle1)) * radius;
                Vector3 p2 = center + (perpendicular * Mathf.Cos(angle2) + perpendicular2 * Mathf.Sin(angle2)) * radius;

                Gizmos.DrawLine(p1, p2);
            }
        }

        #region Input Helpers

        private static bool GetKeyDown(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current[ConvertKeyCode(key)].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }

        private static bool GetMouseButtonDown(int button)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null) return false;
            return button == 0 ? Mouse.current.leftButton.wasPressedThisFrame :
                   button == 1 ? Mouse.current.rightButton.wasPressedThisFrame :
                   Mouse.current.middleButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(button);
#else
            return false;
#endif
        }

        private static bool GetMouseButtonUp(int button)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null) return false;
            return button == 0 ? Mouse.current.leftButton.wasReleasedThisFrame :
                   button == 1 ? Mouse.current.rightButton.wasReleasedThisFrame :
                   Mouse.current.middleButton.wasReleasedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonUp(button);
#else
            return false;
#endif
        }

        private static Vector2 GetMousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector2.zero;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static Key ConvertKeyCode(KeyCode keyCode)
        {
            return keyCode switch
            {
                KeyCode.G => Key.G,
                KeyCode.R => Key.R,
                KeyCode.S => Key.S,
                KeyCode.X => Key.X,
                KeyCode.Y => Key.Y,
                KeyCode.Z => Key.Z,
                KeyCode.Delete => Key.Delete,
                KeyCode.Backspace => Key.Backspace,
                KeyCode.Escape => Key.Escape,
                _ => Key.None
            };
        }
#endif

        #endregion
    }
}
