using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace MarchingCubes.Terraforming
{
    public static class TerraformSerializer
    {
        public static TerraformSceneData SaveScene(TerraformingVisualizer visualizer, PrimitivesManager primitivesManager)
        {
            var sceneData = ScriptableObject.CreateInstance<TerraformSceneData>();

            sceneData.Dimensions = visualizer.Dimensions;
            sceneData.GridScale = visualizer.GridScale;

            if (primitivesManager != null)
            {
                sceneData.Primitives = new List<TerraformSceneData.SerializedPrimitive>();
                foreach (var primitive in primitivesManager.Primitives)
                {
                    sceneData.Primitives.Add(TerraformSceneData.SerializePrimitive(primitive));
                }
            }

            float[] offsets = visualizer.GetOffsetsData();
            if (offsets != null)
            {
                sceneData.CompressedVoxelOffsets = CompressFloatArray(offsets);
            }

            return sceneData;
        }

        public static void LoadScene(TerraformingVisualizer visualizer, PrimitivesManager primitivesManager, TerraformSceneData sceneData)
        {
            if (sceneData == null) return;

            if (primitivesManager != null)
            {
                var primitives = new List<SdfPrimitive>();
                foreach (var serialized in sceneData.Primitives)
                {
                    primitives.Add(TerraformSceneData.DeserializePrimitive(serialized));
                }
                primitivesManager.SetPrimitives(primitives);
            }

            if (sceneData.CompressedVoxelOffsets != null && sceneData.CompressedVoxelOffsets.Length > 0)
            {
                float[] offsets = DecompressFloatArray(sceneData.CompressedVoxelOffsets);
                visualizer.SetOffsetsData(offsets);
            }
        }

        public static string ToJson(TerraformSceneData sceneData)
        {
            return JsonUtility.ToJson(sceneData, true);
        }

        public static TerraformSceneData FromJson(string json)
        {
            var sceneData = ScriptableObject.CreateInstance<TerraformSceneData>();
            JsonUtility.FromJsonOverwrite(json, sceneData);
            return sceneData;
        }

        public static void SaveToFile(TerraformSceneData sceneData, string filePath)
        {
            string json = ToJson(sceneData);
            File.WriteAllText(filePath, json);
        }

        public static TerraformSceneData LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath)) return null;

            string json = File.ReadAllText(filePath);
            return FromJson(json);
        }

        private static byte[] CompressFloatArray(float[] data)
        {
            byte[] bytes = new byte[data.Length * sizeof(float)];
            Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);

            using var output = new MemoryStream();
            using (var compressor = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal))
            {
                compressor.Write(bytes, 0, bytes.Length);
            }
            return output.ToArray();
        }

        private static float[] DecompressFloatArray(byte[] compressedData)
        {
            using var input = new MemoryStream(compressedData);
            using var decompressor = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();

            decompressor.CopyTo(output);
            byte[] bytes = output.ToArray();

            float[] data = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, data, 0, bytes.Length);
            return data;
        }
    }
}
