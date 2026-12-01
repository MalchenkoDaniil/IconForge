using System.Collections.Generic;
using System.IO;
using System.Text;
using IconForge.Runtime;
using IconForge.Runtime.Data;
using UnityEditor;
using UnityEngine;

namespace IconForge.Editor
{
    public class IconForgeWindow : EditorWindow
    {
        private enum ToolSection
        {
            RenderIcons,
            EnhanceIcons
        }

        private const string IconsFolderPath = "Assets/Editor/Icons";
        private const string DefaultCustomTabIconPath = IconsFolderPath + "/IconForge.png";

        private readonly IconGenerationSettings settings = new IconGenerationSettings();
        private readonly IconGeneratorService generatorService = new IconGeneratorService();
        private readonly List<string> customImagePaths = new List<string>();
        private readonly Dictionary<string, Texture2D> thumbnailCache = new Dictionary<string, Texture2D>();

        private IconPostProcessor postProcessor;
        private ToolSection activeSection = ToolSection.RenderIcons;

        private bool showAspectFrame = true;
        private bool showCenterCrosshair = true;
        private bool showHorizontalAxis = true;
        private bool showVerticalAxis = true;

        private Texture2D frameGuideIcon;
        private Texture2D crosshairGuideIcon;
        private Texture2D hAxisGuideIcon;
        private Texture2D vAxisGuideIcon;

        private Texture2D renderPreviewTex;
        private int renderChildIndex;
        private string lastRenderSignature;

        private Texture2D enhancePreviewTex;
        private int enhanceImageIndex;
        private string lastEnhanceSignature;
        private string enhanceSaveFolder = "Assets/Screenshots/Enhanced";

        private Vector2 leftScroll;
        private bool showCameraSection = true;
        private bool showObjectRotationSection = true;
        private bool showColorSection = true;
        private bool showOutlinesSection = true;
        private bool showShadowsSection = true;

        [MenuItem("Tools/IconForge")]
        public static void ShowWindow()
        {
            IconForgeWindow window = GetWindow<IconForgeWindow>("IconForge");
            window.minSize = new Vector2(560, 460);
            window.ApplyWindowTabIcon();
            window.Repaint();
        }

        private void ApplyWindowTabIcon()
        {
            Texture icon = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultCustomTabIconPath);
            if (icon == null)
            {
                icon = EditorGUIUtility.IconContent("d_SceneView Icon").image;
            }
            if (icon == null)
            {
                icon = EditorGUIUtility.IconContent("SceneView Icon").image;
            }
            if (icon == null)
            {
                icon = EditorGUIUtility.ObjectContent(null, typeof(SceneAsset)).image;
            }

            if (icon != null)
            {
                titleContent = new GUIContent("IconForge", icon);
            }
            else
            {
                titleContent = new GUIContent("IconForge");
            }
        }

        private void LoadGuideIcons()
        {
            frameGuideIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IconsFolderPath}/Frame.png");
            crosshairGuideIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IconsFolderPath}/Crosshair.png");
            hAxisGuideIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IconsFolderPath}/HAxis.png");
            vAxisGuideIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IconsFolderPath}/VAxis.png");
        }

        private void OnEnable()
        {
            ApplyWindowTabIcon();
            LoadGuideIcons();
            postProcessor = new IconPostProcessor();
        }

        private void OnDisable()
        {
            ClearRenderPreview();
            ClearEnhancePreview();
            ClearThumbnailCache();
            postProcessor?.Dispose();
            postProcessor = null;
        }

        private void OnGUI()
        {
            if (frameGuideIcon == null || crosshairGuideIcon == null || hAxisGuideIcon == null || vAxisGuideIcon == null)
            {
                LoadGuideIcons();
            }

            float headerHeight = DrawWindowHeader();
            float bodyTop = headerHeight + 4f;
            float bodyHeight = Mathf.Max(120f, position.height - bodyTop - 4f);

            float leftWidth = ComputeResponsiveLeftPanelWidth();
            const float gap = 6f;
            float rightX = leftWidth + gap + 4f;
            float rightWidth = Mathf.Max(120f, position.width - rightX - 4f);

            Rect leftRect = new Rect(4f, bodyTop, leftWidth, bodyHeight);
            Rect rightRect = new Rect(rightX, bodyTop, rightWidth, bodyHeight);

            DrawLeftPanel(leftRect);
            DrawRightPreviewPanel(rightRect);
        }

        private float ComputeResponsiveLeftPanelWidth()
        {
            float availableForLeft = Mathf.Max(220f, position.width - 180f);
            float desired = position.width * 0.38f;
            return Mathf.Clamp(desired, 240f, Mathf.Min(460f, availableForLeft));
        }

        private float DrawWindowHeader()
        {
            Rect headerRect = new Rect(4f, 4f, Mathf.Max(200f, position.width - 8f), 28f);
            GUI.Box(headerRect, GUIContent.none, EditorStyles.helpBox);

            float toolbarWidth = Mathf.Clamp(headerRect.width * 0.45f, 180f, 300f);
            Rect labelRect = new Rect(headerRect.x + 8f, headerRect.y + 5f, Mathf.Max(60f, headerRect.width - toolbarWidth - 20f), 18f);
            Rect toolbarRect = new Rect(headerRect.xMax - toolbarWidth - 6f, headerRect.y + 4f, toolbarWidth, 20f);

            GUI.Label(labelRect, "IconForge", EditorStyles.boldLabel);
            activeSection = (ToolSection)GUI.Toolbar(
                toolbarRect,
                (int)activeSection,
                new[] { "1. Render Icons", "2. Outlines & Shadows" });

            return headerRect.yMax;
        }

        private void DrawLeftPanel(Rect leftRect)
        {
            GUILayout.BeginArea(leftRect);
            leftScroll = EditorGUILayout.BeginScrollView(leftScroll, false, false, GUILayout.Width(leftRect.width), GUILayout.Height(leftRect.height));

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(leftRect.width * 0.44f, 105f, 185f);

            if (activeSection == ToolSection.RenderIcons)
            {
                DrawRenderTargetBox();
                EditorGUILayout.Space(5);
                DrawCameraBox();
                EditorGUILayout.Space(5);
                DrawObjectRotationBox();
                EditorGUILayout.Space(5);
                DrawColorAndBackgroundBox();
                EditorGUILayout.Space(8);

                if (GUILayout.Button("Render Base Icons", GUILayout.Height(34), GUILayout.ExpandWidth(true)))
                {
                    ExecuteRenderBaseIcons();
                }
            }
            else
            {
                DrawCustomImagesLoaderBox();
                EditorGUILayout.Space(5);
                DrawOutlinesBox();
                EditorGUILayout.Space(5);
                DrawShadowsBox();
                EditorGUILayout.Space(8);

                if (GUILayout.Button("Save Enhanced Images", GUILayout.Height(34), GUILayout.ExpandWidth(true)))
                {
                    ExecuteEnhanceImages();
                }
            }

            EditorGUIUtility.labelWidth = prevLabelWidth;

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRenderTargetBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Target & Output", EditorStyles.boldLabel);

            settings.targetParent = (GameObject)EditorGUILayout.ObjectField(
                "Target Parent", settings.targetParent, typeof(GameObject), true);
            settings.renderCamera = (Camera)EditorGUILayout.ObjectField(
                "Render Camera", settings.renderCamera, typeof(Camera), true);

            EditorGUILayout.Space(3);
            settings.width = EditorGUILayout.IntField("Width", settings.width);
            settings.height = EditorGUILayout.IntField("Height", settings.height);

            EditorGUILayout.Space(3);
            EditorGUILayout.BeginHorizontal();
            settings.saveFolderPath = EditorGUILayout.TextField("Folder Path", settings.saveFolderPath);
            if (GUILayout.Button("Browse", GUILayout.Width(60)))
            {
                string selected = EditorUtility.OpenFolderPanel("Select Output Folder", "Assets", "");
                if (!string.IsNullOrEmpty(selected))
                {
                    settings.saveFolderPath = ToProjectRelativeOrAbsolute(selected);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawCameraBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            showCameraSection = EditorGUILayout.Foldout(
                showCameraSection, "Camera Framing", true, EditorStyles.foldoutHeader);

            if (showCameraSection)
            {
                settings.boundsPadding = EditorGUILayout.FloatField("Padding Multiplier", settings.boundsPadding);
                settings.cameraOffset = EditorGUILayout.Vector3Field("Camera Offset", settings.cameraOffset);
                settings.distanceMultiplier = EditorGUILayout.Slider("Distance Multiplier", settings.distanceMultiplier, 0.25f, 3f);

                if (GUILayout.Button("Reset Camera Framing", GUILayout.Height(22)))
                {
                    settings.boundsPadding = 1.2f;
                    settings.cameraOffset = Vector3.zero;
                    settings.distanceMultiplier = 1f;
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawObjectRotationBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            showObjectRotationSection = EditorGUILayout.Foldout(
                showObjectRotationSection, "Object Rotation", true, EditorStyles.foldoutHeader);

            if (showObjectRotationSection)
            {
                settings.objectRotation = EditorGUILayout.Vector3Field("Object Rotation", settings.objectRotation);
                if (GUILayout.Button("Reset Object Rotation", GUILayout.Height(22)))
                {
                    settings.objectRotation = Vector3.zero;
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawColorAndBackgroundBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            showColorSection = EditorGUILayout.Foldout(
                showColorSection, "Background & HSV / Contrast", true, EditorStyles.foldoutHeader);

            if (showColorSection)
            {
                settings.backgroundMode = (BackgroundMode)EditorGUILayout.EnumPopup("Background Mode", settings.backgroundMode);
                if (settings.backgroundMode == BackgroundMode.SolidColor)
                {
                    settings.backgroundColor = EditorGUILayout.ColorField("Background Color", settings.backgroundColor);
                }

                EditorGUILayout.Space(3);
                settings.hue = EditorGUILayout.Slider("Hue", settings.hue, -0.5f, 0.5f);
                settings.saturation = EditorGUILayout.Slider("Saturation", settings.saturation, 0f, 2f);
                settings.value = EditorGUILayout.Slider("Value (Brightness)", settings.value, 0f, 2f);
                settings.contrast = EditorGUILayout.Slider("Contrast", settings.contrast, 0f, 2.5f);

                if (GUILayout.Button("Reset Color & Background", GUILayout.Height(22)))
                {
                    settings.backgroundMode = BackgroundMode.Transparent;
                    settings.backgroundColor = new Color(0.18f, 0.18f, 0.18f, 1f);
                    settings.hue = 0f;
                    settings.saturation = 1f;
                    settings.value = 1f;
                    settings.contrast = 1f;
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawCustomImagesLoaderBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Images ({customImagePaths.Count})", EditorStyles.boldLabel);
            if (customImagePaths.Count > 0)
            {
                EditorGUILayout.LabelField($"#{enhanceImageIndex + 1}", EditorStyles.miniLabel, GUILayout.Width(32));
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ File", GUILayout.Height(24)))
            {
                string picked = EditorUtility.OpenFilePanelWithFilters(
                    "Select Image",
                    Application.dataPath,
                    new[] { "Images", "png,jpg,jpeg,webp" });

                if (!string.IsNullOrEmpty(picked) && !customImagePaths.Contains(picked))
                {
                    customImagePaths.Add(picked);
                    enhanceImageIndex = customImagePaths.Count - 1;
                    ClearEnhancePreview();
                }
            }

            if (GUILayout.Button("+ Folder", GUILayout.Height(24)))
            {
                string folder = EditorUtility.OpenFolderPanel("Select Image Folder", Application.dataPath, "");
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    string[] files = Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly);
                    for (int i = 0; i < files.Length; i++)
                    {
                        string ext = Path.GetExtension(files[i]).ToLowerInvariant();
                        if ((ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp") && !customImagePaths.Contains(files[i]))
                        {
                            customImagePaths.Add(files[i]);
                        }
                    }
                    ClearEnhancePreview();
                }
            }

            if (GUILayout.Button("Clear", GUILayout.Width(54), GUILayout.Height(24)))
            {
                customImagePaths.Clear();
                enhanceImageIndex = 0;
                ClearThumbnailCache();
                ClearEnhancePreview();
            }
            EditorGUILayout.EndHorizontal();

            if (customImagePaths.Count > 0)
            {
                EditorGUILayout.Space(6);
                int removeIndex = -1;
                Color prevGuiColor = GUI.color;

                for (int i = 0; i < customImagePaths.Count; i++)
                {
                    string path = customImagePaths[i];
                    bool isSelected = i == enhanceImageIndex;

                    GUI.color = isSelected ? new Color(0.65f, 0.85f, 1f, 1f) : prevGuiColor;
                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox, GUILayout.Height(26));
                    GUI.color = prevGuiColor;

                    GUILayout.Label($"{i + 1:00}", EditorStyles.miniLabel, GUILayout.Width(20));

                    Texture2D thumb = GetOrCreateThumbnail(path);
                    if (thumb != null)
                    {
                        GUILayout.Label(thumb, GUILayout.Width(18), GUILayout.Height(18));
                    }

                    string fileName = Path.GetFileName(path);
                    GUIStyle btnStyle = isSelected ? EditorStyles.boldLabel : EditorStyles.label;
                    if (GUILayout.Button(new GUIContent(fileName, path), btnStyle, GUILayout.ExpandWidth(true), GUILayout.Height(22)))
                    {
                        if (enhanceImageIndex != i)
                        {
                            enhanceImageIndex = i;
                            ClearEnhancePreview();
                        }
                    }

                    if (GUILayout.Button(new GUIContent("×", "Remove image"), EditorStyles.miniButton, GUILayout.Width(20), GUILayout.Height(22)))
                    {
                        removeIndex = i;
                    }

                    EditorGUILayout.EndHorizontal();
                }

                GUI.color = prevGuiColor;

                if (removeIndex >= 0 && removeIndex < customImagePaths.Count)
                {
                    string removedPath = customImagePaths[removeIndex];
                    customImagePaths.RemoveAt(removeIndex);
                    RemoveThumbnail(removedPath);

                    if (enhanceImageIndex >= customImagePaths.Count)
                    {
                        enhanceImageIndex = Mathf.Max(0, customImagePaths.Count - 1);
                    }
                    ClearEnhancePreview();
                }
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            enhanceSaveFolder = EditorGUILayout.TextField("Save Folder", enhanceSaveFolder);
            if (GUILayout.Button("Browse", GUILayout.Width(60)))
            {
                string selected = EditorUtility.OpenFolderPanel("Select Output Folder", "Assets", "");
                if (!string.IsNullOrEmpty(selected))
                {
                    enhanceSaveFolder = ToProjectRelativeOrAbsolute(selected);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private Texture2D GetOrCreateThumbnail(string path)
        {
            if (thumbnailCache.TryGetValue(path, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = generatorService.LoadImageFromPath(path, 32);
            if (tex != null)
            {
                thumbnailCache[path] = tex;
            }
            return tex;
        }

        private void RemoveThumbnail(string path)
        {
            if (thumbnailCache.TryGetValue(path, out Texture2D tex))
            {
                if (tex != null)
                {
                    DestroyImmediate(tex);
                }
                thumbnailCache.Remove(path);
            }
        }

        private void ClearThumbnailCache()
        {
            foreach (var pair in thumbnailCache)
            {
                if (pair.Value != null)
                {
                    DestroyImmediate(pair.Value);
                }
            }
            thumbnailCache.Clear();
        }

        private void DrawOutlinesBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            showOutlinesSection = EditorGUILayout.Foldout(
                showOutlinesSection, $"Outlines ({settings.outlines.Count})", true, EditorStyles.foldoutHeader);
            if (GUILayout.Button("+ Add", GUILayout.Width(54)))
            {
                settings.outlines.Add(new OutlineLayer
                {
                    color = Color.white,
                    thickness = 6f,
                    offset = Vector2.zero
                });
                showOutlinesSection = true;
            }
            EditorGUILayout.EndHorizontal();

            if (showOutlinesSection)
            {
                for (int i = 0; i < settings.outlines.Count; i++)
                {
                    OutlineLayer layer = settings.outlines[i];
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"Outline #{i + 1}", EditorStyles.boldLabel);
                    if (GUILayout.Button("Remove", GUILayout.Width(58)))
                    {
                        settings.outlines.RemoveAt(i);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    layer.color = EditorGUILayout.ColorField("Color", layer.color);
                    layer.thickness = EditorGUILayout.Slider("Thickness (px)", layer.thickness, 0f, 30f);
                    layer.offset = EditorGUILayout.Vector2Field("Offset", layer.offset);
                    settings.outlines[i] = layer;
                    EditorGUILayout.EndVertical();
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawShadowsBox()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            showShadowsSection = EditorGUILayout.Foldout(
                showShadowsSection, $"Shadows ({settings.shadows.Count})", true, EditorStyles.foldoutHeader);
            if (GUILayout.Button("+ Add", GUILayout.Width(54)))
            {
                settings.shadows.Add(new ShadowLayer
                {
                    color = new Color(0f, 0f, 0f, 0.65f),
                    offset = new Vector2(14f, -14f),
                    softness = 3f
                });
                showShadowsSection = true;
            }
            EditorGUILayout.EndHorizontal();

            if (showShadowsSection)
            {
                for (int i = 0; i < settings.shadows.Count; i++)
                {
                    ShadowLayer shadow = settings.shadows[i];
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"Shadow #{i + 1}", EditorStyles.boldLabel);
                    if (GUILayout.Button("Remove", GUILayout.Width(58)))
                    {
                        settings.shadows.RemoveAt(i);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }
                    EditorGUILayout.EndHorizontal();

                    shadow.color = EditorGUILayout.ColorField("Color", shadow.color);
                    shadow.offset = EditorGUILayout.Vector2Field("Offset (px)", shadow.offset);
                    shadow.softness = EditorGUILayout.Slider("Softness", shadow.softness, 0f, 10f);
                    settings.shadows[i] = shadow;
                    EditorGUILayout.EndVertical();
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawRightPreviewPanel(Rect rightRect)
        {
            GUI.Box(rightRect, GUIContent.none, EditorStyles.helpBox);

            float pad = 8f;
            float innerX = rightRect.x + pad;
            float innerW = Mathf.Max(40f, rightRect.width - pad * 2f);
            float curY = rightRect.y + pad;

            string title = activeSection == ToolSection.RenderIcons
                ? "Render Preview"
                : "Outlines & Shadows Preview";

            GUI.Label(new Rect(innerX, curY, innerW, 18f), title, EditorStyles.boldLabel);
            curY += 22f;

            if (activeSection == ToolSection.RenderIcons)
            {
                DrawRenderSectionPreview(innerX, curY, innerW, rightRect.yMax - pad - curY);
            }
            else
            {
                DrawEnhanceSectionPreview(innerX, curY, innerW, rightRect.yMax - pad - curY);
            }
        }

        private void DrawInsideRenderButtons(Rect previewRect)
        {
            const float btnSize = 26f;
            const float gap = 3f;
            const float pad = 6f;

            float x = previewRect.x + pad;
            float y = previewRect.y + pad;

            showAspectFrame = DrawInsideIconButton(
                new Rect(x, y, btnSize, btnSize), showAspectFrame, frameGuideIcon, "Frame", "Show target width/height aspect frame");
            y += btnSize + gap;

            showCenterCrosshair = DrawInsideIconButton(
                new Rect(x, y, btnSize, btnSize), showCenterCrosshair, crosshairGuideIcon, "Cross", "Show center crosshair");
            y += btnSize + gap;

            showHorizontalAxis = DrawInsideIconButton(
                new Rect(x, y, btnSize, btnSize), showHorizontalAxis, hAxisGuideIcon, "H-Axis", "Show full-width horizontal center line");
            y += btnSize + gap;

            showVerticalAxis = DrawInsideIconButton(
                new Rect(x, y, btnSize, btnSize), showVerticalAxis, vAxisGuideIcon, "V-Axis", "Show full-height vertical center line");
        }

        private static bool DrawInsideIconButton(Rect rect, bool value, Texture2D icon, string fallbackText, string tooltip)
        {
            GUIContent content = icon != null
                ? new GUIContent(icon, tooltip)
                : new GUIContent(fallbackText, tooltip);

            return GUI.Toggle(rect, value, content, "Button");
        }

        private void DrawRenderSectionPreview(float x, float y, float w, float availableH)
        {
            if (settings.targetParent == null || settings.renderCamera == null)
            {
                EditorGUI.HelpBox(new Rect(x, y, w, 42f), "Assign Target Parent and Render Camera to preview.", MessageType.Info);
                return;
            }

            int count = settings.targetParent.transform.childCount;
            if (count == 0)
            {
                EditorGUI.HelpBox(new Rect(x, y, w, 42f), "Target Parent has no child objects.", MessageType.Warning);
                return;
            }

            renderChildIndex = Mathf.Clamp(renderChildIndex, 0, count - 1);

            const float navH = 20f;
            const float footerH = 18f;
            const float spacing = 4f;

            if (GUI.Button(new Rect(x, y, 58f, navH), "< Prev"))
            {
                renderChildIndex = (renderChildIndex - 1 + count) % count;
            }

            GameObject activeObj = settings.targetParent.transform.GetChild(renderChildIndex).gameObject;
            GUI.Label(
                new Rect(x + 62f, y, Mathf.Max(20f, w - 124f), navH),
                $"{renderChildIndex + 1} / {count}: {activeObj.name}",
                EditorStyles.centeredGreyMiniLabel);

            if (GUI.Button(new Rect(x + w - 58f, y, 58f, navH), "Next >"))
            {
                renderChildIndex = (renderChildIndex + 1) % count;
            }

            y += navH + spacing;
            RefreshRenderPreview(activeObj);

            float previewH = Mathf.Max(40f, availableH - navH - footerH - spacing * 2f);
            Rect previewRect = new Rect(x, y, w, previewH);
            EditorGUI.DrawRect(previewRect, new Color(0.15f, 0.15f, 0.15f, 1f));

            if (renderPreviewTex != null)
            {
                float aspect = (float)renderPreviewTex.width / Mathf.Max(1, renderPreviewTex.height);
                Rect fitted = FitRectToAspect(previewRect, aspect);
                GUI.DrawTexture(fitted, renderPreviewTex, ScaleMode.ScaleToFit, true);
            }

            DrawGuidesOverlay(previewRect);
            DrawInsideRenderButtons(previewRect);

            GUI.Label(
                new Rect(x, previewRect.yMax + spacing, w, footerH),
                $"Output Size: {settings.width} x {settings.height}",
                EditorStyles.miniLabel);
        }

        private void DrawEnhanceSectionPreview(float x, float y, float w, float availableH)
        {
            if (customImagePaths.Count == 0)
            {
                EditorGUI.HelpBox(new Rect(x, y, w, 42f), "Add any images (Add File / Add Folder) to preview outlines and shadows.", MessageType.Info);
                return;
            }

            enhanceImageIndex = Mathf.Clamp(enhanceImageIndex, 0, customImagePaths.Count - 1);
            string currentPath = customImagePaths[enhanceImageIndex];

            const float navH = 20f;
            const float footerH = 18f;
            const float spacing = 4f;

            if (GUI.Button(new Rect(x, y, 58f, navH), "< Prev"))
            {
                enhanceImageIndex = (enhanceImageIndex - 1 + customImagePaths.Count) % customImagePaths.Count;
                currentPath = customImagePaths[enhanceImageIndex];
            }

            GUI.Label(
                new Rect(x + 62f, y, Mathf.Max(20f, w - 124f), navH),
                $"{enhanceImageIndex + 1} / {customImagePaths.Count}: {Path.GetFileName(currentPath)}",
                EditorStyles.centeredGreyMiniLabel);

            if (GUI.Button(new Rect(x + w - 58f, y, 58f, navH), "Next >"))
            {
                enhanceImageIndex = (enhanceImageIndex + 1) % customImagePaths.Count;
                currentPath = customImagePaths[enhanceImageIndex];
            }

            y += navH + spacing;
            RefreshEnhancePreview(currentPath);

            float previewH = Mathf.Max(40f, availableH - navH - footerH - spacing * 2f);
            Rect previewRect = new Rect(x, y, w, previewH);
            EditorGUI.DrawRect(previewRect, new Color(0.15f, 0.15f, 0.15f, 1f));

            if (enhancePreviewTex != null)
            {
                float aspect = (float)enhancePreviewTex.width / Mathf.Max(1, enhancePreviewTex.height);
                Rect fitted = FitRectToAspect(previewRect, aspect);
                GUI.DrawTexture(fitted, enhancePreviewTex, ScaleMode.ScaleToFit, true);
            }

            DrawGuidesOverlay(previewRect);
            DrawInsideRenderButtons(previewRect);

            GUI.Label(
                new Rect(x, previewRect.yMax + spacing, w, footerH),
                $"Source: {currentPath}",
                EditorStyles.miniLabel);
        }

        private void DrawGuidesOverlay(Rect previewRect)
        {
            Color axisColor = new Color(0.35f, 0.75f, 1f, 0.45f);
            Color crosshairColor = new Color(1f, 0.85f, 0.25f, 0.85f);
            Color frameColor = new Color(0.25f, 0.85f, 0.55f, 0.9f);

            float cx = previewRect.center.x;
            float cy = previewRect.center.y;

            if (showVerticalAxis)
            {
                EditorGUI.DrawRect(new Rect(cx, previewRect.y, 1f, previewRect.height), axisColor);
            }

            if (showHorizontalAxis)
            {
                EditorGUI.DrawRect(new Rect(previewRect.x, cy, previewRect.width, 1f), axisColor);
            }

            if (showCenterCrosshair)
            {
                const float arm = 10f;
                EditorGUI.DrawRect(new Rect(cx - arm, cy, arm * 2f + 1f, 1.5f), crosshairColor);
                EditorGUI.DrawRect(new Rect(cx, cy - arm, 1.5f, arm * 2f + 1f), crosshairColor);
            }

            if (showAspectFrame)
            {
                int w = Mathf.Max(1, settings.width);
                int h = Mathf.Max(1, settings.height);
                float targetAspect = (float)w / h;
                Rect frameRect = FitRectToAspect(previewRect, targetAspect);

                EditorGUI.DrawRect(new Rect(frameRect.x, frameRect.y, frameRect.width, 1.5f), frameColor);
                EditorGUI.DrawRect(new Rect(frameRect.x, frameRect.yMax - 1.5f, frameRect.width, 1.5f), frameColor);
                EditorGUI.DrawRect(new Rect(frameRect.x, frameRect.y, 1.5f, frameRect.height), frameColor);
                EditorGUI.DrawRect(new Rect(frameRect.xMax - 1.5f, frameRect.y, 1.5f, frameRect.height), frameColor);
            }
        }

        private void RefreshRenderPreview(GameObject targetChild)
        {
            int pw = Mathf.Clamp(settings.width > 0 ? settings.width : 384, 64, 384);
            int ph = Mathf.Clamp(settings.height > 0 ? settings.height : 384, 64, 384);

            string sig = BuildRenderSignature(targetChild, pw, ph);
            if (renderPreviewTex != null && sig == lastRenderSignature)
            {
                return;
            }

            ClearRenderPreview();
            lastRenderSignature = sig;

            Transform parentTransform = settings.targetParent.transform;
            int total = parentTransform.childCount;
            bool[] states = new bool[total];
            for (int i = 0; i < total; i++)
            {
                GameObject c = parentTransform.GetChild(i).gameObject;
                states[i] = c.activeSelf;
                c.SetActive(c == targetChild);
            }

            try
            {
                renderPreviewTex = generatorService.RenderBaseIconToTexture(settings, targetChild, pw, ph);
            }
            finally
            {
                for (int i = 0; i < total; i++)
                {
                    parentTransform.GetChild(i).gameObject.SetActive(states[i]);
                }
            }
        }

        private void RefreshEnhancePreview(string imagePath)
        {
            string sig = BuildEnhanceSignature(imagePath);
            if (enhancePreviewTex != null && sig == lastEnhanceSignature)
            {
                return;
            }

            ClearEnhancePreview();
            lastEnhanceSignature = sig;

            Texture2D srcTex = generatorService.LoadImageFromPath(imagePath, 384);
            if (srcTex == null)
            {
                return;
            }

            enhancePreviewTex = postProcessor.ProcessTexture(srcTex, settings, false);
            DestroyImmediate(srcTex);
        }

        private string BuildRenderSignature(GameObject targetChild, int w, int h)
        {
            StringBuilder sb = new StringBuilder(160);
            sb.Append(targetChild.GetInstanceID()).Append('|')
              .Append(w).Append('x').Append(h).Append('|')
              .Append((int)settings.backgroundMode).Append('|')
              .Append(settings.backgroundColor).Append('|')
              .Append(settings.boundsPadding).Append('|')
              .Append(settings.objectRotation).Append('|')
              .Append(settings.cameraOffset).Append('|')
              .Append(settings.distanceMultiplier).Append('|')
              .Append(settings.hue).Append('|')
              .Append(settings.saturation).Append('|')
              .Append(settings.value).Append('|')
              .Append(settings.contrast);
            return sb.ToString();
        }

        private string BuildEnhanceSignature(string imagePath)
        {
            StringBuilder sb = new StringBuilder(192);
            sb.Append(imagePath).Append('|');
            for (int i = 0; i < settings.outlines.Count; i++)
            {
                OutlineLayer o = settings.outlines[i];
                sb.Append('O').Append(o.color).Append(o.thickness).Append(o.offset).Append(';');
            }
            for (int i = 0; i < settings.shadows.Count; i++)
            {
                ShadowLayer s = settings.shadows[i];
                sb.Append('S').Append(s.color).Append(s.offset).Append(s.softness).Append(';');
            }
            return sb.ToString();
        }

        private void ClearRenderPreview()
        {
            lastRenderSignature = null;
            if (renderPreviewTex != null)
            {
                DestroyImmediate(renderPreviewTex);
                renderPreviewTex = null;
            }
        }

        private void ClearEnhancePreview()
        {
            lastEnhanceSignature = null;
            if (enhancePreviewTex != null)
            {
                DestroyImmediate(enhancePreviewTex);
                enhancePreviewTex = null;
            }
        }

        private void ExecuteRenderBaseIcons()
        {
            if (settings.targetParent == null || settings.renderCamera == null)
            {
                EditorUtility.DisplayDialog("Error", "Assign Target Parent and Render Camera!", "OK");
                return;
            }

            if (string.IsNullOrEmpty(settings.saveFolderPath))
            {
                EditorUtility.DisplayDialog("Error", "Select a valid folder path!", "OK");
                return;
            }

            if (settings.width <= 0 || settings.height <= 0)
            {
                EditorUtility.DisplayDialog("Error", "Width and Height must be greater than zero!", "OK");
                return;
            }

            int count = generatorService.RenderAllBaseIcons(settings);
            string abs = IconGeneratorService.ResolveOutputDirectory(settings.saveFolderPath);
            EditorUtility.DisplayDialog("Done", $"Rendered {count} icons to:\n{abs}", "OK");
        }

        private void ExecuteEnhanceImages()
        {
            if (customImagePaths.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "Add at least one image first!", "OK");
                return;
            }

            if (string.IsNullOrEmpty(enhanceSaveFolder))
            {
                EditorUtility.DisplayDialog("Error", "Select a valid save folder!", "OK");
                return;
            }

            int count = generatorService.EnhanceImages(customImagePaths, enhanceSaveFolder, settings, postProcessor);
            string abs = IconGeneratorService.ResolveOutputDirectory(enhanceSaveFolder);
            EditorUtility.DisplayDialog("Done", $"Saved {count} enhanced images to:\n{abs}", "OK");
        }

        private static string ToProjectRelativeOrAbsolute(string selectedPath)
        {
            if (selectedPath.StartsWith(Application.dataPath))
            {
                return "Assets" + selectedPath.Substring(Application.dataPath.Length);
            }
            return selectedPath;
        }

        private static Rect FitRectToAspect(Rect container, float targetAspect)
        {
            if (container.width <= 0f || container.height <= 0f || targetAspect <= 0f)
            {
                return container;
            }

            float containerAspect = container.width / container.height;
            if (containerAspect > targetAspect)
            {
                float newWidth = container.height * targetAspect;
                float x = container.x + (container.width - newWidth) * 0.5f;
                return new Rect(x, container.y, newWidth, container.height);
            }

            float newHeight = container.width / targetAspect;
            float y = container.y + (container.height - newHeight) * 0.5f;
            return new Rect(container.x, y, container.width, newHeight);
        }
    }
}