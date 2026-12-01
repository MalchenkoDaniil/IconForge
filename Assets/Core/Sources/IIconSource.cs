using IconForge.Data;
using IconForge.Pipeline;

namespace IconForge.Sources
{
    public interface IIconSource
    {
        int Count { get; }

        string GetDisplayName(int index);

        bool TryValidate(out string error);

        IconFrame Acquire(int index, int maxSize, IconStyleSettings style);

        void Invalidate();
    }
}
