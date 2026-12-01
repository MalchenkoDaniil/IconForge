using System;
using UnityEngine;

namespace IconForge.Runtime.Data
{
    [Serializable]
    public struct ShadowLayer
    {
        public Color color;
        public Vector2 offset;
        public float softness;
    }
}