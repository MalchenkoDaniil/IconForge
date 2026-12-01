using System;
using UnityEngine;

namespace IconForge.Rendering
{
    public readonly struct RotationScope : IDisposable
    {
        private readonly Transform _target;
        private readonly Quaternion _original;

        public RotationScope(Transform target, Vector3 euler, bool additive)
        {
            _target = target;
            _original = target.localRotation;

            var rotation = Quaternion.Euler(euler);
            target.localRotation = additive ? rotation * _original : rotation;
        }

        public void Dispose()
        {
            if (_target == null)
            {
                return;
            }

            _target.localRotation = _original;
        }
    }
}
