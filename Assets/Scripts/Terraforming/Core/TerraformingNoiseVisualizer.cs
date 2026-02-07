using UnityEngine;

namespace MarchingCubes
{
    /// <summary>
    /// Base class for terrain visualization and brush application.
    /// </summary>
    public abstract class TerraformingNoiseVisualizer : MonoBehaviour
    {
        /// <summary>
        /// Apply a brush stroke to the terrain.
        /// </summary>
        public abstract void ApplyBrush(Vector3 position, float radius, float strength);

        public virtual void Initialize()
        {
        }

        public virtual void ResetTerrain()
        {
        }

        public virtual bool IsValid()
        {
            return true;
        }

        protected virtual void OnEnable()
        {
            if (!IsValid())
            {
                Debug.LogError($"TerraformingNoiseVisualizer '{name}' is not properly configured!", this);
            }
        }
    }
}
