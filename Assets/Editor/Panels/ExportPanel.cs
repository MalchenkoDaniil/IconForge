using System;
using IconForge.Data;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class ExportPanel
    {
        private const string SceneFolderField = "_sceneFolder";
        private const string ImageFolderField = "_imageFolder";
        private const string SceneTemplateField = "_sceneTemplate";
        private const string ImageTemplateField = "_imageTemplate";
        private const string CollisionField = "_collisionPolicy";
        private const string SpriteField = "_importAsSprite";
        private const float ExportButtonHeight = 34f;

        private readonly OutputPathResolver _pathResolver;

        public event Action ExportRequested;

        public ExportPanel(OutputPathResolver pathResolver)
        {
            _pathResolver = pathResolver;
        }

        public void Draw(SerializedProperty export, IconSourceType sourceType, bool isSourceValid)
        {
            var isScene = sourceType == IconSourceType.SceneObjects;
            var folder = export.FindPropertyRelative(isScene ? SceneFolderField : ImageFolderField);
            var template = export.FindPropertyRelative(isScene ? SceneTemplateField : ImageTemplateField);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Export", EditorStyles.boldLabel);

            EditorLayoutUtility.FolderField(folder, "Folder", _pathResolver);
            EditorGUILayout.PropertyField(template, new GUIContent("File Name", "Tokens: {name}, {index}"));
            EditorGUILayout.PropertyField(export.FindPropertyRelative(CollisionField), new GUIContent("On Name Collision"));
            EditorGUILayout.PropertyField(export.FindPropertyRelative(SpriteField), new GUIContent("Import As Sprite"));

            EditorGUILayout.EndVertical();

            var canExport = isSourceValid && !string.IsNullOrWhiteSpace(folder.stringValue);

            using (new EditorGUI.DisabledScope(!canExport))
            {
                var label = isScene ? "Render Icons" : "Save Enhanced Images";

                if (GUILayout.Button(label, GUILayout.Height(ExportButtonHeight)))
                {
                    ExportRequested?.Invoke();
                }
            }
        }
    }
}
