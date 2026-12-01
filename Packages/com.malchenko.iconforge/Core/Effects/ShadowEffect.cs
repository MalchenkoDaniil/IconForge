using System;
using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Effects
{
    [Serializable]
    public class ShadowEffect : ImageEffect
    {
        private const float MinAlpha = 0.0001f;
        private const int BlurPasses = 3;

        [SerializeField] private Color _color = new Color(0f, 0f, 0f, 0.65f);
        [SerializeField] private Vector2 _offset = new Vector2(14f, -14f);
        [SerializeField, Range(0f, 64f)] private float _softness = 8f;

        public override void Apply(EffectContext context)
        {
            if (_color.a <= MinAlpha)
            {
                return;
            }

            var mask = CreateShiftedMask(context, context.ToPixels(_offset.x), context.ToPixels(_offset.y));
            BoxBlur.Apply(mask, context.Width, context.Height, context.ToPixels(_softness), BlurPasses);
            Paint(context.Canvas, mask);
        }

        private static float[] CreateShiftedMask(EffectContext context, int offsetX, int offsetY)
        {
            var width = context.Width;
            var height = context.Height;
            var source = context.Source.Pixels;
            var mask = new float[width * height];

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

                    if (sourceX < 0 || sourceX >= width)
                    {
                        continue;
                    }

                    mask[y * width + x] = source[sourceY * width + sourceX].a;
                }
            }

            return mask;
        }

        private void Paint(PixelBuffer canvas, float[] mask)
        {
            var pixels = canvas.Pixels;

            for (var i = 0; i < pixels.Length; i++)
            {
                var alpha = Mathf.Clamp01(mask[i] * _color.a);

                if (alpha <= MinAlpha)
                {
                    continue;
                }

                pixels[i] = AlphaBlender.Over(pixels[i], new Color(_color.r, _color.g, _color.b, alpha));
            }
        }
    }
}
