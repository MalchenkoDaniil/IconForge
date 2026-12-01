using IconForge.Data;
using IconForge.Sources;

namespace IconForge.Editor
{
    public interface IIconExporter
    {
        ExportResult Export(IIconSource source, IconStyleSettings style, ExportSettings settings, IconSourceType sourceType);
    }
}
