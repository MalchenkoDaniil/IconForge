using System;
using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Editor
{
    public sealed class CheckerboardPainter : IDisposable
    {
        private const int TextureSize = 16;
        private const int CellSize = 8;

        private static readonly Color LightColor = new Color(0.32f, 0.32f, 0.32f, 1f);
        private static readonly Color DarkColor = new Color(0.24f, 0.24f, 0.24f, 1f);

        private Texture2D _texture;

        public void Draw(Rect rect)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            EnsureTexture();

            var texCoords = new Rect(0f, 0f, rect.width / TextureSize, rect.height / TextureSize);
            GUI.DrawTextureWithTexCoords(rect, _texture, texCoords, false);
        }

        public void Dispose()
        {
            UnityObjectUtility.Destroy(_texture);
            _texture = null;
        }

        private void EnsureTexture()
        {
            if (_texture != null)
            {
                return;
            }

            _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            for (var y = 0; y < TextureSize; y++)
            {
                for (var x = 0; x < TextureSize; x++)
                {
                    var isLight = ((x / CellSize) + (y / CellSize)) % 2 == 0;
                    _texture.SetPixel(x, y, isLight ? LightColor : DarkColor);
                }
            }

            _texture.Apply();
        }
    }
}
