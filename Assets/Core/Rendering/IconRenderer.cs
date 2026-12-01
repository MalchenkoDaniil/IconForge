using IconForge.Data;
using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Rendering
{
    public class IconRenderer : IIconRenderer
    {
        private const int DepthBits = 24;

        private readonly IBoundsFramer _framer;

        public IconRenderer(IBoundsFramer framer)
        {
            _framer = framer;
        }

        public PixelBuffer Render(Camera camera, GameObject target, FramingSettings framing, AntiAliasingLevel antiAliasing, int width, int height)
        {
            if (camera == null || target == null || width <= 0 || height <= 0)
            {
                return null;
            }

            using (new CameraStateScope(camera))
            using (new RotationScope(target.transform, framing.ObjectRotation, framing.AdditiveRotation))
            {
                _framer.Frame(camera, target, framing, (float)width / height);
                return Capture(camera, width, height, antiAliasing);
            }
        }

        private static PixelBuffer Capture(Camera camera, int width, int height, AntiAliasingLevel antiAliasing)
        {
            var renderTexture = RenderTexture.GetTemporary(
                width,
                height,
                DepthBits,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default,
                (int)antiAliasing);

            var previousActive = RenderTexture.active;
            Texture2D texture = null;

            try
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.targetTexture = renderTexture;
                camera.Render();

                RenderTexture.active = renderTexture;
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);

                return PixelBuffer.FromTexture(texture);
            }
            finally
            {
                RenderTexture.active = previousActive;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(renderTexture);

                if (texture != null)
                {
                    UnityObjectUtility.Destroy(texture);
                }
            }
        }
    }
}
