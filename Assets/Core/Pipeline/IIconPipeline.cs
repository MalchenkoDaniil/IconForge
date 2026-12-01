using IconForge.Data;
using IconForge.Imaging;

namespace IconForge.Pipeline
{
    public interface IIconPipeline
    {
        PixelBuffer Process(IconFrame frame, IconStyleSettings style);
    }
}
