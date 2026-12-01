using UnityEngine;

namespace IconForge.Imaging
{
    public static class DistanceField
    {
        private const float Infinity = 1e20f;

        public static float[] FromAlpha(PixelBuffer source, float threshold)
        {
            var width = source.Width;
            var height = source.Height;
            var pixels = source.Pixels;
            var grid = new float[width * height];
            var hasForeground = false;

            for (var i = 0; i < grid.Length; i++)
            {
                if (pixels[i].a >= threshold)
                {
                    grid[i] = 0f;
                    hasForeground = true;
                    continue;
                }

                grid[i] = Infinity;
            }

            if (!hasForeground)
            {
                return null;
            }

            var size = Mathf.Max(width, height);
            var input = new float[size];
            var output = new float[size];
            var parabolas = new int[size];
            var boundaries = new float[size + 1];

            for (var x = 0; x < width; x++)
            {
                for (var y = 0; y < height; y++)
                {
                    input[y] = grid[y * width + x];
                }

                Transform(input, output, parabolas, boundaries, height);

                for (var y = 0; y < height; y++)
                {
                    grid[y * width + x] = output[y];
                }
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    input[x] = grid[y * width + x];
                }

                Transform(input, output, parabolas, boundaries, width);

                for (var x = 0; x < width; x++)
                {
                    grid[y * width + x] = output[x];
                }
            }

            for (var i = 0; i < grid.Length; i++)
            {
                grid[i] = Mathf.Sqrt(grid[i]);
            }

            return grid;
        }

        private static void Transform(float[] input, float[] output, int[] parabolas, float[] boundaries, int length)
        {
            var k = 0;
            parabolas[0] = 0;
            boundaries[0] = float.NegativeInfinity;
            boundaries[1] = float.PositiveInfinity;

            for (var q = 1; q < length; q++)
            {
                var intersection = Intersect(input, parabolas[k], q);

                while (intersection <= boundaries[k])
                {
                    k--;
                    intersection = Intersect(input, parabolas[k], q);
                }

                k++;
                parabolas[k] = q;
                boundaries[k] = intersection;
                boundaries[k + 1] = float.PositiveInfinity;
            }

            k = 0;

            for (var q = 0; q < length; q++)
            {
                while (boundaries[k + 1] < q)
                {
                    k++;
                }

                var delta = q - parabolas[k];
                output[q] = delta * delta + input[parabolas[k]];
            }
        }

        private static float Intersect(float[] input, int p, int q)
        {
            return ((input[q] + q * q) - (input[p] + p * p)) / (2f * q - 2f * p);
        }
    }
}
