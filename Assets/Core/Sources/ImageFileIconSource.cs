using System.Collections.Generic;
using System.IO;
using IconForge.Data;
using IconForge.Imaging;
using IconForge.Pipeline;

namespace IconForge.Sources
{
    public class ImageFileIconSource : IIconSource
    {
        private readonly IReadOnlyList<string> _paths;

        private string _cachedPath;
        private PixelBuffer _cachedBuffer;

        public int Count => _paths.Count;

        public ImageFileIconSource(IReadOnlyList<string> paths)
        {
            _paths = paths;
        }

        public string GetDisplayName(int index)
        {
            if (index < 0 || index >= _paths.Count)
            {
                return string.Empty;
            }

            return Path.GetFileNameWithoutExtension(_paths[index]);
        }

        public bool TryValidate(out string error)
        {
            if (_paths.Count == 0)
            {
                error = "Add at least one image.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        public IconFrame Acquire(int index, int maxSize, IconStyleSettings style)
        {
            if (index < 0 || index >= _paths.Count)
            {
                return IconFrame.Empty;
            }

            var buffer = LoadCached(_paths[index]);

            if (buffer == null)
            {
                return IconFrame.Empty;
            }

            var fitted = buffer.FitInside(maxSize);
            return new IconFrame(fitted, (float)fitted.Width / buffer.Width);
        }

        public void Invalidate()
        {
            _cachedPath = null;
            _cachedBuffer = null;
        }

        private PixelBuffer LoadCached(string path)
        {
            if (_cachedBuffer != null && _cachedPath == path)
            {
                return _cachedBuffer;
            }

            _cachedBuffer = TextureFileLoader.Load(path);
            _cachedPath = path;
            return _cachedBuffer;
        }
    }
}
