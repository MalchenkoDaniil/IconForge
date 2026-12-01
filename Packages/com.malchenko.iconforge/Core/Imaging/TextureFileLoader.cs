using System.IO;
using UnityEngine;

namespace IconForge.Imaging
{
    public static class TextureFileLoader
    {
        public static PixelBuffer Load(string path, int maxSize = 0)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)))
                {
                    return null;
                }

                return PixelBuffer.FromTexture(texture).FitInside(maxSize);
            }
            finally
            {
                UnityObjectUtility.Destroy(texture);
            }
        }
    }
}
