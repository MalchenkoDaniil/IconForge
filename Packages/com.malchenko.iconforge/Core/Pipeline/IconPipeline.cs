using System.Collections.Generic;
using IconForge.Data;
using IconForge.Effects;
using IconForge.Imaging;

namespace IconForge.Pipeline
{
    public class IconPipeline : IIconPipeline
    {
        public PixelBuffer Process(IconFrame frame, IconStyleSettings style)
        {
            if (!frame.IsValid || style == null)
            {
                return null;
            }

            var source = frame.Pixels.Clone();
            ColorAdjuster.Apply(source, style.Grade);

            var context = new EffectContext(source, frame.Scale);
            ApplyEffects(context, style.Effects);

            var result = context.Compose();
            BackgroundCompositor.Apply(result, style.Background);
            return result;
        }

        private static void ApplyEffects(EffectContext context, IReadOnlyList<ImageEffect> effects)
        {
            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];

                if (effect == null || !effect.Enabled)
                {
                    continue;
                }

                effect.Apply(context);
            }
        }
    }
}
