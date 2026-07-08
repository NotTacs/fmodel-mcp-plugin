using System.ComponentModel;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using FModelMcpServer.Models;
using ModelContextProtocol.Server;

namespace FModelMcpServer.Tools;

[McpServerToolType]
public static class SearchTools
{
    /// <summary>Hard safety cap - independent of whatever `limit` the caller asks for.</summary>
    private const int MaxResultsHardCap = 500;
    private const int DefaultLimit = 100;

    /// <summary>Loading a package to resolve its class is comparatively expensive; only do it for
    /// small result sets unless the caller explicitly widens the cap.</summary>
    private const int MaxClassResolutionWithoutOptIn = 50;

    [McpServerTool(Name = "search_packages")]
    [Description(
        "Search for packages/assets in the active FModel instance by path substring, path prefix, and/or " +
        "extension. Fast by default (path-only match); pass resolve_class=true to also open each matched " +
        "package and report its asset class / has_mesh / has_blueprint - capped at 50 results unless you " +
        "narrow the search, since that requires actually loading each package.")]
    public static string SearchPackages(
        SessionState session,
        [Description("Case-insensitive substring to match anywhere in the package path, e.g. \"BP_Rifle\".")] string? query = null,
        [Description("Case-insensitive path prefix filter, e.g. \"/Game/Characters/\".")] string? path_prefix = null,
        [Description("Restrict to these file extensions (without the dot), e.g. [\"uasset\"] or [\"umap\"]. Defaults to uasset+umap only.")] string[]? extensions = null,
        [Description("Max results to return (hard-capped at 500 regardless of what you pass).")] int limit = DefaultLimit,
        [Description("Zero-based offset into the (deterministically ordered) match list, for pagination.")] int offset = 0,
        [Description("Also load each matched package to report asset_class/has_mesh/has_blueprint. Capped at 50 results - narrow query/path_prefix/extensions/limit to use it on more.")] bool resolve_class = false)
        => ToolResponse.Run(() =>
        {
            var provider = session.RequireProvider();
            var effectiveLimit = Math.Clamp(limit, 1, MaxResultsHardCap);
            var extSet = (extensions is { Length: > 0 } ? extensions : ["uasset", "umap"])
                .Select(e => e.TrimStart('.'))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var matches = provider.Files.Values
                .Where(f => f.IsUePackage && extSet.Contains(f.Extension))
                .Where(f => path_prefix is null || f.Path.StartsWith(path_prefix.TrimStart('/'), StringComparison.OrdinalIgnoreCase)
                                               || f.Path.StartsWith(path_prefix, StringComparison.OrdinalIgnoreCase))
                .Where(f => query is null || f.Path.Contains(query, StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var totalMatchCount = matches.Count;
            var page = matches.Skip(offset).Take(effectiveLimit).ToList();

            if (resolve_class && page.Count > MaxClassResolutionWithoutOptIn)
            {
                throw new FModelToolException(
                    "RESULT_SET_TOO_LARGE_FOR_CLASS_RESOLUTION",
                    $"resolve_class=true was requested for {page.Count} results, but that requires loading " +
                    $"every matched package. Narrow your search (query/path_prefix/extensions/limit) to " +
                    $"{MaxClassResolutionWithoutOptIn} or fewer results, or call again with resolve_class=false.",
                    new { matchedInPage = page.Count, cap = MaxClassResolutionWithoutOptIn });
            }

            var results = page.Select(f =>
            {
                string? assetClass = null;
                bool? hasMesh = null;
                bool? hasBlueprint = null;

                if (resolve_class)
                {
                    try
                    {
                        var exports = provider.LoadPackage(f).GetExports().ToList();
                        var main = exports.FirstOrDefault(e => e.Name.Equals(f.NameWithoutExtension, StringComparison.OrdinalIgnoreCase))
                                   ?? exports.FirstOrDefault();
                        assetClass = main?.ExportType;
                        hasMesh = exports.Any(e => e is UStaticMesh or USkeletalMesh or USkeleton);
                        hasBlueprint = exports.Any(e => e.ExportType.EndsWith("BlueprintGeneratedClass", StringComparison.Ordinal));
                    }
                    catch (Exception ex)
                    {
                        assetClass = $"<failed to load: {ex.Message}>";
                    }
                }

                return new
                {
                    package_path = f.Path,
                    asset_name = f.NameWithoutExtension,
                    extension = f.Extension,
                    asset_class = assetClass,
                    has_mesh = hasMesh,
                    has_blueprint = hasBlueprint,
                };
            }).ToList();

            return new
            {
                totalMatchCount,
                offset,
                returned = results.Count,
                truncated = offset + results.Count < totalMatchCount,
                results,
            };
        });
}
