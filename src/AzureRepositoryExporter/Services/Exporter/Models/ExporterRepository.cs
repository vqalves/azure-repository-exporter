using AzureRepositoryExporter.Services.Azure.Models;

public class ExporterRepository
{
    public AzureRepository AzureRepository { get; init; }
    public List<ExporterProjectFile>? ProjectFiles { get; set; }

    public ExporterRepository(AzureRepository azureRepository)
    {
        AzureRepository = azureRepository;
        ProjectFiles = null;
    }
}