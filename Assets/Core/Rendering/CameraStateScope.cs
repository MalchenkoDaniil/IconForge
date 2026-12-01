using System;
using UnityEngine;

namespace IconForge.Rendering
{
    public readonly struct CameraStateScope : IDisposable
    {
        private readonly Camera _camera;
        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private readonly RenderTexture _targetTexture;
        private readonly CameraClearFlags _clearFlags;
        private readonly Color _backgroundColor;
        private readonly float _fieldOfView;
        private readonly float _orthographicSize;
        private readonly float _nearClipPlane;
        private readonly float _farClipPlane;

        public CameraStateScope(Camera camera)
        {
            _camera = camera;
            _position = camera.transform.position;
            _rotation = camera.transform.rotation;
            _targetTexture = camera.targetTexture;
            _clearFlags = camera.clearFlags;
            _backgroundColor = camera.backgroundColor;
            _fieldOfView = camera.fieldOfView;
            _orthographicSize = camera.orthographicSize;
            _nearClipPlane = camera.nearClipPlane;
            _farClipPlane = camera.farClipPlane;
        }

        public void Dispose()
        {
            if (_camera == null)
            {
                return;
            }

            _camera.transform.SetPositionAndRotation(_position, _rotation);
            _camera.targetTexture = _targetTexture;
            _camera.clearFlags = _clearFlags;
            _camera.backgroundColor = _backgroundColor;
            _camera.fieldOfView = _fieldOfView;
            _camera.orthographicSize = _orthographicSize;
            _camera.nearClipPlane = _nearClipPlane;
            _camera.farClipPlane = _farClipPlane;
        }
    }
}
