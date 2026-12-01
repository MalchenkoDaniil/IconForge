using System;
using UnityEngine;

namespace IconForge.Data
{
    [Serializable]
    public class BackgroundSettings
    {
        private static readonly Color DefaultColor = new Color(0.18f, 0.18f, 0.18f, 1f);
        private static readonly Color DefaultSecondaryColor = new Color(0.05f, 0.05f, 0.05f, 1f);

        [SerializeField] private BackgroundMode _mode = BackgroundMode.Transparent;
        [SerializeField] private Color _color = DefaultColor;
        [SerializeField] private Color _secondaryColor = DefaultSecondaryColor;

        public BackgroundMode Mode => _mode;
        public Color Color => _color;
        public Color SecondaryColor => _secondaryColor;

        public void Reset()
        {
            _mode = BackgroundMode.Transparent;
            _color = DefaultColor;
            _secondaryColor = DefaultSecondaryColor;
        }
    }
}
