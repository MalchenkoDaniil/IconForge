using IconForge.Data;
using UnityEngine;

namespace IconForge.Imaging
{
    public static class BackgroundCompositor
    {
        public static void Apply(PixelBuffer buffer, BackgroundSettings settings)
        {
            if (settings.Mode == BackgroundMode.Transparent)
            {
                return;
            }

            var pixels = buffer.Pixels;
            var width = buffer.Width;
            var height = buffer.Height;

            for (var y = 0; y < height; y++)
            {
                var background = GetRowColor(settings, y, height);

                for (var x = 0; x < width; x++)
                {
                    var index = y * width + x;
                    pixels[index] = AlphaBlender.Over(background, pixels[index]);
                }
            }
        }

        private static Color GetRowColor(BackgroundSettings settings, int row, int height)
        {
            var color = settings.Color;

            if (settings.Mode == BackgroundMode.Gradient)
            {
                var t = height > 1 ? row / (float)(height - 1) : 1f;
                color = Color.Lerp(settings.SecondaryColor, settings.Color, t);
            }

            color.a = 1f;
            return color;
        }
    }
}
