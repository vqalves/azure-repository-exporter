using AzureRepositoryExporter.Services.Azure.Models;

public class ExporterProjectFile
{
    public AzureRepositoryFile AzureRepositoryFile { get; init; }
    public string LocalFileName { get; init; }
    public ExporterProjectFileData? ExportedData { get; set; }

    public ExporterProjectFile(AzureRepositoryFile azureRepositoryFile, string localFileName)
    {
        AzureRepositoryFile = azureRepositoryFile;
        LocalFileName = localFileName;
        ExportedData = null;
    }
}