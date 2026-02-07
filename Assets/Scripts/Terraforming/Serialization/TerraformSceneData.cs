using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarchingCubes.Terraforming
{
    [CreateAssetMenu(fileName = "TerraformScene", menuName = "Terraforming/Scene Data")]
    public class TerraformSceneData : ScriptableObject
    {
        [Serializable]
        public class SerializedPrimitive
        {
            public string Id;
            public SdfPrimitiveType Type;
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public SdfOperation Operation;
            public float BlendRadius;
            public Vector4 Params;
        }

        public List<SerializedPrimitive> Primitives = new List<SerializedPrimitive>();
        public byte[] CompressedVoxelOffsets;
        public Vector3Int Dimensions;
        public float GridScale;
        public int Version = 1;

        public static SerializedPrimitive SerializePrimitive(SdfPrimitive primitive)
        {
            var serialized = new SerializedPrimitive
            {
                Id = primitive.Id,
                Type = primitive.PrimitiveType,
                Position = primitive.Position,
                Rotation = primitive.Rotation,
                Scale = primitive.Scale,
                Operation = primitive.Operation,
                BlendRadius = primitive.BlendRadius,
                Params = primitive.GetParams()
            };

            return serialized;
        }

        public static SdfPrimitive DeserializePrimitive(SerializedPrimitive serialized)
        {
            SdfPrimitive primitive = serialized.Type switch
            {
                SdfPrimitiveType.Sphere => new SdfSphere { Radius = serialized.Params.x },
                SdfPrimitiveType.Box => new SdfBox { Size = new Vector3(serialized.Params.x * 2, serialized.Params.y * 2, serialized.Params.z * 2) },
                SdfPrimitiveType.Capsule => new SdfCapsule { Radius = serialized.Params.x, Height = serialized.Params.y * 2 + serialized.Params.x * 2 },
                SdfPrimitiveType.Cylinder => new SdfCylinder { Radius = serialized.Params.x, Height = serialized.Params.y * 2 },
                _ => new SdfSphere { Radius = 1f }
            };

            primitive.Id = serialized.Id;
            primitive.Position = serialized.Position;
            primitive.Rotation = serialized.Rotation;
            primitive.Scale = serialized.Scale;
            primitive.Operation = serialized.Operation;
            primitive.BlendRadius = serialized.BlendRadius;

            return primitive;
        }
    }
}
