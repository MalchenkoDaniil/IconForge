using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Effects
{
    public sealed class EffectContext
    {
        public PixelBuffer Source { get; }
        public PixelBuffer Canvas { get; }
        public float Scale { get; }

        public int Width => Source.Width;
        public int Height => Source.Height;

        public EffectContext(PixelBuffer source, float scale)
        {
            Source = source;
            Scale = scale;
            Canvas = new PixelBuffer(source.Width, source.Height);
        }

        public int ToPixels(float value)
        {
            return Mathf.RoundToInt(value * Scale);
        }

        public PixelBuffer Compose()
        {
            var canvas = Canvas.Pixels;
            var source = Source.Pixels;

            for (var i = 0; i < canvas.Length; i++)
            {
                canvas[i] = AlphaBlender.Over(canvas[i], source[i]);
            }

            return Canvas;
        }
    }
}
