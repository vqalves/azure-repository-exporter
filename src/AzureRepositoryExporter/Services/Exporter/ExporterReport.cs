using System.Text;

namespace AzureRepositoryExporter.Services.Exporter;

public class ExporterReport
{
    private readonly ExporterConfig _config;

    public ExporterReport(ExporterConfig config)
    {
        _config = config;
    }

    public void GenerateCsv(List<ExporterRepository> repositories)
    {
        var outputPath = Path.Combine(_config.CacheFolderPath, "report.csv");

        var csv = new StringBuilder();

        // CSV Header
        csv.AppendLine("Nome do repositório,URL do repositório,Nome do arquivo de projeto,URL do arquivo de projeto,Versão do .NET Framework,Nome da library dependência,Versão da library dependência");

        foreach (var repository in repositories)
        {
            var repoName = EscapeCsvField(repository.AzureRepository.Name);
            var repoUrl = EscapeCsvField(repository.AzureRepository.Url);

            // If no project files, write a row with just repository info
            if (repository.ProjectFiles == null || !repository.ProjectFiles.Any())
            {
                csv.AppendLine($"{repoName},{repoUrl},,,,,");
                continue;
            }

            foreach (var projectFile in repository.ProjectFiles)
            {
                var projectFileName = EscapeCsvField(projectFile.AzureRepositoryFile.Name);
                var projectFileUrl = EscapeCsvField(projectFile.AzureRepositoryFile.Url);

                // If no exported data, write a row with repository and project file info
                if (projectFile.ExportedData == null)
                {
                    csv.AppendLine($"{repoName},{repoUrl},{projectFileName},{projectFileUrl},,,");
                    continue;
                }

                var dotnetVersion = EscapeCsvField(projectFile.ExportedData.DotnetFrameworkVersion ?? "");

                // If no libraries, write a row with all project info but no library info
                if (projectFile.ExportedData.ReferencedLibraries == null || !projectFile.ExportedData.ReferencedLibraries.Any())
                {
                    csv.AppendLine($"{repoName},{repoUrl},{projectFileName},{projectFileUrl},{dotnetVersion},,");
                    continue;
                }

                // Write a row for each library
                foreach (var library in projectFile.ExportedData.ReferencedLibraries)
                {
                    var libraryName = EscapeCsvField(library.Name ?? "");
                    var libraryVersion = EscapeCsvField(library.Version ?? "");

                    csv.AppendLine($"{repoName},{repoUrl},{projectFileName},{projectFileUrl},{dotnetVersion},{libraryName},{libraryVersion}");
                }
            }
        }

        // Write to file
        File.WriteAllText(outputPath, csv.ToString(), Encoding.UTF8);
    }

    private string EscapeCsvField(string field)
    {
        if (string.IsNullOrEmpty(field))
        {
            return "";
        }

        // If field contains comma, quote, or newline, wrap in quotes and escape quotes
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }

        return field;
    }
}
