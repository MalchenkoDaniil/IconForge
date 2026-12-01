using System;
using System.Collections.Generic;
using IconForge.Effects;
using UnityEngine;

namespace IconForge.Data
{
    [Serializable]
    public class IconStyleSettings
    {
        [SerializeField] private CanvasSettings _canvas = new CanvasSettings();
        [SerializeField] private FramingSettings _framing = new FramingSettings();
        [SerializeField] private ColorGradeSettings _grade = new ColorGradeSettings();
        [SerializeField] private BackgroundSettings _background = new BackgroundSettings();
        [SerializeReference] private List<ImageEffect> _effects = new List<ImageEffect>();

        public CanvasSettings Canvas => _canvas;
        public FramingSettings Framing => _framing;
        public ColorGradeSettings Grade => _grade;
        public BackgroundSettings Background => _background;
        public IReadOnlyList<ImageEffect> Effects => _effects;

        public IconStyleSettings Clone()
        {
            return JsonUtility.FromJson<IconStyleSettings>(JsonUtility.ToJson(this));
        }
    }
}
