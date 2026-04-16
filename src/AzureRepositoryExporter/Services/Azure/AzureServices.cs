using AzureRepositoryExporter.Services.Azure.Models;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AzureRepositoryExporter.Services.Azure;

public class AzureServices
{
    private readonly AzureConfig Config;
    private readonly IHttpClientFactory _httpClientFactory;

    public AzureServices(AzureConfig config, IHttpClientFactory httpClientFactory)
    {
        Config = config;
        _httpClientFactory = httpClientFactory;
    }

    public async IAsyncEnumerable<AzureRepository> ListRepositoriesAsync()
    {
        // Azure DevOps REST API endpoint for listing repositories
        var url = $"https://dev.azure.com/{Config.Organization}/{Config.Project}/_apis/git/repositories?api-version=7.1";

        var httpClient = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($":{Config.PAT}")));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(content);

        if (jsonDocument.RootElement.TryGetProperty("value", out var repositories))
        {
            foreach (var repo in repositories.EnumerateArray())
            {
                var id = repo.GetProperty("id").GetString() ?? string.Empty;
                var name = repo.GetProperty("name").GetString() ?? string.Empty;
                var webUrl = repo.GetProperty("webUrl").GetString() ?? string.Empty;

                yield return new AzureRepository(webUrl, name, id);
            }
        }
    }

    public async IAsyncEnumerable<AzureRepositoryFile> ListProjectFilesAsync(AzureRepository repository)
    {
        // Azure DevOps REST API endpoint for getting repository items (tree structure)
        // Using the default branch by getting items recursively
        var url = $"https://dev.azure.com/{Config.Organization}/{Config.Project}/_apis/git/repositories/{repository.AzureId}/items?recursionLevel=Full&api-version=7.1";

        var httpClient = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($":{Config.PAT}")));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(content);

        if (jsonDocument.RootElement.TryGetProperty("value", out var items))
        {
            foreach (var item in items.EnumerateArray())
            {
                // Check if it's a file (not a folder) and has .csproj extension
                if (item.TryGetProperty("gitObjectType", out var objectType) &&
                    objectType.GetString() == "blob" &&
                    item.TryGetProperty("path", out var pathElement))
                {
                    var path = pathElement.GetString() ?? string.Empty;
                    if (path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                    {
                        var name = Path.GetFileName(path);
                        var itemUrl = item.GetProperty("url").GetString() ?? string.Empty;
                        var objectId = item.GetProperty("objectId").GetString() ?? string.Empty;

                        yield return new AzureRepositoryFile(
                            itemUrl,
                            name,
                            path,
                            repository.AzureId,
                            objectId
                        );
                    }
                }
            }
        }
    }

    public async Task<string> DownloadFileContentAsync(AzureRepositoryFile file)
    {
        // Azure DevOps REST API endpoint for getting file content
        // Using the blob endpoint with the objectId to download the file content
        var url = $"https://dev.azure.com/{Config.Organization}/{Config.Project}/_apis/git/repositories/{file.RepositoryId}/blobs/{file.ObjectId}?api-version=7.1";

        var httpClient = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($":{Config.PAT}")));
        // Request plain text to get raw file content instead of JSON metadata
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain"));

        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        return content;
    }
}