using System;
using UnityEngine;

namespace IconForge.Data
{
    [Serializable]
    public class FramingSettings
    {
        public const float DefaultMargin = 0.1f;
        public const float MinMargin = -0.9f;
        public const float MaxMargin = 3f;

        [SerializeField, Range(MinMargin, MaxMargin), Tooltip("0 - tight fit. Negative values zoom in, positive values add space around the object.")]
        private float _margin = DefaultMargin;

        [SerializeField, Tooltip("Camera local space. X and Y shift the frame, Z moves the camera along the view direction.")]
        private Vector3 _cameraOffset = Vector3.zero;

        [SerializeField] private Vector3 _objectRotation = Vector3.zero;
        [SerializeField] private bool _additiveRotation;

        public float Margin => Mathf.Clamp(_margin, MinMargin, MaxMargin);
        public Vector3 CameraOffset => _cameraOffset;
        public Vector3 ObjectRotation => _objectRotation;
        public bool AdditiveRotation => _additiveRotation;

        public void Reset()
        {
            _margin = DefaultMargin;
            _cameraOffset = Vector3.zero;
            _objectRotation = Vector3.zero;
            _additiveRotation = false;
        }
    }
}
