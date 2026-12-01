using IconForge.Data;
using IconForge.Imaging;
using UnityEngine;

namespace IconForge.Rendering
{
    public interface IIconRenderer
    {
        PixelBuffer Render(Camera camera, GameObject target, FramingSettings framing, AntiAliasingLevel antiAliasing, int width, int height);
    }
}
