using AzureRepositoryExporter.Services.Azure.Models;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace AzureRepositoryExporter.Services.Azure;

public class ExporterService
{
    private readonly ExporterConfig ExporterConfig;
    private readonly AzureServices AzureServices;
    private readonly ILogger<ExporterService> Logger;

    public ExporterService(ExporterConfig exporterConfig, AzureServices azureServices, ILogger<ExporterService> logger)
    {
        ExporterConfig = exporterConfig;
        AzureServices = azureServices;
        Logger = logger;
    }

    public async Task ExportAllProjectFiles()
    {
        var databasePath = Path.Combine(ExporterConfig.CacheFolderPath, "repositories.json");
        var projectFilesFolderPath = Path.Combine(ExporterConfig.CacheFolderPath, "project-files");

        // Ensure directories exist
        Directory.CreateDirectory(ExporterConfig.CacheFolderPath);
        Directory.CreateDirectory(projectFilesFolderPath);

        // Load or create database
        List<ExporterRepository> repositories;
        if (File.Exists(databasePath))
        {
            Logger.LogInformation("Loading existing database from {DatabasePath}", databasePath);
            var json = await File.ReadAllTextAsync(databasePath);
            repositories = JsonSerializer.Deserialize<List<ExporterRepository>>(json) ?? new List<ExporterRepository>();
        }
        else
        {
            Logger.LogInformation("Database not found, fetching repositories from Azure DevOps");

            repositories = await AzureServices
                .ListRepositoriesAsync()
                .Select(x => new ExporterRepository(x))
                .ToListAsync();

            await SaveDatabaseAsync(databasePath, repositories);
            Logger.LogInformation("Repositories downloaded and saved");
        }

        // Process each repository to get project files
        foreach (var repository in repositories)
        {
            if (repository.ProjectFiles == null)
            {
                Logger.LogInformation("Fetching project files for repository: {RepositoryName}", repository.AzureRepository.Name);

                repository.ProjectFiles = await AzureServices
                    .ListProjectFilesAsync(repository.AzureRepository)
                    .Select(x => new ExporterProjectFile(x))
                    .ToListAsync();

                await SaveDatabaseAsync(databasePath, repositories);
            }
        }

        // Download project files
        foreach (var repository in repositories)
        {
            if (repository.ProjectFiles == null)
                continue;

            foreach (var projectFile in repository.ProjectFiles)
            {
                if (string.IsNullOrEmpty(projectFile.LocalFilePath))
                {
                    Logger.LogInformation("Downloading file: {FileName} from {RepositoryName}",
                        projectFile.AzureRepositoryFile.Name, repository.AzureRepository.Name);

                    var fileContent = await AzureServices.DownloadFileContentAsync(projectFile.AzureRepositoryFile);

                    // Generate filename: {originalFileName}_{guid}.csproj
                    var originalNameWithoutExtension = Path.GetFileNameWithoutExtension(projectFile.AzureRepositoryFile.Name);
                    var guid = Guid.NewGuid().ToString("n");
                    var localFileName = $"{originalNameWithoutExtension}_{guid}.csproj";
                    var localFilePath = Path.Combine(projectFilesFolderPath, localFileName);

                    await File.WriteAllTextAsync(localFilePath, fileContent);
                    projectFile.LocalFilePath = localFilePath;

                    Logger.LogInformation("Saved file to: {LocalFilePath}", localFilePath);
                    await SaveDatabaseAsync(databasePath, repositories);
                }
            }
        }

        Logger.LogInformation("Export completed successfully");
    }

    private async Task SaveDatabaseAsync(string databasePath, List<ExporterRepository> repositories)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(repositories, options);
        await File.WriteAllTextAsync(databasePath, json);
        Logger.LogInformation("Database saved to {DatabasePath}", databasePath);
    }
}