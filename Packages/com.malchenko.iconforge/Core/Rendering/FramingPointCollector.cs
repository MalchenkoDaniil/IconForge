using System.Collections.Generic;
using UnityEngine;

namespace IconForge.Rendering
{
    public class FramingPointCollector
    {
        private const int MaxVerticesPerMesh = 50000;

        public List<Vector3> Collect(GameObject target)
        {
            var points = new List<Vector3>();

            foreach (var renderer in target.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled)
                {
                    continue;
                }

                if (!TryCollectMesh(renderer, points))
                {
                    AddWorldBoundsCorners(renderer.bounds, points);
                }
            }

            return points;
        }

        private static bool TryCollectMesh(Renderer renderer, List<Vector3> points)
        {
            if (renderer is SkinnedMeshRenderer)
            {
                return false;
            }

            var filter = renderer.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null)
            {
                return false;
            }

            var mesh = filter.sharedMesh;
            var matrix = renderer.transform.localToWorldMatrix;

            if (!mesh.isReadable || mesh.vertexCount > MaxVerticesPerMesh)
            {
                AddLocalBoundsCorners(mesh.bounds, matrix, points);
                return true;
            }

            foreach (var vertex in mesh.vertices)
            {
                points.Add(matrix.MultiplyPoint3x4(vertex));
            }

            return true;
        }

        private static void AddWorldBoundsCorners(Bounds bounds, List<Vector3> points)
        {
            AddLocalBoundsCorners(bounds, Matrix4x4.identity, points);
        }

        private static void AddLocalBoundsCorners(Bounds bounds, Matrix4x4 matrix, List<Vector3> points)
        {
            var min = bounds.min;
            var max = bounds.max;

            for (var i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);

                points.Add(matrix.MultiplyPoint3x4(corner));
            }
        }
    }
}
