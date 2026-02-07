namespace MarchingCubes.Terraforming
{
    public class RemovePrimitiveCommand : ITerraformCommand
    {
        private readonly PrimitivesManager _manager;
        private readonly SdfPrimitive _primitive;
        private bool _isRemoved;

        public string Description => $"Remove {_primitive.PrimitiveType}";

        public RemovePrimitiveCommand(PrimitivesManager manager, SdfPrimitive primitive)
        {
            _manager = manager;
            _primitive = primitive.Clone();
            _isRemoved = false;
        }

        public void Execute()
        {
            if (!_isRemoved)
            {
                _manager.RemovePrimitive(_primitive.Id);
                _isRemoved = true;
            }
        }

        public void Undo()
        {
            if (_isRemoved)
            {
                _manager.AddPrimitive(_primitive);
                _isRemoved = false;
            }
        }
    }
}
