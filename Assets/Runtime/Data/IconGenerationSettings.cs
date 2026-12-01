using System;
using System.Collections.Generic;
using UnityEngine;

namespace IconForge.Runtime.Data
{
    [Serializable]
    public class IconGenerationSettings
    {
        public GameObject targetParent;
        public Camera renderCamera;
        public string saveFolderPath = "Assets/Screenshots";
        public int width = 1920;
        public int height = 1080;
        public float boundsPadding = 1.2f;

        public BackgroundMode backgroundMode = BackgroundMode.Transparent;
        public Color backgroundColor = new Color(0.18f, 0.18f, 0.18f, 1f);

        public Vector3 objectRotation = Vector3.zero;
        public Vector3 cameraOffset = Vector3.zero;
        public float distanceMultiplier = 1f;

        public float hue = 0f;
        public float saturation = 1f;
        public float value = 1f;
        public float contrast = 1f;

        public List<OutlineLayer> outlines = new List<OutlineLayer>();
        public List<ShadowLayer> shadows = new List<ShadowLayer>();
    }
}