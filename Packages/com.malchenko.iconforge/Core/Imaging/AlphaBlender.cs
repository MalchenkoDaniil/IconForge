using UnityEngine;

namespace IconForge.Imaging
{
    public static class AlphaBlender
    {
        private const float MinAlpha = 0.0001f;

        public static Color Over(Color back, Color front)
        {
            var alpha = front.a + back.a * (1f - front.a);

            if (alpha <= MinAlpha)
            {
                return Color.clear;
            }

            var backWeight = back.a * (1f - front.a);

            return new Color(
                (front.r * front.a + back.r * backWeight) / alpha,
                (front.g * front.a + back.g * backWeight) / alpha,
                (front.b * front.a + back.b * backWeight) / alpha,
                alpha);
        }
    }
}
