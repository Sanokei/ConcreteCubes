using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public class TransformPrimitiveCommand : ITerraformCommand
    {
        private readonly PrimitivesManager _manager;
        private readonly string _primitiveId;
        private readonly Vector3 _oldPosition;
        private readonly Quaternion _oldRotation;
        private readonly Vector3 _oldScale;
        private readonly Vector3 _newPosition;
        private readonly Quaternion _newRotation;
        private readonly Vector3 _newScale;

        public string Description => "Transform Primitive";

        public TransformPrimitiveCommand(
            PrimitivesManager manager,
            SdfPrimitive primitive,
            Vector3 oldPosition,
            Quaternion oldRotation,
            Vector3 oldScale)
        {
            _manager = manager;
            _primitiveId = primitive.Id;
            _oldPosition = oldPosition;
            _oldRotation = oldRotation;
            _oldScale = oldScale;
            _newPosition = primitive.Position;
            _newRotation = primitive.Rotation;
            _newScale = primitive.Scale;
        }

        public void Execute()
        {
            var primitive = _manager.GetPrimitive(_primitiveId);
            if (primitive != null)
            {
                primitive.Position = _newPosition;
                primitive.Rotation = _newRotation;
                primitive.Scale = _newScale;
                _manager.MarkDirty();
            }
        }

        public void Undo()
        {
            var primitive = _manager.GetPrimitive(_primitiveId);
            if (primitive != null)
            {
                primitive.Position = _oldPosition;
                primitive.Rotation = _oldRotation;
                primitive.Scale = _oldScale;
                _manager.MarkDirty();
            }
        }
    }
}
