using System.Text.Json;

public class ConfigurationBuilder
{
    private Dictionary<string, string> GlobalConfig;
    private Dictionary<string, string>? LocalConfig;

    public ConfigurationBuilder(string globalPath, string? localPath)
    {
        var globalConfigContent = File.ReadAllText(globalPath);
        GlobalConfig = JsonSerializer.Deserialize<Dictionary<string, string>>(globalConfigContent)!;

        if(File.Exists(localPath))
        {
            var localConfigContent = File.ReadAllText(localPath);
            LocalConfig = JsonSerializer.Deserialize<Dictionary<string, string>>(localConfigContent);
        }
    }

    private string GetValue(string key)
    {
        if(LocalConfig?.TryGetValue(key, out var value) == true)
            return value;

        return GlobalConfig[key];
    }

    public AzureConfig GetAzureConfig()
    {
        return new AzureConfig(
            organization: GetValue("AzureDevOpsOrganization"),
            project: GetValue("AzureDevOpsProject"),
            pAT: GetValue("AzureDevOpsPAT")
        );
    }

    public ExporterConfig GetExporterConfig()
    {
        return new ExporterConfig(
            cacheFolderPath: GetValue("CacheFolder")
        );
    }
}