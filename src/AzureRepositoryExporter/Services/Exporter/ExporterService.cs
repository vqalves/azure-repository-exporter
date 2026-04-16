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
    private readonly ExporterProjectFileParser Parser;

    public ExporterService(ExporterConfig exporterConfig, AzureServices azureServices, ILogger<ExporterService> logger)
    {
        ExporterConfig = exporterConfig;
        AzureServices = azureServices;
        Logger = logger;
        Parser = new ExporterProjectFileParser();
    }

    private string GenerateFileName(AzureRepositoryFile file)
    {
        var originalNameWithoutExtension = Path.GetFileNameWithoutExtension(file.Name);
        var guid = Guid.NewGuid().ToString("n");
        return $"{originalNameWithoutExtension}_{guid}.csproj";
    }

    public async Task ExportAllProjectFiles()
    {
        var databasePath = GenerateDatabasePath();
        var projectFilesFolderPath = Path.Combine(ExporterConfig.CacheFolderPath, "project-files");

        // Ensure directories exist
        Directory.CreateDirectory(ExporterConfig.CacheFolderPath);
        Directory.CreateDirectory(projectFilesFolderPath);

        // Load or create database
        var repositories = await LoadRepositoriesAsync(databasePath);

        await ListProjectFilesAsync(databasePath, repositories);
        await DownloadProjectFilesAsync(projectFilesFolderPath, repositories);
        await ExtractProjectFileDataAsync(repositories, projectFilesFolderPath, databasePath);

        Logger.LogInformation("Export completed successfully");
    }

    private string GenerateDatabasePath()
    {
        return Path.Combine(ExporterConfig.CacheFolderPath, "repositories.json");
    }

    public async Task<List<ExporterRepository>> LoadRepositoriesAsync()
    {
        return await LoadRepositoriesAsync(GenerateDatabasePath());
    }

    private async Task<List<ExporterRepository>> LoadRepositoriesAsync(string databasePath)
    {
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

        return repositories;
    }

    private async Task ListProjectFilesAsync(string databasePath, List<ExporterRepository> repositories)
    {
        // Process each repository to get project files
        var repositoriesNeedingFetch = repositories.Where(r => r.ProjectFiles == null).ToList();
        var currentRepoIndex = 0;
        foreach (var repository in repositoriesNeedingFetch)
        {
            currentRepoIndex++;
            Logger.LogInformation("Fetching project files for repository {CurrentIndex} of {TotalCount}: {RepositoryName}",
                currentRepoIndex, repositoriesNeedingFetch.Count, repository.AzureRepository.Name);

            try
            {
                repository.ProjectFiles = await AzureServices
                    .ListProjectFilesAsync(repository.AzureRepository)
                    .Select(x => new ExporterProjectFile(x, GenerateFileName(x)))
                    .ToListAsync();
            }
            catch(HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                Logger.LogWarning("Skipping {RepositoryName} for HTTP 404", repository.AzureRepository.Name);
                // Skip
            }

            await SaveDatabaseAsync(databasePath, repositories);
        }
    }

    private async Task DownloadProjectFilesAsync(string projectFilesFolderPath, List<ExporterRepository> repositories)
    {
        var filesToDownload = repositories
                    .Where(r => r.ProjectFiles != null)
                    .SelectMany(r => r.ProjectFiles!)
                    .Select(pf => Path.Combine(projectFilesFolderPath, pf.LocalFileName))
                    .Where(fullPath => !File.Exists(fullPath))
                    .ToList();

        var totalFilesToDownload = filesToDownload.Count;
        var currentFileIndex = 0;

        foreach (var repository in repositories)
        {
            if (repository.ProjectFiles == null)
                continue;

            foreach (var projectFile in repository.ProjectFiles)
            {
                var localFilePath = Path.Combine(projectFilesFolderPath, projectFile.LocalFileName);

                if (!File.Exists(localFilePath))
                {
                    currentFileIndex++;
                    Logger.LogInformation("Downloading file {CurrentIndex} of {TotalCount}: {FileName} from {RepositoryName}",
                        currentFileIndex, totalFilesToDownload, projectFile.AzureRepositoryFile.Name, repository.AzureRepository.Name);

                    var fileContent = await AzureServices.DownloadFileContentAsync(projectFile.AzureRepositoryFile);
                    await File.WriteAllTextAsync(localFilePath, fileContent);

                    Logger.LogInformation("Saved file to: {LocalFilePath}", localFilePath);
                }
            }
        }
    }

    private async Task ExtractProjectFileDataAsync(List<ExporterRepository> repositories, string projectFilesFolderPath, string databasePath)
    {
        const int SaveInterval = 10; // Save every 10 files
        var processedCount = 0;
        var totalFilesToProcess = repositories
            .Where(r => r.ProjectFiles != null)
            .SelectMany(r => r.ProjectFiles!)
            .Count(pf => pf.ExportedData == null);

        Logger.LogInformation("Extracting data from {TotalCount} project files", totalFilesToProcess);

        foreach (var repository in repositories)
        {
            if (repository.ProjectFiles == null)
                continue;

            foreach (var projectFile in repository.ProjectFiles)
            {
                if (projectFile.ExportedData != null)
                    continue; // Already processed

                var localFilePath = Path.Combine(projectFilesFolderPath, projectFile.LocalFileName);

                if (!File.Exists(localFilePath))
                    continue;

                processedCount++;
                Logger.LogInformation("Processing file {CurrentIndex} of {TotalCount}: {FileName}",
                    processedCount, totalFilesToProcess, projectFile.LocalFileName);

                var fileContent = await File.ReadAllTextAsync(localFilePath);
                projectFile.ExportedData = Parser.Parse(fileContent);

                // Periodic save
                if (processedCount % SaveInterval == 0)
                    await SaveDatabaseAsync(databasePath, repositories);
            }
        }

        // Final save
        await SaveDatabaseAsync(databasePath, repositories);
        Logger.LogInformation("All project file data extracted and saved");
    }

    public async Task SaveDatabaseAsync(List<ExporterRepository> repositories)
    {
        var databasePath = GenerateDatabasePath();
        await SaveDatabaseAsync(databasePath, repositories);
    }

    private async Task SaveDatabaseAsync(string databasePath, List<ExporterRepository> repositories)
    {
        var options = new JsonSerializerOptions { WriteIndented = false };
        var json = JsonSerializer.Serialize(repositories, options);

        // Write to temporary file in the same directory
        var tempFilePath = $"{databasePath}.tmp";
        await File.WriteAllTextAsync(tempFilePath, json);

        // Delete old file if it exists
        if (File.Exists(databasePath))
            File.Delete(databasePath);

        // Rename temp file to target name
        File.Move(tempFilePath, databasePath);

        // Logger.LogInformation("Database saved to {DatabasePath}", databasePath);
    }
}