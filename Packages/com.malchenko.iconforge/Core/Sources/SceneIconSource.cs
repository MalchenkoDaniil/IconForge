using IconForge.Data;
using IconForge.Pipeline;
using IconForge.Rendering;
using UnityEngine;

namespace IconForge.Sources
{
    public class SceneIconSource : IIconSource
    {
        private readonly IIconRenderer _renderer;
        private readonly GameObject _parent;
        private readonly Camera _camera;

        public int Count => _parent != null ? _parent.transform.childCount : 0;

        public SceneIconSource(IIconRenderer renderer, GameObject parent, Camera camera)
        {
            _renderer = renderer;
            _parent = parent;
            _camera = camera;
        }

        public string GetDisplayName(int index)
        {
            if (index < 0 || index >= Count)
            {
                return string.Empty;
            }

            return _parent.transform.GetChild(index).name;
        }

        public bool TryValidate(out string error)
        {
            if (_parent == null || _camera == null)
            {
                error = "Assign Target Parent and Render Camera.";
                return false;
            }

            if (Count == 0)
            {
                error = "Target Parent has no child objects.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        public IconFrame Acquire(int index, int maxSize, IconStyleSettings style)
        {
            if (index < 0 || index >= Count)
            {
                return IconFrame.Empty;
            }

            var canvas = style.Canvas;
            var scale = ComputeScale(canvas, maxSize);
            var width = Mathf.Max(1, Mathf.RoundToInt(canvas.Width * scale));
            var height = Mathf.Max(1, Mathf.RoundToInt(canvas.Height * scale));
            var child = _parent.transform.GetChild(index);

            using (var visibility = new ChildVisibilityScope(_parent.transform))
            {
                visibility.Show(child);

                var pixels = _renderer.Render(_camera, child.gameObject, style.Framing, canvas.AntiAliasing, width, height);
                return pixels != null ? new IconFrame(pixels, (float)width / canvas.Width) : IconFrame.Empty;
            }
        }

        public void Invalidate()
        {
        }

        private static float ComputeScale(CanvasSettings canvas, int maxSize)
        {
            if (maxSize <= 0)
            {
                return 1f;
            }

            return Mathf.Min(1f, (float)maxSize / Mathf.Max(canvas.Width, canvas.Height));
        }
    }
}
