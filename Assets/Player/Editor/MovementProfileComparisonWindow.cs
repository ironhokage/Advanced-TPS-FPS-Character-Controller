using UnityEditor;
using UnityEngine;

namespace Player.Editor
{
    /// <summary>Side-by-side comparison of two serialized movement settings assets.</summary>
    public sealed class MovementProfileComparisonWindow : EditorWindow
    {
        private Object _baseline;
        private Object _candidate;
        private Vector2 _scroll;

        [MenuItem("Tools/Character Controller/Compare Movement Profiles")]
        private static void Open()
        {
            GetWindow<MovementProfileComparisonWindow>("Movement Profile Comparison");
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Compare two movement ScriptableObject assets. Edit the candidate values here, then save the asset when the profile is ready.",
                MessageType.Info);

            _baseline = EditorGUILayout.ObjectField("Baseline", _baseline, typeof(ScriptableObject), false);
            _candidate = EditorGUILayout.ObjectField("Candidate", _candidate, typeof(ScriptableObject), false);

            if (_baseline == null || _candidate == null || _baseline == _candidate)
                return;

            var baseline = new SerializedObject(_baseline);
            var candidate = new SerializedObject(_candidate);
            baseline.Update();
            candidate.Update();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var property = baseline.GetIterator();
            var enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.propertyPath == "m_Script")
                    continue;

                if (property.propertyType == SerializedPropertyType.Generic)
                {
                    enterChildren = true;
                    continue;
                }

                var candidateProperty = candidate.FindProperty(property.propertyPath);
                if (candidateProperty == null || candidateProperty.propertyType != property.propertyType)
                    continue;

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(property.displayName, GUILayout.Width(position.width * 0.3f));
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.PropertyField(property, GUIContent.none, GUILayout.Width(position.width * 0.3f));
                EditorGUILayout.PropertyField(candidateProperty, GUIContent.none);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
            candidate.ApplyModifiedProperties();
        }
    }
}