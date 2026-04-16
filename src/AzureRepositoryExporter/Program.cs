using AzureRepositoryExporter.Services.Azure;
using AzureRepositoryExporter.Services.Azure.Models;
using AzureRepositoryExporter.Services.Exporter;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Setup dependency injection container
var services = new ServiceCollection();

var configs = new ConfigurationBuilder(
    globalPath: "settings.json",
    localPath: "settings.local.json"
);

// Add logging configuration
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);

    // Filter out HttpClient logs
    builder.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
});

// Add HttpClient factory support
services.AddHttpClient();

services.AddSingleton(configs.GetAzureConfig());
services.AddSingleton<AzureServices>();

services.AddSingleton(configs.GetExporterConfig());
services.AddSingleton<ExporterService>();
services.AddSingleton<ExporterReport>();

// Build the service provider
var serviceProvider = services.BuildServiceProvider();

// Example usage: Get AzureServices from DI container
var exporterService = serviceProvider.GetRequiredService<ExporterService>();
var exporterReport = serviceProvider.GetRequiredService<ExporterReport>();

// Eliminate exported data
/*
{
    var repos = await exporterService.LoadRepositoriesAsync();
    foreach(var repo in repos.Where(x => x.ProjectFiles != null))
        foreach(var file in repo.ProjectFiles!.Where(x => x.ExportedData != null))
            file.ExportedData = null;

    await exporterService.SaveDatabaseAsync(repos);
}
*/

await exporterService.ExportAllProjectFiles();

var repos = await exporterService.LoadRepositoriesAsync();
exporterReport.GenerateCsv(repos);

Console.WriteLine("Azure Repository Exporter initialized with DI container");
