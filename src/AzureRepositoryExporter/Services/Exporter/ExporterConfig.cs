public class ExporterConfig
{
    public string CacheFolderPath { get; init; }

    public ExporterConfig(string cacheFolderPath)
    {
        CacheFolderPath = cacheFolderPath;
    }
}