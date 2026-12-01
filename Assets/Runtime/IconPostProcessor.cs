using System;
using System.Collections.Generic;
using IconForge.Runtime.Data;
using UnityEngine;

namespace IconForge.Runtime
{
    public class IconPostProcessor : IDisposable
    {
        private readonly Dictionary<int, (int dx, int dy)[]> offsetsCache = new Dictionary<int, (int dx, int dy)[]>();

        public Texture2D ProcessTexture(Texture2D sourceRgba, IconGenerationSettings settings, bool applyColorAndBackground)
        {
            if (sourceRgba == null || settings == null)
            {
                return null;
            }

            int w = sourceRgba.width;
            int h = sourceRgba.height;
            Color32[] srcPixels = sourceRgba.GetPixels32();
            Color32[] basePixels = new Color32[srcPixels.Length];

            bool hasColorChange = applyColorAndBackground && (
                Mathf.Abs(settings.hue) > 0.0001f ||
                Mathf.Abs(settings.saturation - 1f) > 0.0001f ||
                Mathf.Abs(settings.value - 1f) > 0.0001f ||
                Mathf.Abs(settings.contrast - 1f) > 0.0001f);

            for (int i = 0; i < srcPixels.Length; i++)
            {
                Color32 c32 = srcPixels[i];
                if (c32.a == 0)
                {
                    basePixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                if (!hasColorChange)
                {
                    basePixels[i] = c32;
                    continue;
                }

                Color adjusted = ApplyColorAdjustments(c32, settings.hue, settings.saturation, settings.value, settings.contrast);
                adjusted.a = c32.a / 255f;
                basePixels[i] = adjusted;
            }

            Color[] layerBuffer = new Color[w * h];

            for (int s = 0; s < settings.shadows.Count; s++)
            {
                ShadowLayer shadow = settings.shadows[s];
                if (shadow.color.a > 0.001f)
                {
                    BlendShadowFast(layerBuffer, basePixels, w, h, shadow);
                }
            }

            for (int o = 0; o < settings.outlines.Count; o++)
            {
                OutlineLayer outline = settings.outlines[o];
                if (outline.color.a > 0.001f && outline.thickness > 0.01f)
                {
                    BlendOutlineFast(layerBuffer, basePixels, w, h, outline);
                }
            }

            for (int i = 0; i < basePixels.Length; i++)
            {
                Color32 fg32 = basePixels[i];
                if (fg32.a == 0)
                {
                    continue;
                }

                Color fg = fg32;
                Color dst = layerBuffer[i];
                float outAlpha = fg.a + dst.a * (1f - fg.a);
                Color outRgb = outAlpha > 0.0001f
                    ? (fg * fg.a + dst * dst.a * (1f - fg.a)) / outAlpha
                    : Color.clear;
                outRgb.a = outAlpha;
                layerBuffer[i] = outRgb;
            }

            if (applyColorAndBackground && settings.backgroundMode == BackgroundMode.SolidColor)
            {
                Color bg = settings.backgroundColor;
                bg.a = 1f;
                for (int i = 0; i < layerBuffer.Length; i++)
                {
                    Color fg = layerBuffer[i];
                    Color finalCol = Color.Lerp(bg, fg, fg.a);
                    finalCol.a = 1f;
                    layerBuffer[i] = finalCol;
                }
            }

            Texture2D output = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            output.SetPixels(layerBuffer);
            output.Apply();
            return output;
        }

        private static void BlendShadowFast(Color[] dst, Color32[] src, int w, int h, ShadowLayer shadow)
        {
            int ox = Mathf.RoundToInt(shadow.offset.x);
            int oy = Mathf.RoundToInt(shadow.offset.y);
            int radius = Mathf.Clamp(Mathf.RoundToInt(shadow.softness), 0, 12);

            float[] mask = new float[w * h];

            for (int y = 0; y < h; y++)
            {
                int sy = y - oy;
                if (sy < 0 || sy >= h)
                {
                    continue;
                }

                int rowDst = y * w;
                int rowSrc = sy * w;

                for (int x = 0; x < w; x++)
                {
                    int sx = x - ox;
                    if (sx >= 0 && sx < w)
                    {
                        mask[rowDst + x] = src[rowSrc + sx].a / 255f;
                    }
                }
            }

            if (radius > 0)
            {
                float[] horiz = new float[w * h];
                int window = radius * 2 + 1;

                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    float sum = 0f;
                    for (int x = -radius; x <= radius; x++)
                    {
                        int cx = Mathf.Clamp(x, 0, w - 1);
                        sum += mask[row + cx];
                    }
                    horiz[row] = sum / window;

                    for (int x = 1; x < w; x++)
                    {
                        int addX = Mathf.Clamp(x + radius, 0, w - 1);
                        int remX = Mathf.Clamp(x - radius - 1, 0, w - 1);
                        sum += mask[row + addX] - mask[row + remX];
                        horiz[row + x] = sum / window;
                    }
                }

                float[] vert = new float[w * h];
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f;
                    for (int y = -radius; y <= radius; y++)
                    {
                        int cy = Mathf.Clamp(y, 0, h - 1);
                        sum += horiz[cy * w + x];
                    }
                    vert[x] = sum / window;

                    for (int y = 1; y < h; y++)
                    {
                        int addY = Mathf.Clamp(y + radius, 0, h - 1);
                        int remY = Mathf.Clamp(y - radius - 1, 0, h - 1);
                        sum += horiz[addY * w + x] - horiz[remY * w + x];
                        vert[y * w + x] = sum / window;
                    }
                }

                mask = vert;
            }

            Color shadowRgb = new Color(shadow.color.r, shadow.color.g, shadow.color.b, 1f);
            for (int i = 0; i < dst.Length; i++)
            {
                float a = Mathf.Clamp01(mask[i] * shadow.color.a);
                if (a <= 0.0001f)
                {
                    continue;
                }

                Color prev = dst[i];
                float outA = a + prev.a * (1f - a);
                Color outCol = outA > 0.0001f
                    ? (shadowRgb * a + prev * prev.a * (1f - a)) / outA
                    : Color.clear;
                outCol.a = outA;
                dst[i] = outCol;
            }
        }

        private void BlendOutlineFast(Color[] dst, Color32[] src, int w, int h, OutlineLayer outline)
        {
            int maxR = Mathf.Clamp(Mathf.RoundToInt(outline.thickness), 1, 32);
            int ox = Mathf.RoundToInt(outline.offset.x);
            int oy = Mathf.RoundToInt(outline.offset.y);

            (int dx, int dy)[] offsets = GetOrBuildOutlineOffsets(maxR);
            Color outlineRgb = new Color(outline.color.r, outline.color.g, outline.color.b, 1f);

            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (src[row + x].a > 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                return;
            }

            int startX = Mathf.Max(0, minX - maxR + ox);
            int endX = Mathf.Min(w - 1, maxX + maxR + ox);
            int startY = Mathf.Max(0, minY - maxR + oy);
            int endY = Mathf.Min(h - 1, maxY + maxR + oy);

            for (int y = startY; y <= endY; y++)
            {
                int row = y * w;
                for (int x = startX; x <= endX; x++)
                {
                    float selfAlpha = src[row + x].a / 255f;
                    if (selfAlpha >= 0.99f)
                    {
                        continue;
                    }

                    float maxNeighborAlpha = 0f;
                    for (int k = 0; k < offsets.Length; k++)
                    {
                        int sx = x - offsets[k].dx - ox;
                        int sy = y - offsets[k].dy - oy;
                        if (sx < 0 || sx >= w || sy < 0 || sy >= h)
                        {
                            continue;
                        }

                        float a = src[sy * w + sx].a / 255f;
                        if (a > maxNeighborAlpha)
                        {
                            maxNeighborAlpha = a;
                            if (maxNeighborAlpha >= 0.99f)
                            {
                                break;
                            }
                        }
                    }

                    float ringAlpha = Mathf.Clamp01((maxNeighborAlpha - selfAlpha) * outline.color.a);
                    if (ringAlpha <= 0.0001f)
                    {
                        continue;
                    }

                    Color prev = dst[row + x];
                    float outA = ringAlpha + prev.a * (1f - ringAlpha);
                    Color outCol = outA > 0.0001f
                        ? (outlineRgb * ringAlpha + prev * prev.a * (1f - ringAlpha)) / outA
                        : Color.clear;
                    outCol.a = outA;
                    dst[row + x] = outCol;
                }
            }
        }

        private (int dx, int dy)[] GetOrBuildOutlineOffsets(int maxR)
        {
            if (offsetsCache.TryGetValue(maxR, out (int dx, int dy)[] cached))
            {
                return cached;
            }

            List<(int dx, int dy)> list = new List<(int dx, int dy)>();
            int rings = Mathf.Clamp(maxR, 1, 10);
            const int directions = 24;

            for (int rIdx = 1; rIdx <= rings; rIdx++)
            {
                float r = (rIdx / (float)rings) * maxR;
                for (int d = 0; d < directions; d++)
                {
                    float angle = (d / (float)directions) * Mathf.PI * 2f;
                    int dx = Mathf.RoundToInt(Mathf.Cos(angle) * r);
                    int dy = Mathf.RoundToInt(Mathf.Sin(angle) * r);
                    list.Add((dx, dy));
                }
            }

            (int dx, int dy)[] arr = list.ToArray();
            offsetsCache[maxR] = arr;
            return arr;
        }

        private static Color ApplyColorAdjustments(Color col, float hue, float saturation, float value, float contrast)
        {
            Color.RGBToHSV(col, out float h, out float s, out float v);
            h = (h + hue) % 1f;
            if (h < 0f)
            {
                h += 1f;
            }

            s = Mathf.Clamp01(s * saturation);
            v = Mathf.Clamp(v * value, 0f, 4f);

            Color hsvCol = Color.HSVToRGB(h, s, v);
            hsvCol.r = Mathf.Clamp01((hsvCol.r - 0.5f) * contrast + 0.5f);
            hsvCol.g = Mathf.Clamp01((hsvCol.g - 0.5f) * contrast + 0.5f);
            hsvCol.b = Mathf.Clamp01((hsvCol.b - 0.5f) * contrast + 0.5f);
            return hsvCol;
        }

        public void Dispose()
        {
            offsetsCache.Clear();
        }
    }
}