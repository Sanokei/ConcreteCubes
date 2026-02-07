using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public enum BrushMode
    {
        Push,
        Pull,
        Smooth,
        Flatten
    }

    public enum FalloffType
    {
        Linear,
        Smooth,
        Quadratic,
        Constant
    }

    [System.Serializable]
    public struct BrushParameters
    {
        public Vector3 Position;
        public float Radius;
        public float Strength;
        public BrushMode Mode;
        public FalloffType Falloff;
        [Range(0.1f, 10f)]
        public float FalloffPower;
        public float FlattenHeight;

        public static BrushParameters Default => new BrushParameters
        {
            Position = Vector3.zero,
            Radius = 1f,
            Strength = 1f,
            Mode = BrushMode.Push,
            Falloff = FalloffType.Smooth,
            FalloffPower = 2f,
            FlattenHeight = 0f
        };

        public float SignedStrength => Mode == BrushMode.Pull ? -Strength : Strength;
    }
}
