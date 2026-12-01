using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public static class EditorLayoutUtility
    {
        private const float BrowseButtonWidth = 60f;
        private const float OpenButtonWidth = 48f;

        public static bool BeginSection(SerializedProperty section, string title)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            section.isExpanded = EditorGUILayout.Foldout(section.isExpanded, title, true, EditorStyles.foldoutHeader);
            return section.isExpanded;
        }

        public static void EndSection()
        {
            EditorGUILayout.EndVertical();
        }

        public static void DrawChildren(SerializedProperty section)
        {
            section.ForEachChild(child => EditorGUILayout.PropertyField(child, true));
        }

        public static void FolderField(SerializedProperty property, string label, OutputPathResolver pathResolver)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(property, new GUIContent(label));

            if (GUILayout.Button("Browse", GUILayout.Width(BrowseButtonWidth)))
            {
                var selected = EditorUtility.OpenFolderPanel("Select Output Folder", Application.dataPath, string.Empty);

                if (!string.IsNullOrEmpty(selected))
                {
                    property.stringValue = pathResolver.ToProjectPath(selected);
                }
            }

            if (GUILayout.Button(new GUIContent("Open", "Reveal in file browser"), GUILayout.Width(OpenButtonWidth)))
            {
                EditorUtility.RevealInFinder(pathResolver.ResolveDirectory(property.stringValue));
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
