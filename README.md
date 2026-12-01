# IconForge

Unity Editor tool that renders scene objects or existing images into PNG icons, with color grading, outline, shadow and background options.

<img width="1466" height="755" alt="Снимок экрана — 2026-12-01 в 16 07 35" src="https://github.com/user-attachments/assets/ee54af22-1704-4653-a9e3-dc5c3b5ec970" />

## Features

- Two sources: render child objects of a scene object, or process image files (PNG / JPG)
- Automatic camera framing for perspective and orthographic cameras, with margin and camera offset
- MSAA, custom canvas size, transparent / solid / gradient background
- Color grading: hue, saturation, value, contrast
- Effect stack: outline and shadow, reorderable and toggleable per effect
- Live preview with checkerboard background, guides and before/after toggle
- Presets stored as ScriptableObject assets
- Batch export with progress bar, file name templates and collision policy
- Optional automatic Sprite import settings for exported files
- Extensible: a new effect is a single class

## Requirements

- Unity 6000.3 or newer

## Installation

Open **Window → Package Manager → + → Add package from git URL** and paste:

```
https://github.com/MalchenkoDaniil/IconForge.git?path=/Packages/com.malchenko.iconforge
```

Git must be installed on your machine.

## Quick start

Open the window via **Tools → IconForge**.

### Scene Objects

1. Put the objects you want to render as children of one parent object in the scene.
2. Assign the parent to **Target Parent** and a camera to **Render Camera**.
3. Adjust **Canvas**, **Framing**, **Color Grade**, **Background** and **Effects**.
4. Use `<` `>` (or the left / right arrow keys) to browse objects in the preview.
5. Choose an output folder and press **Render Icons**.

Only one child is visible at a time during rendering. Camera, object rotation and active states are restored afterwards.

### Image Files

1. Switch to the **Image Files** tab.
2. Add images with **+ File**, **+ Folder**, or drag and drop them into the list.
3. Configure color grade, background and effects.
4. Press **Save Enhanced Images**.

Supported formats: PNG, JPG, JPEG.

## Settings

| Section | Description |
|---|---|
| Canvas | Output size and anti-aliasing (scene mode) |
| Framing | **Margin**: 0 is a tight fit, negative values zoom in, positive values add space. **Camera Offset** is in camera space: X / Y shift the frame, Z moves the camera along the view direction. **Object Rotation** can replace or add to the original rotation |
| Color Grade | Hue, saturation, value, contrast |
| Background | Transparent, solid color or vertical gradient |
| Effects | Ordered stack, the first effect is drawn at the bottom |
| Export | Folder, file name template (`{name}`, `{index}`), name collision policy, optional Sprite import |

Effect and grade values are applied relative to image size, so the preview matches the final result.

## Presets

Create a preset with **Create → IconForge → Preset**, or press **New** in the window toolbar. Use **Load** and **Save** to apply or store the current style. Presets contain style settings only (canvas, framing, grade, background, effects), not scene references.

## Adding a custom effect

Create a serializable class derived from `ImageEffect`. It appears automatically in the **Add** menu of the effect list, is saved in presets and gets an inspector for its serialized fields.

```csharp
using System;
using IconForge.Effects;
using UnityEngine;

[Serializable]
public class GlowEffect : ImageEffect
{
    [SerializeField] private Color _color = Color.yellow;
    [SerializeField, Range(0f, 64f)] private float _radius = 12f;

    public override void Apply(EffectContext context)
    {
        var radius = context.ToPixels(_radius);
    }
}
```

`EffectContext` provides the source image, the canvas to draw underneath it, and a scale factor for pixel values.

## Notes

- The package is Editor-only.
- Meshes with Read/Write disabled are framed by their bounding box instead of exact vertices.
- Skinned meshes are framed by their renderer bounds.
