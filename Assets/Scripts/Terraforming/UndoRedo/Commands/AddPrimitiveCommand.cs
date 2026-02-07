namespace MarchingCubes.Terraforming
{
    public class AddPrimitiveCommand : ITerraformCommand
    {
        private readonly PrimitivesManager _manager;
        private readonly SdfPrimitive _primitive;
        private bool _isExecuted;

        public string Description => $"Add {_primitive.PrimitiveType}";

        public AddPrimitiveCommand(PrimitivesManager manager, SdfPrimitive primitive)
        {
            _manager = manager;
            _primitive = primitive;
            _isExecuted = true;
        }

        public void Execute()
        {
            if (!_isExecuted)
            {
                _manager.AddPrimitive(_primitive);
                _isExecuted = true;
            }
        }

        public void Undo()
        {
            if (_isExecuted)
            {
                _manager.RemovePrimitive(_primitive.Id);
                _isExecuted = false;
            }
        }
    }
}
