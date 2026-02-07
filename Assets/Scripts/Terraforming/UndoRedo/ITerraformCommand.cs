namespace MarchingCubes.Terraforming
{
    public interface ITerraformCommand
    {
        void Execute();
        void Undo();
        string Description { get; }
    }
}
