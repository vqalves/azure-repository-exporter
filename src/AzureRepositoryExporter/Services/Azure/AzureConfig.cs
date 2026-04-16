public class AzureConfig
{
    public string Organization { get; init; }
    public string Project { get; init; }
    public string PAT { get; init; }

    public AzureConfig(string organization, string project, string pAT)
    {
        Organization = organization;
        Project = project;
        PAT = pAT;
    }
}