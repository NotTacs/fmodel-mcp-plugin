using CUE4Parse.MappingsProvider;
using CUE4Parse.MappingsProvider.Jmap;
using CUE4Parse.MappingsProvider.Usmap;

namespace FModelMcpServer.Providers;

/// <summary>
/// FModel downloads .usmap/.jmap mappings on demand from a configurable API endpoint and caches them
/// under "&lt;OutputDirectory&gt;\.data" (see CUE4ParseViewModel.InitMappings). This server does not
/// reproduce that download flow (it needs FModel's endpoint settings + network access), so it only
/// picks up a mappings file that already exists in that same cache directory, or one explicitly passed
/// in via the `mappings_path` parameter on set_active_instance.
///
/// TODO: if you rely on mappings for a game FModel hasn't already cached one for, run FModel itself
/// once (it will download + cache the mappings), or pass mappings_path explicitly.
/// </summary>
public static class MappingsLocator
{
    public static string? TryFindCached(string outputDirectory)
    {
        if (string.IsNullOrWhiteSpace(outputDirectory)) return null;

        var mappingsFolder = Path.Combine(outputDirectory, ".data");
        if (!Directory.Exists(mappingsFolder)) return null;

        return new DirectoryInfo(mappingsFolder)
            .GetFiles("*.usmap", SearchOption.TopDirectoryOnly)
            .Concat(new DirectoryInfo(mappingsFolder).GetFiles("*.jmap", SearchOption.TopDirectoryOnly))
            .Concat(new DirectoryInfo(mappingsFolder).GetFiles("*.jmap.gz", SearchOption.TopDirectoryOnly))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault()
            ?.FullName;
    }

    public static ITypeMappingsProvider Load(string mappingsPath) =>
        mappingsPath.EndsWith(".jmap", StringComparison.OrdinalIgnoreCase) ||
        mappingsPath.EndsWith(".jmap.gz", StringComparison.OrdinalIgnoreCase)
            ? new JmapTypeMappingsProvider(mappingsPath)
            : new FileUsmapTypeMappingsProvider(mappingsPath);
}
