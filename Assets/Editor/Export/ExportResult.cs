namespace IconForge.Editor
{
    public readonly struct ExportResult
    {
        public int Exported { get; }
        public int Skipped { get; }
        public bool Cancelled { get; }
        public string OutputDirectory { get; }

        public ExportResult(int exported, int skipped, bool cancelled, string outputDirectory)
        {
            Exported = exported;
            Skipped = skipped;
            Cancelled = cancelled;
            OutputDirectory = outputDirectory;
        }
    }
}
