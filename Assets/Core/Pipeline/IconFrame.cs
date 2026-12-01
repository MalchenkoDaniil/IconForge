using IconForge.Imaging;

namespace IconForge.Pipeline
{
    public readonly struct IconFrame
    {
        public static readonly IconFrame Empty = new IconFrame(null, 1f);

        public PixelBuffer Pixels { get; }
        public float Scale { get; }

        public bool IsValid => Pixels != null;

        public IconFrame(PixelBuffer pixels, float scale)
        {
            Pixels = pixels;
            Scale = scale;
        }
    }
}
