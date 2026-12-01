using System.Collections.Generic;
using IconForge.Data;
using UnityEngine;

namespace IconForge.Rendering
{
    public class BoundsFramer : IBoundsFramer
    {
        private const float DepthPadding = 0.1f;
        private const float MinOrthographicSize = 0.001f;
        private const float MinTangent = 0.0001f;
        private const float MinScale = 0.05f;
        private const float MinNearClip = 0.01f;

        private readonly FramingPointCollector _collector;

        public BoundsFramer(FramingPointCollector collector)
        {
            _collector = collector;
        }

        public bool Frame(Camera camera, GameObject target, FramingSettings framing, float aspect)
        {
            if (camera == null || target == null)
            {
                return false;
            }

            var points = _collector.Collect(target);

            if (points.Count == 0)
            {
                return false;
            }

            var scale = Mathf.Max(MinScale, 1f + framing.Margin);
            var center = GetCenter(points, camera.transform);

            if (camera.orthographic)
            {
                FrameOrthographic(camera, center, points, aspect, scale);
            }
            else
            {
                FramePerspective(camera, center, points, aspect, scale);
            }

            camera.transform.position += camera.transform.TransformDirection(framing.CameraOffset);
            AdjustClipPlanes(camera, points);
            return true;
        }

        private static Vector3 GetCenter(List<Vector3> points, Transform camera)
        {
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            foreach (var point in points)
            {
                var local = new Vector3(
                    Vector3.Dot(point, camera.right),
                    Vector3.Dot(point, camera.up),
                    Vector3.Dot(point, camera.forward));

                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }

            var middle = (min + max) * 0.5f;
            return camera.right * middle.x + camera.up * middle.y + camera.forward * middle.z;
        }

        private static void FramePerspective(Camera camera, Vector3 center, List<Vector3> points, float aspect, float scale)
        {
            var transform = camera.transform;
            var tanVertical = Mathf.Max(Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad), MinTangent);
            var tanHorizontal = tanVertical * aspect;
            var distance = MinNearClip;

            foreach (var point in points)
            {
                var offset = point - center;
                var x = Mathf.Abs(Vector3.Dot(offset, transform.right)) * scale;
                var y = Mathf.Abs(Vector3.Dot(offset, transform.up)) * scale;
                var z = Vector3.Dot(offset, transform.forward);

                distance = Mathf.Max(distance, x / tanHorizontal - z, y / tanVertical - z, MinNearClip - z + DepthPadding);
            }

            transform.position = center - transform.forward * distance;
        }

        private static void FrameOrthographic(Camera camera, Vector3 center, List<Vector3> points, float aspect, float scale)
        {
            var transform = camera.transform;
            var size = MinOrthographicSize;
            var depth = 0f;

            foreach (var point in points)
            {
                var offset = point - center;
                var x = Mathf.Abs(Vector3.Dot(offset, transform.right)) * scale;
                var y = Mathf.Abs(Vector3.Dot(offset, transform.up)) * scale;
                var z = Mathf.Abs(Vector3.Dot(offset, transform.forward));

                size = Mathf.Max(size, y, x / aspect);
                depth = Mathf.Max(depth, z);
            }

            camera.orthographicSize = size;
            transform.position = center - transform.forward * (depth + MinNearClip + DepthPadding);
        }

        private static void AdjustClipPlanes(Camera camera, List<Vector3> points)
        {
            var transform = camera.transform;
            var minDepth = float.MaxValue;
            var maxDepth = float.MinValue;

            foreach (var point in points)
            {
                var depth = Vector3.Dot(point - transform.position, transform.forward);
                minDepth = Mathf.Min(minDepth, depth);
                maxDepth = Mathf.Max(maxDepth, depth);
            }

            if (minDepth < camera.nearClipPlane)
            {
                camera.nearClipPlane = Mathf.Max(MinNearClip, minDepth * 0.5f);
            }

            camera.farClipPlane = Mathf.Max(camera.farClipPlane, maxDepth + DepthPadding);
        }
    }
}
