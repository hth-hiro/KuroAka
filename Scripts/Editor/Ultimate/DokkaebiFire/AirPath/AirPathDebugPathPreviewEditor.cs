using UnityEditor;
using UnityEngine;

namespace KuroAka.Editor
{
    [CustomEditor(typeof(AirPathDebugPathPreview))]
    public sealed class AirPathDebugPathPreviewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GUILayout.Space(8f);
            if (GUILayout.Button("Refresh Path Preview"))
            {
                AirPathDebugPathPreview preview = (AirPathDebugPathPreview)target;
                preview.RefreshPath();
            }

            if (GUILayout.Button("Clear Endpoint Trails"))
            {
                AirPathDebugPathPreview preview = (AirPathDebugPathPreview)target;
                preview.ClearEndpointTrails();
            }
        }
    }
}
