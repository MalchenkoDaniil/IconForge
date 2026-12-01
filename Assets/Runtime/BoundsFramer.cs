using UnityEngine;

namespace IconForge.Runtime
{
    public class BoundsFramer
    {
        public void ApplyCameraFraming(Camera camera, GameObject target, float padding, Vector3 offset, float distanceMultiplier)
        {
            if (camera == null || target == null)
            {
                return;
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            Vector3 center = bounds.center + offset;
            float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            float halfFovRad = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float sinHalfFov = Mathf.Max(Mathf.Sin(halfFovRad), 0.001f);
            float distance = ((maxExtent * padding) / sinHalfFov) * Mathf.Max(0.05f, distanceMultiplier);

            camera.transform.position = center - camera.transform.forward * distance;
            camera.transform.LookAt(center);
        }
    }
}