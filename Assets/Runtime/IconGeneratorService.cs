using System.Collections.Generic;
using System.IO;
using IconForge.Runtime.Data;
using UnityEditor;
using UnityEngine;

namespace IconForge.Runtime
{
    public class IconGeneratorService
    {
        private readonly BoundsFramer framer = new BoundsFramer();

        public Texture2D RenderBaseIconToTexture(IconGenerationSettings settings, GameObject targetObject, int width, int height)
        {
            if (settings == null || settings.renderCamera == null || targetObject == null || width <= 0 || height <= 0)
            {
                return null;
            }

            Camera cam = settings.renderCamera;
            Quaternion originalRotation = targetObject.transform.localRotation;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousCameraTarget = cam.targetTexture;
            CameraClearFlags previousClearFlags = cam.clearFlags;
            Color previousBackgroundColor = cam.backgroundColor;

            targetObject.transform.localRotation = Quaternion.Euler(settings.objectRotation);
            framer.ApplyCameraFraming(
                cam,
                targetObject,
                settings.boundsPadding,
                settings.cameraOffset,
                settings.distanceMultiplier);

            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.targetTexture = rt;
            cam.Render();

            Texture2D rawTex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            rawTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            rawTex.Apply();

            cam.targetTexture = previousCameraTarget;
            cam.clearFlags = previousClearFlags;
            cam.backgroundColor = previousBackgroundColor;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(rt);
            targetObject.transform.localRotation = originalRotation;

            return ApplyBaseColorAndBackground(rawTex, settings);
        }

        private static Texture2D ApplyBaseColorAndBackground(Texture2D rawTex, IconGenerationSettings settings)
        {
            int w = rawTex.width;
            int h = rawTex.height;
            Color32[] src = rawTex.GetPixels32();
            Color[] dst = new Color[src.Length];

            bool hasColorChange =
                Mathf.Abs(settings.hue) > 0.0001f ||
                Mathf.Abs(settings.saturation - 1f) > 0.0001f ||
                Mathf.Abs(settings.value - 1f) > 0.0001f ||
                Mathf.Abs(settings.contrast - 1f) > 0.0001f;

            Color bg = settings.backgroundColor;
            bg.a = 1f;

            for (int i = 0; i < src.Length; i++)
            {
                Color32 c32 = src[i];
                Color fg = c32;
                if (c32.a > 0 && hasColorChange)
                {
                    Color.RGBToHSV(fg, out float hue, out float sat, out float val);
                    hue = (hue + settings.hue) % 1f;
                    if (hue < 0f) hue += 1f;
                    sat = Mathf.Clamp01(sat * settings.saturation);
                    val = Mathf.Clamp(val * settings.value, 0f, 4f);
                    Color hsv = Color.HSVToRGB(hue, sat, val);
                    hsv.r = Mathf.Clamp01((hsv.r - 0.5f) * settings.contrast + 0.5f);
                    hsv.g = Mathf.Clamp01((hsv.g - 0.5f) * settings.contrast + 0.5f);
                    hsv.b = Mathf.Clamp01((hsv.b - 0.5f) * settings.contrast + 0.5f);
                    hsv.a = fg.a;
                    fg = hsv;
                }

                if (settings.backgroundMode == BackgroundMode.SolidColor)
                {
                    Color composited = Color.Lerp(bg, fg, fg.a);
                    composited.a = 1f;
                    dst[i] = composited;
                }
                else
                {
                    dst[i] = fg;
                }
            }

            Object.DestroyImmediate(rawTex);

            Texture2D result = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            result.SetPixels(dst);
            result.Apply();
            return result;
        }

        public int RenderAllBaseIcons(IconGenerationSettings settings)
        {
            string absolutePath = ResolveOutputDirectory(settings.saveFolderPath);
            if (!Directory.Exists(absolutePath))
            {
                Directory.CreateDirectory(absolutePath);
            }

            Transform parentTransform = settings.targetParent.transform;
            int totalCount = parentTransform.childCount;
            bool[] initialStates = new bool[totalCount];
            Quaternion[] initialRotations = new Quaternion[totalCount];

            for (int i = 0; i < totalCount; i++)
            {
                Transform child = parentTransform.GetChild(i);
                initialStates[i] = child.gameObject.activeSelf;
                initialRotations[i] = child.localRotation;
                child.gameObject.SetActive(false);
            }

            try
            {
                for (int i = 0; i < totalCount; i++)
                {
                    GameObject currentChild = parentTransform.GetChild(i).gameObject;
                    currentChild.SetActive(true);

                    Texture2D tex = RenderBaseIconToTexture(settings, currentChild, settings.width, settings.height);
                    if (tex != null)
                    {
                        string filePath = Path.Combine(absolutePath, $"{currentChild.name}.png");
                        File.WriteAllBytes(filePath, tex.EncodeToPNG());
                        Object.DestroyImmediate(tex);
                    }

                    currentChild.SetActive(false);
                }
            }
            finally
            {
                for (int i = 0; i < totalCount; i++)
                {
                    Transform child = parentTransform.GetChild(i);
                    child.localRotation = initialRotations[i];
                    child.gameObject.SetActive(initialStates[i]);
                }
            }

            AssetDatabase.Refresh();
            return totalCount;
        }

        public Texture2D LoadImageFromPath(string path, int maxSize = 0)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }

            byte[] bytes = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            if (!tex.LoadImage(bytes))
            {
                Object.DestroyImmediate(tex);
                return null;
            }

            if (maxSize > 0 && (tex.width > maxSize || tex.height > maxSize))
            {
                float scale = Mathf.Min((float)maxSize / tex.width, (float)maxSize / tex.height);
                int nw = Mathf.Max(1, Mathf.RoundToInt(tex.width * scale));
                int nh = Mathf.Max(1, Mathf.RoundToInt(tex.height * scale));
                Texture2D resized = ResizeTextureBilinear(tex, nw, nh);
                Object.DestroyImmediate(tex);
                return resized;
            }

            return tex;
        }

        public int EnhanceImages(IEnumerable<string> imagePaths, string outputFolder, IconGenerationSettings settings, IconPostProcessor postProcessor)
        {
            if (imagePaths == null || postProcessor == null)
            {
                return 0;
            }

            string absolutePath = ResolveOutputDirectory(outputFolder);
            if (!Directory.Exists(absolutePath))
            {
                Directory.CreateDirectory(absolutePath);
            }

            int processed = 0;
            foreach (string path in imagePaths)
            {
                Texture2D loaded = LoadImageFromPath(path);
                if (loaded == null)
                {
                    continue;
                }

                Texture2D enhanced = postProcessor.ProcessTexture(loaded, settings, false);
                Object.DestroyImmediate(loaded);

                if (enhanced != null)
                {
                    string baseName = Path.GetFileNameWithoutExtension(path);
                    string outFile = Path.Combine(absolutePath, $"{baseName}_enhanced.png");
                    File.WriteAllBytes(outFile, enhanced.EncodeToPNG());
                    Object.DestroyImmediate(enhanced);
                    processed++;
                }
            }

            AssetDatabase.Refresh();
            return processed;
        }

        private static Texture2D ResizeTextureBilinear(Texture2D src, int targetW, int targetH)
        {
            RenderTexture rt = RenderTexture.GetTemporary(targetW, targetH, 0, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            Graphics.Blit(src, rt);

            Texture2D dst = new Texture2D(targetW, targetH, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            dst.ReadPixels(new Rect(0, 0, targetW, targetH), 0, 0);
            dst.Apply();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return dst;
        }

        public static string ResolveOutputDirectory(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath))
            {
                return Application.dataPath;
            }

            if (folderPath.StartsWith("Assets"))
            {
                return Path.Combine(Application.dataPath, folderPath.Substring(6).TrimStart('/', '\\'));
            }

            return folderPath;
        }
    }
}