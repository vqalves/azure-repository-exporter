namespace AzureRepositoryExporter.Services.Azure.Models;

public class AzureRepository
{
    public string Url { get; init; }
    public string AzureId { get; init; }
    public string Name { get; init; }

    public AzureRepository(string url, string name, string azureId)
    {
        Url = url;
        Name = name;
        AzureId = azureId;
    }
}