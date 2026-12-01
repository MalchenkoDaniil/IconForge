using System;
using System.Collections.Generic;
using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class ThumbnailCache : IDisposable
    {
        private const int ThumbnailSize = 32;

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> _failed = new HashSet<string>();

        public Texture2D Get(string path)
        {
            if (_failed.Contains(path))
            {
                return null;
            }

            if (_textures.TryGetValue(path, out var cached) && cached != null)
            {
                return cached;
            }

            var buffer = TextureFileLoader.Load(path, ThumbnailSize);

            if (buffer == null)
            {
                _failed.Add(path);
                return null;
            }

            var texture = buffer.ToTexture();
            _textures[path] = texture;
            return texture;
        }

        public void Remove(string path)
        {
            _failed.Remove(path);

            if (!_textures.TryGetValue(path, out var texture))
            {
                return;
            }

            UnityObjectUtility.Destroy(texture);
            _textures.Remove(path);
        }

        public void Dispose()
        {
            foreach (var pair in _textures)
            {
                UnityObjectUtility.Destroy(pair.Value);
            }

            _textures.Clear();
            _failed.Clear();
        }
    }
}
