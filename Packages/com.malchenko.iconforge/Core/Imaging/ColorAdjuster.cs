using IconForge.Data;
using UnityEngine;

namespace IconForge.Imaging
{
    public static class ColorAdjuster
    {
        private const float MaxValue = 4f;
        private const float ContrastPivot = 0.5f;

        public static void Apply(PixelBuffer buffer, ColorGradeSettings settings)
        {
            if (settings.IsNeutral)
            {
                return;
            }

            var pixels = buffer.Pixels;

            for (var i = 0; i < pixels.Length; i++)
            {
                var color = pixels[i];

                if (color.a <= 0f)
                {
                    continue;
                }

                pixels[i] = Adjust(color, settings);
            }
        }

        private static Color Adjust(Color color, ColorGradeSettings settings)
        {
            Color.RGBToHSV(color, out var hue, out var saturation, out var value);

            hue = Mathf.Repeat(hue + settings.Hue, 1f);
            saturation = Mathf.Clamp01(saturation * settings.Saturation);
            value = Mathf.Clamp(value * settings.Value, 0f, MaxValue);

            var rgb = Color.HSVToRGB(hue, saturation, value, true);

            return new Color(
                ApplyContrast(rgb.r, settings.Contrast),
                ApplyContrast(rgb.g, settings.Contrast),
                ApplyContrast(rgb.b, settings.Contrast),
                color.a);
        }

        private static float ApplyContrast(float channel, float contrast)
        {
            return Mathf.Clamp01((channel - ContrastPivot) * contrast + ContrastPivot);
        }
    }
}
