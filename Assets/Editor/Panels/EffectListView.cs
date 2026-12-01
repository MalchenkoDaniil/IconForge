using System;
using IconForge.Effects;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class EffectListView
    {
        private const string EnabledFieldName = "_enabled";
        private const string EffectSuffix = "Effect";
        private const float ElementPadding = 6f;
        private const float ToggleWidth = 20f;

        private ReorderableList _list;
        private SerializedProperty _property;

        public event Action Changed;

        public void Bind(SerializedProperty effects)
        {
            _property = effects;

            _list = new ReorderableList(effects.serializedObject, effects, true, true, true, true)
            {
                drawHeaderCallback = DrawHeader,
                drawElementCallback = DrawElement,
                elementHeightCallback = GetElementHeight,
                onAddDropdownCallback = ShowAddMenu,
                onChangedCallback = list => Changed?.Invoke()
            };
        }

        public void Draw()
        {
            _list?.DoLayoutList();
        }

        private void DrawHeader(Rect rect)
        {
            EditorGUI.LabelField(rect, $"Effects ({_property.arraySize})", EditorStyles.boldLabel);
        }

        private void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            var element = _property.GetArrayElementAtIndex(index);

            if (element.managedReferenceValue == null)
            {
                return;
            }

            var line = EditorGUIUtility.singleLineHeight;
            var spacing = EditorGUIUtility.standardVerticalSpacing;
            var enabled = element.FindPropertyRelative(EnabledFieldName);
            var y = rect.y + ElementPadding * 0.5f;

            enabled.boolValue = EditorGUI.Toggle(new Rect(rect.x, y, ToggleWidth, line), enabled.boolValue);
            EditorGUI.LabelField(new Rect(rect.x + ToggleWidth, y, rect.width - ToggleWidth, line), GetDisplayName(element.managedReferenceValue.GetType()), EditorStyles.boldLabel);

            y += line + spacing;

            using (new EditorGUI.DisabledScope(!enabled.boolValue))
            {
                element.ForEachChild(child =>
                {
                    var height = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(rect.x, y, rect.width, height), child, true);
                    y += height + spacing;
                }, EnabledFieldName);
            }
        }

        private float GetElementHeight(int index)
        {
            var element = _property.GetArrayElementAtIndex(index);
            var spacing = EditorGUIUtility.standardVerticalSpacing;
            var height = EditorGUIUtility.singleLineHeight + spacing + ElementPadding;

            if (element.managedReferenceValue == null)
            {
                return height;
            }

            element.ForEachChild(child => height += EditorGUI.GetPropertyHeight(child, true) + spacing, EnabledFieldName);
            return height;
        }

        private void ShowAddMenu(Rect buttonRect, ReorderableList list)
        {
            var menu = new GenericMenu();

            foreach (var type in TypeCache.GetTypesDerivedFrom<ImageEffect>())
            {
                if (type.IsAbstract)
                {
                    continue;
                }

                var effectType = type;
                menu.AddItem(new GUIContent(GetDisplayName(effectType)), false, () => AddEffect(effectType));
            }

            menu.DropDown(buttonRect);
        }

        private void AddEffect(Type effectType)
        {
            var index = _property.arraySize;

            _property.arraySize++;
            _property.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(effectType);
            _property.serializedObject.ApplyModifiedProperties();

            Changed?.Invoke();
        }

        private static string GetDisplayName(Type type)
        {
            var name = type.Name.EndsWith(EffectSuffix) ? type.Name.Substring(0, type.Name.Length - EffectSuffix.Length) : type.Name;
            return ObjectNames.NicifyVariableName(name);
        }
    }
}
