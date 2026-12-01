using System;
using UnityEngine;

namespace IconForge.Data
{
    [Serializable]
    public class ColorGradeSettings
    {
        private const float NeutralTolerance = 0.0001f;

        [SerializeField, Range(-0.5f, 0.5f)] private float _hue;
        [SerializeField, Range(0f, 2f)] private float _saturation = 1f;
        [SerializeField, Range(0f, 2f)] private float _value = 1f;
        [SerializeField, Range(0f, 2.5f)] private float _contrast = 1f;

        public float Hue => _hue;
        public float Saturation => _saturation;
        public float Value => _value;
        public float Contrast => _contrast;

        public bool IsNeutral =>
            Mathf.Abs(_hue) <= NeutralTolerance &&
            Mathf.Abs(_saturation - 1f) <= NeutralTolerance &&
            Mathf.Abs(_value - 1f) <= NeutralTolerance &&
            Mathf.Abs(_contrast - 1f) <= NeutralTolerance;

        public void Reset()
        {
            _hue = 0f;
            _saturation = 1f;
            _value = 1f;
            _contrast = 1f;
        }
    }
}
