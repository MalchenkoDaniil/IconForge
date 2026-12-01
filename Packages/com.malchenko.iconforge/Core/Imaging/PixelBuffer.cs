using UnityEngine;

namespace IconForge.Imaging
{
    public sealed class PixelBuffer
    {
        private const float MinAlpha = 0.0001f;

        public int Width { get; }
        public int Height { get; }
        public Color[] Pixels { get; }

        public PixelBuffer(int width, int height) : this(width, height, new Color[width * height])
        {
        }

        public PixelBuffer(int width, int height, Color[] pixels)
        {
            Width = width;
            Height = height;
            Pixels = pixels;
        }

        public static PixelBuffer FromTexture(Texture2D texture)
        {
            return new PixelBuffer(texture.width, texture.height, texture.GetPixels());
        }

        public PixelBuffer Clone()
        {
            return new PixelBuffer(Width, Height, (Color[])Pixels.Clone());
        }

        public PixelBuffer FitInside(int maxSize)
        {
            var largest = Mathf.Max(Width, Height);

            if (maxSize <= 0 || largest <= maxSize)
            {
                return this;
            }

            var scale = (float)maxSize / largest;
            return Resize(Mathf.Max(1, Mathf.RoundToInt(Width * scale)), Mathf.Max(1, Mathf.RoundToInt(Height * scale)));
        }

        public PixelBuffer Resize(int targetWidth, int targetHeight)
        {
            var result = new PixelBuffer(targetWidth, targetHeight);
            var scaleX = (float)Width / targetWidth;
            var scaleY = (float)Height / targetHeight;

            for (var y = 0; y < targetHeight; y++)
            {
                var fromY = Mathf.Min(Height - 1, Mathf.FloorToInt(y * scaleY));
                var toY = Mathf.Min(Height, Mathf.Max(fromY + 1, Mathf.CeilToInt((y + 1) * scaleY)));

                for (var x = 0; x < targetWidth; x++)
                {
                    var fromX = Mathf.Min(Width - 1, Mathf.FloorToInt(x * scaleX));
                    var toX = Mathf.Min(Width, Mathf.Max(fromX + 1, Mathf.CeilToInt((x + 1) * scaleX)));

                    result.Pixels[y * targetWidth + x] = Average(fromX, toX, fromY, toY);
                }
            }

            return result;
        }

        public Texture2D ToTexture()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear
            };

            texture.SetPixels(Pixels);
            texture.Apply();
            return texture;
        }

        private Color Average(int fromX, int toX, int fromY, int toY)
        {
            var r = 0f;
            var g = 0f;
            var b = 0f;
            var a = 0f;

            for (var y = fromY; y < toY; y++)
            {
                for (var x = fromX; x < toX; x++)
                {
                    var pixel = Pixels[y * Width + x];
                    r += pixel.r * pixel.a;
                    g += pixel.g * pixel.a;
                    b += pixel.b * pixel.a;
                    a += pixel.a;
                }
            }

            if (a <= MinAlpha)
            {
                return Color.clear;
            }

            var count = (toX - fromX) * (toY - fromY);
            return new Color(r / a, g / a, b / a, a / count);
        }
    }
}
