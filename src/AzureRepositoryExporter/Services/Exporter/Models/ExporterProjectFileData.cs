using AzureRepositoryExporter.Services.Azure.Models;

public class ExporterProjectFileData
{
    public string? DotnetFrameworkVersion { get; set; }
    public List<ExporterProjectLibraryData>? ReferencedLibraries { get; set; }
}