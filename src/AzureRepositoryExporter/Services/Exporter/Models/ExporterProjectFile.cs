using AzureRepositoryExporter.Services.Azure.Models;

public class ExporterProjectFile
{
    public AzureRepositoryFile AzureRepositoryFile { get; init; }
    public string? LocalFilePath { get; set; }
    public ExporterProjectFileData? ExportedData { get; set; }

    public ExporterProjectFile(AzureRepositoryFile azureRepositoryFile)
    {
        AzureRepositoryFile = azureRepositoryFile;
        LocalFilePath = null;
        ExportedData = null;
    }
}