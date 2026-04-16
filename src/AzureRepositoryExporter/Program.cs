using AzureRepositoryExporter.Services.Azure;
using AzureRepositoryExporter.Services.Azure.Models;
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

// Build the service provider
var serviceProvider = services.BuildServiceProvider();

// Example usage: Get AzureServices from DI container
var exporterService = serviceProvider.GetRequiredService<ExporterService>();
await exporterService.ExportAllProjectFiles();

Console.WriteLine("Azure Repository Exporter initialized with DI container");
