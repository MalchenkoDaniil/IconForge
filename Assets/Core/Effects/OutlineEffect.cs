using System;
using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Effects
{
    [Serializable]
    public class OutlineEffect : ImageEffect
    {
        private const float MinAlpha = 0.0001f;
        private const float MinThickness = 0.01f;
        private const float OpaqueAlpha = 0.999f;
        private const float CoverageThreshold = 0.5f;

        [SerializeField] private Color _color = Color.white;
        [SerializeField, Range(0f, 64f)] private float _thickness = 6f;
        [SerializeField] private Vector2 _offset = Vector2.zero;

        public override void Apply(EffectContext context)
        {
            var thickness = _thickness * context.Scale;

            if (_color.a <= MinAlpha || thickness <= MinThickness)
            {
                return;
            }

            var distances = DistanceField.FromAlpha(context.Source, CoverageThreshold);

            if (distances == null)
            {
                return;
            }

            Paint(context, distances, thickness, context.ToPixels(_offset.x), context.ToPixels(_offset.y));
        }

        private void Paint(EffectContext context, float[] distances, float thickness, int offsetX, int offsetY)
        {
            var width = context.Width;
            var height = context.Height;
            var source = context.Source.Pixels;
            var canvas = context.Canvas.Pixels;

            for (var y = 0; y < height; y++)
            {
                var sourceY = y - offsetY;

                if (sourceY < 0 || sourceY >= height)
                {
                    continue;
                }

                for (var x = 0; x < width; x++)
                {
                    var sourceX = x - offsetX;
                    var index = y * width + x;

                    if (sourceX < 0 || sourceX >= width || source[index].a >= OpaqueAlpha)
                    {
                        continue;
                    }

                    var coverage = Mathf.Clamp01(thickness - distances[sourceY * width + sourceX] + 0.5f);
                    var alpha = coverage * _color.a;

                    if (alpha <= MinAlpha)
                    {
                        continue;
                    }

                    canvas[index] = AlphaBlender.Over(canvas[index], new Color(_color.r, _color.g, _color.b, alpha));
                }
            }
        }
    }
}
