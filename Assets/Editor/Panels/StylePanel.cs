using System;
using IconForge.Data;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class StylePanel
    {
        private const string CanvasField = "_canvas";
        private const string FramingField = "_framing";
        private const string GradeField = "_grade";
        private const string BackgroundField = "_background";
        private const string EffectsField = "_effects";
        private const string ModeField = "_mode";
        private const string ColorField = "_color";
        private const string SecondaryColorField = "_secondaryColor";
        private const string ResetLabel = "Reset";

        private readonly EffectListView _effectList = new EffectListView();

        private SerializedProperty _style;
        private Func<IconStyleSettings> _settingsAccessor;

        public event Action EffectsChanged;

        private IconStyleSettings Settings => _settingsAccessor();

        public StylePanel()
        {
            _effectList.Changed += () => EffectsChanged?.Invoke();
        }

        public void Bind(SerializedProperty style, Func<IconStyleSettings> settingsAccessor)
        {
            _style = style;
            _settingsAccessor = settingsAccessor;
            _effectList.Bind(style.FindPropertyRelative(EffectsField));
        }

        public void Draw(IconSourceType sourceType)
        {
            if (_style == null)
            {
                return;
            }

            if (sourceType == IconSourceType.SceneObjects)
            {
                DrawSection(CanvasField, "Canvas", () => Settings.Canvas.Reset());
                DrawSection(FramingField, "Framing", () => Settings.Framing.Reset());
            }

            DrawSection(GradeField, "Color Grade", () => Settings.Grade.Reset());
            DrawBackground();
            DrawEffects();
        }

        private void DrawSection(string fieldName, string title, Action reset)
        {
            var section = _style.FindPropertyRelative(fieldName);

            if (EditorLayoutUtility.BeginSection(section, title))
            {
                EditorLayoutUtility.DrawChildren(section);
                DrawResetButton(reset);
            }

            EditorLayoutUtility.EndSection();
        }

        private void DrawBackground()
        {
            var section = _style.FindPropertyRelative(BackgroundField);

            if (EditorLayoutUtility.BeginSection(section, "Background"))
            {
                var mode = section.FindPropertyRelative(ModeField);
                EditorGUILayout.PropertyField(mode);

                var backgroundMode = (BackgroundMode)mode.enumValueIndex;
                var colorLabel = backgroundMode == BackgroundMode.Gradient ? "Top Color" : "Color";

                if (backgroundMode != BackgroundMode.Transparent)
                {
                    EditorGUILayout.PropertyField(section.FindPropertyRelative(ColorField), new GUIContent(colorLabel));
                }

                if (backgroundMode == BackgroundMode.Gradient)
                {
                    EditorGUILayout.PropertyField(section.FindPropertyRelative(SecondaryColorField), new GUIContent("Bottom Color"));
                }

                DrawResetButton(() => Settings.Background.Reset());
            }

            EditorLayoutUtility.EndSection();
        }

        private void DrawEffects()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            _effectList.Draw();
            EditorGUILayout.EndVertical();
        }

        private void DrawResetButton(Action reset)
        {
            if (!GUILayout.Button(ResetLabel))
            {
                return;
            }

            _style.serializedObject.ApplyModifiedProperties();
            reset();
            _style.serializedObject.Update();
            GUI.changed = true;
        }
    }
}
