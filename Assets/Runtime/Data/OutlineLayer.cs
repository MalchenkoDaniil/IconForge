using System;
using UnityEngine;

namespace IconForge.Runtime.Data
{
    [Serializable]
    public struct OutlineLayer
    {
        public Color color;
        public float thickness;
        public Vector2 offset;
    }
}