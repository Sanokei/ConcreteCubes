using UnityEditor;
using UnityEngine;

namespace MarchingCubes
{
    [InitializeOnLoad]
    static class SelectionGuard
    {
        static SelectionGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingEditMode &&
                state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.delayCall += ClearInvalidSelection;
        }

        static void ClearInvalidSelection()
        {
            var objects = Selection.objects;
            if (objects == null || objects.Length == 0) return;

            for (var i = 0; i < objects.Length; i++)
            {
                if (objects[i] == null)
                {
                    Selection.objects = System.Array.Empty<Object>();
                    break;
                }
            }
        }
    }
}
