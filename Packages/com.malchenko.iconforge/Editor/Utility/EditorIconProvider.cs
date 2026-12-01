using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class EditorIconProvider
    {
        private static readonly string[] IconFolders =
        {
            "Packages/com.yourname.iconforge/Editor/Icons",
            "Assets/Editor/Icons"
        };
        private const string IconExtension = ".png";

        private readonly Dictionary<string, Texture2D> _icons = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> _missing = new HashSet<string>();

        public Texture2D Get(string name)
        {
            if (_missing.Contains(name))
            {
                return null;
            }

            if (_icons.TryGetValue(name, out var cached) && cached != null)
            {
                return cached;
            }

            var icon = Load(name);

            if (icon == null)
            {
                _missing.Add(name);
                return null;
            }

            _icons[name] = icon;
            return icon;
        }

        private static Texture2D Load(string name)
        {
            foreach (var folder in IconFolders)
            {
                var direct = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}{IconExtension}");

                if (direct != null)
                {
                    return direct;
                }
            }

            foreach (var guid in AssetDatabase.FindAssets($"{name} t:Texture2D"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);

                if (Path.GetFileNameWithoutExtension(path) == name)
                {
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }

            return null;
        }
    }
}
