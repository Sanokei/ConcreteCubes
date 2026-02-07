using System.Runtime.InteropServices;
using UnityEngine;

namespace MarchingCubes.Terraforming
{
    [StructLayout(LayoutKind.Sequential)]
    public struct PrimitiveGpuData
    {
        public Matrix4x4 InverseTransform;
        public Vector4 Params;
        public int Type;
        public int Operation;
        public float BlendRadius;
        public float Padding;

        public static int Stride => sizeof(float) * 16 + sizeof(float) * 4 + sizeof(int) * 2 + sizeof(float) * 2;
    }
}
