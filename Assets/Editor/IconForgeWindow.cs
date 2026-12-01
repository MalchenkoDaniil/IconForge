using System.Collections.Generic;
using IconForge.Data;
using IconForge.Imaging;
using IconForge.Pipeline;
using IconForge.Rendering;
using IconForge.Sources;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public class IconForgeWindow : EditorWindow
    {
        private const string WindowTitle = "IconForge";
        private const string StyleField = "_style";
        private const string ExportField = "_export";
        private const string WindowIconName = "IconForge";
        private const string FallbackIconName = "Camera Icon";
        private const float MinLeftPanelWidth = 300f;
        private const float MinPreviewWidth = 240f;
        private const float SplitterWidth = 5f;
        private const float LabelWidthRatio = 0.42f;
        private const float MinLabelWidth = 100f;
        private const float MaxLabelWidth = 180f;
        private const float PresetFieldWidth = 160f;
        private const float SourceTabsWidth = 260f;

        private static readonly string[] SourceTabs = { "Scene Objects", "Image Files" };
        private static readonly Color SplitterColor = new Color(0f, 0f, 0f, 0.35f);

        [SerializeField] private IconSourceType _sourceType;
        [SerializeField] private GameObject _targetParent;
        [SerializeField] private Camera _renderCamera;
        [SerializeField] private List<string> _imagePaths = new List<string>();
        [SerializeField] private IconStyleSettings _style = new IconStyleSettings();
        [SerializeField] private ExportSettings _export = new ExportSettings();
        [SerializeField] private IconForgePreset _preset;
        [SerializeField] private int _previewIndex;
        [SerializeField] private float _leftPanelWidth = 360f;
        [SerializeField] private Vector2 _scroll;

        private SerializedObject _serialized;
        private EditorIconProvider _icons;
        private OutputPathResolver _pathResolver;
        private IIconRenderer _renderer;
        private IIconPipeline _pipeline;
        private IIconExporter _exporter;
        private ImageFileIconSource _imageSource;
        private PreviewController _preview;
        private PreviewPanel _previewPanel;
        private ImageListPanel _imageList;
        private StylePanel _stylePanel;
        private ExportPanel _exportPanel;

        private bool _previewDirty;
        private bool _draggingSplitter;

        [MenuItem("Tools/IconForge")]
        public static void ShowWindow()
        {
            var window = GetWindow<IconForgeWindow>();
            window.ApplyTitle();
        }

        private void OnEnable()
        {
            minSize = new Vector2(MinLeftPanelWidth + MinPreviewWidth + SplitterWidth, 480f);

            EnsureState();
            CreateServices();
            ApplyTitle();
            RebuildSerializedState();

            EditorApplication.update += OnEditorUpdate;
            Undo.undoRedoPerformed += OnUndoRedo;

            MarkPreviewDirty();
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            Undo.undoRedoPerformed -= OnUndoRedo;

            UnsubscribeFromPanels();

            _preview?.Dispose();
            _previewPanel?.Dispose();
            _imageList?.Dispose();
        }

        private void OnFocus()
        {
            MarkPreviewDirty();
        }

        private void OnGUI()
        {
            if (_serialized == null)
            {
                return;
            }

            _serialized.Update();

            var source = CreateSource();

            _previewPanel.Index = _previewIndex;
            _imageList.Index = _previewIndex;

            HandleKeyboard(source);
            DrawToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawLeftPanel(source);
            DrawSplitter();
            DrawRightPanel(source);
            EditorGUILayout.EndHorizontal();
        }

        private void EnsureState()
        {
            if (_style == null)
            {
                _style = new IconStyleSettings();
            }

            if (_export == null)
            {
                _export = new ExportSettings();
            }

            if (_imagePaths == null)
            {
                _imagePaths = new List<string>();
            }
        }

        private void CreateServices()
        {
            _icons = new EditorIconProvider();
            _pathResolver = new OutputPathResolver();
            _renderer = new IconRenderer(new BoundsFramer(new FramingPointCollector()));
            _pipeline = new IconPipeline();
            _exporter = new IconExporter(_pipeline, _pathResolver);
            _imageSource = new ImageFileIconSource(_imagePaths);
            _preview = new PreviewController(_pipeline);
            _previewPanel = new PreviewPanel(_icons);
            _imageList = new ImageListPanel(_imagePaths);
            _stylePanel = new StylePanel();
            _exportPanel = new ExportPanel(_pathResolver);

            _previewPanel.IndexChanged += OnPreviewIndexChanged;
            _previewPanel.RefreshRequested += OnRefreshRequested;
            _imageList.Changed += OnImageListChanged;
            _stylePanel.EffectsChanged += MarkPreviewDirty;
            _exportPanel.ExportRequested += OnExportRequested;
        }

        private void ApplyTitle()
        {
            Texture icon = _icons.Get(WindowIconName);

            if (icon == null)
            {
                icon = EditorGUIUtility.IconContent(FallbackIconName).image;
            }

            titleContent = new GUIContent(WindowTitle, icon);
        }

        private void UnsubscribeFromPanels()
        {
            if (_previewPanel != null)
            {
                _previewPanel.IndexChanged -= OnPreviewIndexChanged;
                _previewPanel.RefreshRequested -= OnRefreshRequested;
            }

            if (_imageList != null)
            {
                _imageList.Changed -= OnImageListChanged;
            }

            if (_stylePanel != null)
            {
                _stylePanel.EffectsChanged -= MarkPreviewDirty;
            }

            if (_exportPanel != null)
            {
                _exportPanel.ExportRequested -= OnExportRequested;
            }
        }

        private void RebuildSerializedState()
        {
            _serialized = new SerializedObject(this);
            _stylePanel.Bind(_serialized.FindProperty(StyleField), () => _style);
        }

        private IIconSource CreateSource()
        {
            if (_sourceType == IconSourceType.ImageFiles)
            {
                return _imageSource;
            }

            return new SceneIconSource(_renderer, _targetParent, _renderCamera);
        }

        private void MarkPreviewDirty()
        {
            _previewDirty = true;
        }

        private void OnEditorUpdate()
        {
            if (!_previewDirty)
            {
                return;
            }

            _previewDirty = false;
            RebuildPreview();
            Repaint();
        }

        private void RebuildPreview()
        {
            var source = CreateSource();
            _previewIndex = source.Count > 0 ? Mathf.Clamp(_previewIndex, 0, source.Count - 1) : 0;
            _preview.Rebuild(source, _previewIndex, _style);
        }

        private void OnUndoRedo()
        {
            _serialized?.Update();
            MarkPreviewDirty();
            Repaint();
        }

        private void OnPreviewIndexChanged()
        {
            _previewIndex = _previewPanel.Index;
            MarkPreviewDirty();
        }

        private void OnImageListChanged()
        {
            _previewIndex = _imageList.Index;
            MarkPreviewDirty();
        }

        private void OnRefreshRequested()
        {
            CreateSource().Invalidate();
            MarkPreviewDirty();
        }

        private void OnExportRequested()
        {
            EditorApplication.delayCall += ExportIcons;
        }

        private void HandleKeyboard(IIconSource source)
        {
            var current = Event.current;

            if (current.type != EventType.KeyDown || EditorGUIUtility.editingTextField || GUIUtility.keyboardControl != 0)
            {
                return;
            }

            if (current.keyCode == KeyCode.LeftArrow)
            {
                _previewPanel.Navigate(-1, source.Count);
                current.Use();
            }
            else if (current.keyCode == KeyCode.RightArrow)
            {
                _previewPanel.Navigate(1, source.Count);
                current.Use();
            }
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            var sourceType = (IconSourceType)GUILayout.Toolbar((int)_sourceType, SourceTabs, EditorStyles.toolbarButton, GUILayout.Width(SourceTabsWidth));

            if (sourceType != _sourceType)
            {
                _sourceType = sourceType;
                _previewIndex = 0;
                MarkPreviewDirty();
            }

            GUILayout.FlexibleSpace();

            _preset = (IconForgePreset)EditorGUILayout.ObjectField(_preset, typeof(IconForgePreset), false, GUILayout.Width(PresetFieldWidth));

            using (new EditorGUI.DisabledScope(_preset == null))
            {
                if (GUILayout.Button("Load", EditorStyles.toolbarButton))
                {
                    LoadPreset();
                }

                if (GUILayout.Button("Save", EditorStyles.toolbarButton))
                {
                    SavePreset();
                }
            }

            if (GUILayout.Button("New", EditorStyles.toolbarButton))
            {
                CreatePreset();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawLeftPanel(IIconSource source)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(_leftPanelWidth));
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            var previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(_leftPanelWidth * LabelWidthRatio, MinLabelWidth, MaxLabelWidth);

            EditorGUI.BeginChangeCheck();
            DrawSource();
            _stylePanel.Draw(_sourceType);
            var changed = EditorGUI.EndChangeCheck();

            _serialized.ApplyModifiedProperties();

            if (changed)
            {
                MarkPreviewDirty();
            }

            DrawExport(source);
            _serialized.ApplyModifiedProperties();

            EditorGUIUtility.labelWidth = previousLabelWidth;

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawSource()
        {
            if (_sourceType == IconSourceType.ImageFiles)
            {
                _imageList.Draw();
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Scene Source", EditorStyles.boldLabel);
            _targetParent = (GameObject)EditorGUILayout.ObjectField("Target Parent", _targetParent, typeof(GameObject), true);
            _renderCamera = (Camera)EditorGUILayout.ObjectField("Render Camera", _renderCamera, typeof(Camera), true);
            EditorGUILayout.EndVertical();
        }

        private void DrawExport(IIconSource source)
        {
            var isValid = source.TryValidate(out var error);

            if (!isValid)
            {
                EditorGUILayout.HelpBox(error, MessageType.Warning);
            }

            _exportPanel.Draw(_serialized.FindProperty(ExportField), _sourceType, isValid);
        }

        private void DrawSplitter()
        {
            var rect = GUILayoutUtility.GetRect(SplitterWidth, 1f, GUILayout.Width(SplitterWidth), GUILayout.ExpandHeight(true));
            var current = Event.current;

            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);

            if (current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(new Rect(rect.center.x, rect.y, 1f, rect.height), SplitterColor);
            }

            if (current.type == EventType.MouseDown && rect.Contains(current.mousePosition))
            {
                _draggingSplitter = true;
                current.Use();
            }
            else if (current.type == EventType.MouseDrag && _draggingSplitter)
            {
                var maxWidth = Mathf.Max(MinLeftPanelWidth, position.width - MinPreviewWidth - SplitterWidth);
                _leftPanelWidth = Mathf.Clamp(_leftPanelWidth + current.delta.x, MinLeftPanelWidth, maxWidth);
                current.Use();
                Repaint();
            }
            else if (current.type == EventType.MouseUp)
            {
                _draggingSplitter = false;
            }
        }

        private void DrawRightPanel(IIconSource source)
        {
            EditorGUILayout.BeginVertical();
            _previewPanel.Draw(source, _preview, GetOutputLabel());
            EditorGUILayout.EndVertical();
        }

        private string GetOutputLabel()
        {
            if (_sourceType == IconSourceType.SceneObjects)
            {
                return $"Output: {_style.Canvas.Width} x {_style.Canvas.Height}";
            }

            return "Output: original image size";
        }

        private void LoadPreset()
        {
            if (_preset == null)
            {
                return;
            }

            _style = _preset.Style.Clone();
            RebuildSerializedState();
            MarkPreviewDirty();
        }

        private void SavePreset()
        {
            if (_preset == null)
            {
                return;
            }

            Undo.RecordObject(_preset, "Save IconForge Preset");
            _preset.Store(_style);
            EditorUtility.SetDirty(_preset);
            AssetDatabase.SaveAssets();
        }

        private void CreatePreset()
        {
            var path = EditorUtility.SaveFilePanelInProject("Create Preset", "IconForgePreset", "asset", "Select preset location");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var preset = CreateInstance<IconForgePreset>();
            preset.Store(_style);

            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            _preset = preset;
        }

        private void ExportIcons()
        {
            var source = CreateSource();

            if (!source.TryValidate(out var error))
            {
                ShowNotification(new GUIContent(error));
                return;
            }

            var result = _exporter.Export(source, _style, _export, _sourceType);
            var message = result.Cancelled ? "Export cancelled" : $"Exported {result.Exported}, skipped {result.Skipped}";

            Debug.Log($"[{WindowTitle}] {message}. Folder: {result.OutputDirectory}");
            ShowNotification(new GUIContent(message));
            MarkPreviewDirty();
        }
    }
}
