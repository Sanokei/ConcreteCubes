using System;
using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public enum SdfOperation
    {
        Union = 0,
        Subtract = 1,
        Intersect = 2
    }

    public enum SdfPrimitiveType
    {
        Sphere = 0,
        Box = 1,
        Capsule = 2,
        Cylinder = 3
    }

    [Serializable]
    public abstract class SdfPrimitive
    {
        public string Id = Guid.NewGuid().ToString();
        public Vector3 Position = Vector3.zero;
        public Quaternion Rotation = Quaternion.identity;
        public Vector3 Scale = Vector3.one;
        public SdfOperation Operation = SdfOperation.Union;
        [Range(0f, 2f)]
        public float BlendRadius = 0f;

        public abstract SdfPrimitiveType PrimitiveType { get; }

        public abstract Vector4 GetParams();

        public Matrix4x4 GetInverseTransform()
        {
            return Matrix4x4.TRS(Position, Rotation, Vector3.one).inverse;
        }

        public PrimitiveGpuData ToGpuData()
        {
            return new PrimitiveGpuData
            {
                InverseTransform = GetInverseTransform(),
                Params = GetParams(),
                Type = (int)PrimitiveType,
                Operation = (int)Operation,
                BlendRadius = BlendRadius,
                Padding = 0f
            };
        }

        public abstract SdfPrimitive Clone();

        public void CopyFrom(SdfPrimitive other)
        {
            Position = other.Position;
            Rotation = other.Rotation;
            Scale = other.Scale;
            Operation = other.Operation;
            BlendRadius = other.BlendRadius;
        }
    }

    [Serializable]
    public class SdfSphere : SdfPrimitive
    {
        public float Radius = 1f;

        public override SdfPrimitiveType PrimitiveType => SdfPrimitiveType.Sphere;

        public override Vector4 GetParams()
        {
            return new Vector4(Radius * Scale.x, 0, 0, 0);
        }

        public override SdfPrimitive Clone()
        {
            return new SdfSphere
            {
                Id = Guid.NewGuid().ToString(),
                Position = Position,
                Rotation = Rotation,
                Scale = Scale,
                Operation = Operation,
                BlendRadius = BlendRadius,
                Radius = Radius
            };
        }
    }

    [Serializable]
    public class SdfBox : SdfPrimitive
    {
        public Vector3 Size = Vector3.one;

        public override SdfPrimitiveType PrimitiveType => SdfPrimitiveType.Box;

        public override Vector4 GetParams()
        {
            Vector3 halfSize = Vector3.Scale(Size, Scale) * 0.5f;
            return new Vector4(halfSize.x, halfSize.y, halfSize.z, 0);
        }

        public override SdfPrimitive Clone()
        {
            return new SdfBox
            {
                Id = Guid.NewGuid().ToString(),
                Position = Position,
                Rotation = Rotation,
                Scale = Scale,
                Operation = Operation,
                BlendRadius = BlendRadius,
                Size = Size
            };
        }
    }

    [Serializable]
    public class SdfCapsule : SdfPrimitive
    {
        public float Radius = 0.5f;
        public float Height = 2f;

        public override SdfPrimitiveType PrimitiveType => SdfPrimitiveType.Capsule;

        public override Vector4 GetParams()
        {
            float scaledRadius = Radius * Mathf.Max(Scale.x, Scale.z);
            float scaledHalfHeight = (Height * Scale.y - scaledRadius * 2f) * 0.5f;
            return new Vector4(scaledRadius, Mathf.Max(0, scaledHalfHeight), 0, 0);
        }

        public override SdfPrimitive Clone()
        {
            return new SdfCapsule
            {
                Id = Guid.NewGuid().ToString(),
                Position = Position,
                Rotation = Rotation,
                Scale = Scale,
                Operation = Operation,
                BlendRadius = BlendRadius,
                Radius = Radius,
                Height = Height
            };
        }
    }

    [Serializable]
    public class SdfCylinder : SdfPrimitive
    {
        public float Radius = 0.5f;
        public float Height = 2f;

        public override SdfPrimitiveType PrimitiveType => SdfPrimitiveType.Cylinder;

        public override Vector4 GetParams()
        {
            float scaledRadius = Radius * Mathf.Max(Scale.x, Scale.z);
            float scaledHalfHeight = Height * Scale.y * 0.5f;
            return new Vector4(scaledRadius, scaledHalfHeight, 0, 0);
        }

        public override SdfPrimitive Clone()
        {
            return new SdfCylinder
            {
                Id = Guid.NewGuid().ToString(),
                Position = Position,
                Rotation = Rotation,
                Scale = Scale,
                Operation = Operation,
                BlendRadius = BlendRadius,
                Radius = Radius,
                Height = Height
            };
        }
    }
}
