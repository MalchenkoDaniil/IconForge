using System;
using IconForge.Data;
using IconForge.Imaging;
using IconForge.Pipeline;
using IconForge.Sources;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class PreviewController : IDisposable
    {
        private const int MaxPreviewSize = 512;

        private readonly IIconPipeline _pipeline;

        private Texture2D _original;
        private Texture2D _processed;

        public Texture2D Original => _original;
        public Texture2D Processed => _processed;

        public PreviewController(IIconPipeline pipeline)
        {
            _pipeline = pipeline;
        }

        public void Rebuild(IIconSource source, int index, IconStyleSettings style)
        {
            Clear();

            if (!source.TryValidate(out _) || index < 0 || index >= source.Count)
            {
                return;
            }

            var frame = source.Acquire(index, MaxPreviewSize, style);
            var result = _pipeline.Process(frame, style);

            if (result == null)
            {
                return;
            }

            _original = frame.Pixels.ToTexture();
            _processed = result.ToTexture();
        }

        public void Clear()
        {
            UnityObjectUtility.Destroy(_original);
            UnityObjectUtility.Destroy(_processed);
            _original = null;
            _processed = null;
        }

        public void Dispose()
        {
            Clear();
        }
    }
}
