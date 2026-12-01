using System;
using UnityEngine;

namespace IconForge.Effects
{
    [Serializable]
    public abstract class ImageEffect : IImageEffect
    {
        [SerializeField] private bool _enabled = true;

        public bool Enabled => _enabled;

        public abstract void Apply(EffectContext context);
    }
}
