using System;
using UnityEngine;

namespace IconForge.Data
{
    [Serializable]
    public class CanvasSettings
    {
        public const int DefaultWidth = 1920;
        public const int DefaultHeight = 1080;
        public const int MaxSize = 8192;

        [SerializeField, Min(1)] private int _width = DefaultWidth;
        [SerializeField, Min(1)] private int _height = DefaultHeight;
        [SerializeField] private AntiAliasingLevel _antiAliasing = AntiAliasingLevel.X4;

        public int Width => Mathf.Clamp(_width, 1, MaxSize);
        public int Height => Mathf.Clamp(_height, 1, MaxSize);
        public AntiAliasingLevel AntiAliasing => _antiAliasing;

        public void Reset()
        {
            _width = DefaultWidth;
            _height = DefaultHeight;
            _antiAliasing = AntiAliasingLevel.X4;
        }
    }
}
