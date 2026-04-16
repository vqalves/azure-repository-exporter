namespace AzureRepositoryExporter.Services.Azure.Models;

public class AzureRepositoryFile
{
    public string Url { get; init; }
    public string Name { get; init; }
    public string Path { get; init; }
    public string RepositoryId { get; init; }
    public string ObjectId { get; init; }

    public AzureRepositoryFile(string url, string name, string path, string repositoryId, string objectId)
    {
        Url = url;
        Name = name;
        Path = path;
        RepositoryId = repositoryId;
        ObjectId = objectId;
    }
}