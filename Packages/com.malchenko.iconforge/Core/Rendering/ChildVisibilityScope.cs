using System;
using UnityEngine;

namespace IconForge.Rendering
{
    public sealed class ChildVisibilityScope : IDisposable
    {
        private readonly Transform _parent;
        private readonly bool[] _states;

        public ChildVisibilityScope(Transform parent)
        {
            _parent = parent;
            _states = new bool[parent.childCount];

            for (var i = 0; i < _states.Length; i++)
            {
                _states[i] = parent.GetChild(i).gameObject.activeSelf;
            }
        }

        public void Show(Transform target)
        {
            for (var i = 0; i < _parent.childCount; i++)
            {
                var child = _parent.GetChild(i);
                child.gameObject.SetActive(child == target);
            }
        }

        public void Dispose()
        {
            if (_parent == null)
            {
                return;
            }

            var count = Mathf.Min(_states.Length, _parent.childCount);

            for (var i = 0; i < count; i++)
            {
                _parent.GetChild(i).gameObject.SetActive(_states[i]);
            }
        }
    }
}
