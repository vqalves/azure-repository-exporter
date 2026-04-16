# Azure Repository Exporter

A .NET tool that exports and analyzes Azure DevOps repository data, extracting C# project files (.csproj) and their library dependencies into a structured CSV report.

## Features

- Scans all repositories in an Azure DevOps project
- Downloads and analyzes C# project files (.csproj)
- Extracts .NET Framework versions and NuGet package dependencies
- Generates comprehensive CSV reports with:
  - Repository names and URLs
  - Project file names and URLs
  - .NET Framework versions
  - Referenced library names and versions
- Caches downloaded data for efficient re-processing

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Azure DevOps Personal Access Token (PAT) with appropriate permissions
- Access to an Azure DevOps organization and project

## Configuration

The application uses two configuration files for settings:

### `settings.json`
This is the base configuration file that should be committed to version control.

### `settings.local.json`
This file contains your actual credentials and local settings. **This file is gitignored and should never be committed.**

Create this file in `src/AzureRepositoryExporter/` with your actual values.

Values in `settings.local.json` override values in `settings.json`. If a value is not present in `settings.local.json`, the value from `settings.json` is used.

### Configuration Parameters

| Parameter | Description | Example |
|-----------|-------------|---------|
| `AzureDevOpsPAT` | Azure DevOps Personal Access Token | `abc123xyz...` |
| `AzureDevOpsOrganization` | Your Azure DevOps organization name | `mycompany` |
| `AzureDevOpsProject` | The project name to scan | `MyProject` |
| `CacheFolder` | Local path for caching downloaded files and database | `./cache` or `/tmp/azure-cache` |

**Note on Cache Folder:** The cache folder stores downloaded project files and a JSON database. The size can grow depending on the number of repositories and project files in your Azure DevOps project.

## Installation

1. Clone the repository:
```bash
git clone <repository-url>
cd azure_repository_exporter
```

2. Create your `settings.local.json` file:
```bash
cd src/AzureRepositoryExporter
cp settings.json settings.local.json
# Edit settings.local.json with your actual values
```

3. Restore dependencies:
```bash
dotnet restore
```

## Run the application

From the project root:
```bash
dotnet run --project src/AzureRepositoryExporter/AzureRepositoryExporter.csproj
```

## Output

The tool generates a CSV report at `<CacheFolder>/report.csv` with the following columns:

| Column | Description |
|--------|-------------|
| Nome do repositório | Repository name |
| URL do repositório | Azure DevOps repository URL |
| Nome do arquivo de projeto | Project file name (.csproj) |
| URL do arquivo de projeto | Azure DevOps URL to the project file |
| Versão do .NET Framework | Target .NET Framework version |
| Nome da library dependência | NuGet package name |
| Versão da library dependência | NuGet package version |

**CSV Structure:**
- One row per library dependency
- Repositories without project files show only repository information
- Project files without libraries show repository and project file information
- All data is properly escaped for CSV format