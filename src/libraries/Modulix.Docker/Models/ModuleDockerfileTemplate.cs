using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Modulix.Docker.Models;

/// <summary>
/// Defines the stored per-version Dockerfile template and its build-time variables.
/// </summary>
public static partial class ModuleDockerfileTemplate
{
    /// <summary>
    /// Reserved filename used to snapshot an explicitly selected template.
    /// </summary>
    public const string SnapshotFileName = ".modulix-dockerfile-template";

    /// <summary>
    /// Gets the path of a packaged module Dockerfile resource.
    /// </summary>
    public static string GetResourcePath(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "Resources", "Module", fileName);

    internal static string Render(string template, string entryDllName, int port)
    {
        var entryDll = JsonEncodedText.Encode(entryDllName).ToString();
        return Placeholders().Replace(template, match => match.Value switch
        {
            "{{BASE_IMAGE}}" => "mcr.microsoft.com/dotnet/aspnet:10.0",
            "{{ENTRY_DLL}}" => entryDll,
            _ => port.ToString(CultureInfo.InvariantCulture)
        });
    }

    [GeneratedRegex(@"\{\{(?:BASE_IMAGE|ENTRY_DLL|PORT)\}\}")]
    private static partial Regex Placeholders();
}
