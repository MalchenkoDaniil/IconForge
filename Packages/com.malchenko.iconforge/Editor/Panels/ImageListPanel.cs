using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class ImageListPanel : IDisposable
    {
        private const float RowHeight = 26f;
        private const float ThumbnailSize = 18f;
        private const float ButtonHeight = 24f;
        private const float ClearButtonWidth = 54f;
        private const float RemoveButtonWidth = 20f;

        private static readonly string[] SupportedExtensions = { ".png", ".jpg", ".jpeg" };
        private static readonly Color SelectedColor = new Color(0.65f, 0.85f, 1f, 1f);

        private readonly List<string> _paths;
        private readonly ThumbnailCache _thumbnails = new ThumbnailCache();

        public int Index { get; set; }

        public event Action Changed;

        public ImageListPanel(List<string> paths)
        {
            _paths = paths;
        }

        public void Draw()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Images ({_paths.Count})", EditorStyles.boldLabel);

            DrawToolbar();
            DrawItems();

            EditorGUILayout.EndVertical();

            HandleDragAndDrop(GUILayoutUtility.GetLastRect());
        }

        public void Dispose()
        {
            _thumbnails.Dispose();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("+ File", GUILayout.Height(ButtonHeight)))
            {
                PickFile();
            }

            if (GUILayout.Button("+ Folder", GUILayout.Height(ButtonHeight)))
            {
                PickFolder();
            }

            if (GUILayout.Button("Clear", GUILayout.Width(ClearButtonWidth), GUILayout.Height(ButtonHeight)))
            {
                Clear();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawItems()
        {
            if (_paths.Count == 0)
            {
                EditorGUILayout.HelpBox("Drop images or folders here.", MessageType.None);
                return;
            }

            var removeIndex = -1;

            for (var i = 0; i < _paths.Count; i++)
            {
                if (DrawItem(i))
                {
                    removeIndex = i;
                }
            }

            if (removeIndex >= 0)
            {
                RemoveAt(removeIndex);
            }
        }

        private bool DrawItem(int index)
        {
            var path = _paths[index];
            var previousColor = GUI.color;

            GUI.color = index == Index ? SelectedColor : previousColor;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox, GUILayout.Height(RowHeight));
            GUI.color = previousColor;

            GUILayout.Label($"{index + 1:00}", EditorStyles.miniLabel, GUILayout.Width(20f));

            var thumbnail = _thumbnails.Get(path);

            if (thumbnail != null)
            {
                GUILayout.Label(thumbnail, GUILayout.Width(ThumbnailSize), GUILayout.Height(ThumbnailSize));
            }

            var style = index == Index ? EditorStyles.boldLabel : EditorStyles.label;
            var content = new GUIContent(Path.GetFileName(path), path);

            if (GUILayout.Button(content, style, GUILayout.ExpandWidth(true), GUILayout.Height(RowHeight - 4f)))
            {
                Select(index);
            }

            var remove = GUILayout.Button(new GUIContent("×", "Remove image"), EditorStyles.miniButton, GUILayout.Width(RemoveButtonWidth));

            EditorGUILayout.EndHorizontal();
            return remove;
        }

        private void Select(int index)
        {
            if (Index == index)
            {
                return;
            }

            Index = index;
            Changed?.Invoke();
        }

        private void RemoveAt(int index)
        {
            _thumbnails.Remove(_paths[index]);
            _paths.RemoveAt(index);
            Index = Mathf.Clamp(Index, 0, Mathf.Max(0, _paths.Count - 1));
            Changed?.Invoke();
        }

        private void Clear()
        {
            _paths.Clear();
            _thumbnails.Dispose();
            Index = 0;
            Changed?.Invoke();
        }

        private void PickFile()
        {
            var picked = EditorUtility.OpenFilePanelWithFilters("Select Image", Application.dataPath, new[] { "Images", "png,jpg,jpeg" });
            AddPaths(new[] { picked });
        }

        private void PickFolder()
        {
            var picked = EditorUtility.OpenFolderPanel("Select Image Folder", Application.dataPath, string.Empty);
            AddPaths(new[] { picked });
        }

        private void HandleDragAndDrop(Rect area)
        {
            var current = Event.current;

            if (current.type != EventType.DragUpdated && current.type != EventType.DragPerform)
            {
                return;
            }

            if (!area.Contains(current.mousePosition))
            {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

            if (current.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                AddPaths(DragAndDrop.paths);
            }

            current.Use();
        }

        private void AddPaths(IEnumerable<string> paths)
        {
            var firstNewIndex = _paths.Count;

            foreach (var path in paths)
            {
                AddPath(path);
            }

            if (_paths.Count == firstNewIndex)
            {
                return;
            }

            Index = firstNewIndex;
            Changed?.Invoke();
        }

        private void AddPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var fullPath = Normalize(path);

            if (!Directory.Exists(fullPath))
            {
                TryAddFile(fullPath);
                return;
            }

            foreach (var file in Directory.GetFiles(fullPath, "*.*", SearchOption.TopDirectoryOnly))
            {
                TryAddFile(Normalize(file));
            }
        }

        private void TryAddFile(string fullPath)
        {
            var extension = Path.GetExtension(fullPath).ToLowerInvariant();

            if (Array.IndexOf(SupportedExtensions, extension) < 0 || _paths.Contains(fullPath))
            {
                return;
            }

            _paths.Add(fullPath);
        }

        private static string Normalize(string path)
        {
            return Path.GetFullPath(path).Replace('\\', '/');
        }
    }
}
