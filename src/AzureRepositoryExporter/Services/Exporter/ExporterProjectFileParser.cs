using System.Text.RegularExpressions;
using System.Xml.Linq;

public class ExporterProjectFileParser
{
    public ExporterProjectFileData? Parse(string xmlContent)
    {
        // Skip invalid content
        if(xmlContent.StartsWith("<<<<<<< .merge_file"))
            return null;

        var doc = XDocument.Parse(xmlContent);
        var data = new ExporterProjectFileData
        {
            DotnetFrameworkVersion = ExtractDotnetVersion(doc),
            ReferencedLibraries = ExtractReferencedLibraries(doc)
        };

        return data;
    }

    private static string? ExtractDotnetVersion(XDocument doc)
    {
        var ns = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;

        // Try SDK-style project: <TargetFramework>netcoreapp2.1</TargetFramework>
        var targetFramework = doc.Descendants(ns + "TargetFramework").FirstOrDefault()?.Value;
        if (!string.IsNullOrWhiteSpace(targetFramework))
            return targetFramework;

        // Try legacy project: <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
        var targetFrameworkVersion = doc.Descendants(ns + "TargetFrameworkVersion").FirstOrDefault()?.Value;
        if (!string.IsNullOrWhiteSpace(targetFrameworkVersion))
            return targetFrameworkVersion;

        return null;
    }

    private static List<ExporterProjectLibraryData> ExtractReferencedLibraries(XDocument doc)
    {
        var libraries = new List<ExporterProjectLibraryData>();
        var ns = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;

        // Extract PackageReference elements (SDK-style and modern projects)
        var packageReferences = doc.Descendants(ns + "PackageReference");
        foreach (var packageRef in packageReferences)
        {
            var name = packageRef.Attribute("Include")?.Value;
            var version = packageRef.Attribute("Version")?.Value;

            if (!string.IsNullOrWhiteSpace(name))
            {
                libraries.Add(new ExporterProjectLibraryData
                {
                    Name = name,
                    Version = string.IsNullOrWhiteSpace(version) ? "Unknown" : version
                });
            }
        }

        // Extract Reference elements (legacy projects with assembly references)
        var references = doc.Descendants(ns + "Reference");
        foreach (var reference in references)
        {
            var includeAttr = reference.Attribute("Include")?.Value;
            if (string.IsNullOrWhiteSpace(includeAttr))
                continue;

            var hintPath = reference.Element(ns + "HintPath")?.Value;
            string? name = null;
            string? version = null;

            // Try to extract version from HintPath first (e.g., "packages\Newtonsoft.Json.12.0.3\lib\...")
            if (!string.IsNullOrWhiteSpace(hintPath))
            {
                var hintPathMatch = Regex.Match(hintPath, @"\\packages\\([^\\]+?)\.(\d+(?:\.\d+)+)\\");
                if (hintPathMatch.Success)
                {
                    name = hintPathMatch.Groups[1].Value;
                    version = hintPathMatch.Groups[2].Value;
                }
            }

            // Fall back to parsing Include attribute (e.g., "Newtonsoft.Json, Version=12.0.0.0, ...")
            if (string.IsNullOrWhiteSpace(version))
            {
                var parts = includeAttr.Split(',').Select(p => p.Trim()).ToList();
                if (parts.Count > 0)
                {
                    name = parts[0];

                    var versionPart = parts.FirstOrDefault(p => p.StartsWith("Version=", StringComparison.OrdinalIgnoreCase));
                    if (versionPart != null)
                    {
                        version = versionPart["Version=".Length..];
                    }
                }
            }

            // If we still don't have a name, use the first part of Include
            if (string.IsNullOrWhiteSpace(name))
            {
                name = includeAttr.Split(',')[0].Trim();
            }

            // Only add if we have a name
            if (!string.IsNullOrWhiteSpace(name))
            {
                libraries.Add(new ExporterProjectLibraryData
                {
                    Name = name,
                    Version = string.IsNullOrWhiteSpace(version) ? "Unknown" : version
                });
            }
        }

        return libraries;
    }
}
