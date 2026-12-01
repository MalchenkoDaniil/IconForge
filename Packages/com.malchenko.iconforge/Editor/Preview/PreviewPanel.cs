using System;
using IconForge.Sources;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class PreviewPanel : IDisposable
    {
        private const string FrameIconName = "Frame";
        private const string CrosshairIconName = "Crosshair";
        private const string HorizontalIconName = "HAxis";
        private const string VerticalIconName = "VAxis";
        private const float CanvasPadding = 8f;
        private const float CrosshairArm = 10f;
        private const float LineThickness = 1.5f;
        private const float NavigationButtonWidth = 28f;
        private const float GuideButtonWidth = 30f;
        private const float GuideIconSize = 16f;

        private static readonly Color CanvasColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        private static readonly Color AxisColor = new Color(0.35f, 0.75f, 1f, 0.45f);
        private static readonly Color CrosshairColor = new Color(1f, 0.85f, 0.25f, 0.85f);
        private static readonly Color BorderColor = new Color(0.25f, 0.85f, 0.55f, 0.9f);

        private readonly EditorIconProvider _icons;
        private readonly CheckerboardPainter _checkerboard = new CheckerboardPainter();

        private bool _showOriginal;
        private bool _showBorder = true;
        private bool _showCenter = true;
        private bool _showHorizontalAxis = true;
        private bool _showVerticalAxis = true;

        public int Index { get; set; }

        public event Action IndexChanged;
        public event Action RefreshRequested;

        public PreviewPanel(EditorIconProvider icons)
        {
            _icons = icons;
        }

        public void Draw(IIconSource source, PreviewController preview, string outputLabel)
        {
            if (!source.TryValidate(out var error))
            {
                EditorGUILayout.HelpBox(error, MessageType.Info);
                return;
            }

            Index = Mathf.Clamp(Index, 0, source.Count - 1);

            DrawToolbar(source);

            var area = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            DrawCanvas(area, _showOriginal ? preview.Original : preview.Processed);

            EditorGUILayout.LabelField(outputLabel, EditorStyles.miniLabel);
        }

        public void Navigate(int step, int count)
        {
            if (count <= 0)
            {
                return;
            }

            Index = (Index + step % count + count) % count;
            IndexChanged?.Invoke();
        }

        public void Dispose()
        {
            _checkerboard.Dispose();
        }

        private void DrawToolbar(IIconSource source)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("<", EditorStyles.toolbarButton, GUILayout.Width(NavigationButtonWidth)))
            {
                Navigate(-1, source.Count);
            }

            GUILayout.Label($"{Index + 1} / {source.Count}   {source.GetDisplayName(Index)}", EditorStyles.miniLabel);

            if (GUILayout.Button(">", EditorStyles.toolbarButton, GUILayout.Width(NavigationButtonWidth)))
            {
                Navigate(1, source.Count);
            }

            GUILayout.FlexibleSpace();

            _showOriginal = GUILayout.Toggle(_showOriginal, "Original", EditorStyles.toolbarButton);

            DrawGuideToggles();

            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton))
            {
                RefreshRequested?.Invoke();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawGuideToggles()
        {
            var previousIconSize = EditorGUIUtility.GetIconSize();
            EditorGUIUtility.SetIconSize(new Vector2(GuideIconSize, GuideIconSize));

            _showBorder = DrawGuideToggle(_showBorder, FrameIconName, "B", "Border");
            _showCenter = DrawGuideToggle(_showCenter, CrosshairIconName, "C", "Center cross");
            _showHorizontalAxis = DrawGuideToggle(_showHorizontalAxis, HorizontalIconName, "H", "Horizontal axis");
            _showVerticalAxis = DrawGuideToggle(_showVerticalAxis, VerticalIconName, "V", "Vertical axis");

            EditorGUIUtility.SetIconSize(previousIconSize);
        }

        private bool DrawGuideToggle(bool value, string iconName, string fallbackLabel, string tooltip)
        {
            var icon = _icons.Get(iconName);
            var content = icon != null ? new GUIContent(icon, tooltip) : new GUIContent(fallbackLabel, tooltip);
            return GUILayout.Toggle(value, content, EditorStyles.toolbarButton, GUILayout.Width(GuideButtonWidth));
        }

        private void DrawCanvas(Rect area, Texture2D texture)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            EditorGUI.DrawRect(area, CanvasColor);

            if (texture == null)
            {
                return;
            }

            var inner = new Rect(
                area.x + CanvasPadding,
                area.y + CanvasPadding,
                Mathf.Max(1f, area.width - CanvasPadding * 2f),
                Mathf.Max(1f, area.height - CanvasPadding * 2f));

            var fitted = FitRect(inner, (float)texture.width / texture.height);

            _checkerboard.Draw(fitted);
            GUI.DrawTexture(fitted, texture, ScaleMode.StretchToFill, true);
            DrawGuides(fitted);
        }

        private void DrawGuides(Rect rect)
        {
            var centerX = rect.center.x;
            var centerY = rect.center.y;

            if (_showVerticalAxis)
            {
                EditorGUI.DrawRect(new Rect(centerX, rect.y, 1f, rect.height), AxisColor);
            }

            if (_showHorizontalAxis)
            {
                EditorGUI.DrawRect(new Rect(rect.x, centerY, rect.width, 1f), AxisColor);
            }

            if (_showCenter)
            {
                EditorGUI.DrawRect(new Rect(centerX - CrosshairArm, centerY, CrosshairArm * 2f + 1f, LineThickness), CrosshairColor);
                EditorGUI.DrawRect(new Rect(centerX, centerY - CrosshairArm, LineThickness, CrosshairArm * 2f + 1f), CrosshairColor);
            }

            if (_showBorder)
            {
                EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, LineThickness), BorderColor);
                EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - LineThickness, rect.width, LineThickness), BorderColor);
                EditorGUI.DrawRect(new Rect(rect.x, rect.y, LineThickness, rect.height), BorderColor);
                EditorGUI.DrawRect(new Rect(rect.xMax - LineThickness, rect.y, LineThickness, rect.height), BorderColor);
            }
        }

        private static Rect FitRect(Rect container, float aspect)
        {
            if (aspect <= 0f)
            {
                return container;
            }

            var containerAspect = container.width / container.height;

            if (containerAspect > aspect)
            {
                var width = container.height * aspect;
                return new Rect(container.x + (container.width - width) * 0.5f, container.y, width, container.height);
            }

            var height = container.width / aspect;
            return new Rect(container.x, container.y + (container.height - height) * 0.5f, container.width, height);
        }
    }
}
