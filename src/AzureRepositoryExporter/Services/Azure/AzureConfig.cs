public class AzureConfig
{
    public string Organization { get; init; }
    public string Project { get; init; }
    public string PAT { get; init; }

    public AzureConfig(string organization, string project, string pat)
    {
        Organization = organization;
        Project = project;
        PAT = pat;
    }
}