namespace IconForge.Effects
{
    public interface IImageEffect
    {
        bool Enabled { get; }

        void Apply(EffectContext context);
    }
}
