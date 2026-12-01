namespace IconForge.Imaging
{
    public static class BoxBlur
    {
        public static void Apply(float[] data, int width, int height, int radius, int passes)
        {
            if (radius <= 0 || passes <= 0)
            {
                return;
            }

            var buffer = new float[data.Length];

            for (var pass = 0; pass < passes; pass++)
            {
                for (var y = 0; y < height; y++)
                {
                    BlurLine(data, buffer, y * width, 1, width, radius);
                }

                for (var x = 0; x < width; x++)
                {
                    BlurLine(buffer, data, x, width, height, radius);
                }
            }
        }

        private static void BlurLine(float[] source, float[] target, int start, int stride, int length, int radius)
        {
            var window = radius * 2 + 1;
            var sum = 0f;

            for (var i = 0; i <= radius && i < length; i++)
            {
                sum += source[start + i * stride];
            }

            for (var i = 0; i < length; i++)
            {
                target[start + i * stride] = sum / window;

                var added = i + radius + 1;
                var removed = i - radius;

                if (added < length)
                {
                    sum += source[start + added * stride];
                }

                if (removed >= 0)
                {
                    sum -= source[start + removed * stride];
                }
            }
        }
    }
}
