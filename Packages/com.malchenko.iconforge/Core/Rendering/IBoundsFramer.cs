using IconForge.Data;
using UnityEngine;

namespace IconForge.Rendering
{
    public interface IBoundsFramer
    {
        bool Frame(Camera camera, GameObject target, FramingSettings framing, float aspect);
    }
}
