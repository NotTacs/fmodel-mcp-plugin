using System.ComponentModel;
using CUE4Parse.UE4.Assets;
using CUE4Parse.UE4.Assets.Exports;
using FModelMcpServer.Models;
using FModelMcpServer.Providers;
using ModelContextProtocol.Server;
using Newtonsoft.Json;

namespace FModelMcpServer.Tools;

[McpServerToolType]
public static class AssetJsonTools
{
    /// <summary>Safety valve for huge packages (e.g. big DataTables/UWorlds) - matches the ask
    /// ("truncated plus a summary if it's huge") rather than ever dumping unbounded text.</summary>
    private const int DefaultMaxChars = 250_000;

    [McpServerTool(Name = "read_asset_json")]
    [Description(
        "Read a uasset/umap package's exports as JSON, exactly as FModel's own 'Extract' feature would " +
        "serialize them (same CUE4Parse export objects, same Newtonsoft serialization). Returns a summary " +
        "(export names/classes) plus the JSON, truncated with truncated=true if it exceeds max_chars.")]
    public static string ReadAssetJson(
        SessionState session,
        [Description("Package path as returned by search_packages, e.g. \"/Game/Characters/Hero.uasset\" (extension optional).")] string package_path,
        [Description("Optional: read only this one export, by name or numeric export index, instead of the whole package.")] string? object_name = null,
        [Description("Truncate the returned JSON text to this many characters (still reports the full summary either way).")] int max_chars = DefaultMaxChars)
        => ToolResponse.Run(() =>
        {
            var provider = session.RequireProvider();
            var file = AssetResolver.Resolve(provider, package_path);

            if (file.Extension is not ("uasset" or "umap"))
            {
                throw new FModelToolException(
                    "NOT_A_PACKAGE",
                    $"'{package_path}' is a .{file.Extension} file, not a uasset/umap package that can be read as JSON.",
                    new { extension = file.Extension });
            }

            IPackage package;
            try
            {
                package = provider.LoadPackage(file);
            }
            catch (Exception ex)
            {
                throw new FModelToolException(
                    "PACKAGE_LOAD_FAILED",
                    $"Failed to load package '{package_path}': {ex.Message}. If this game needs mappings " +
                    "(.usmap) and none are loaded, that's the most likely cause - check get_active_instance.",
                    new { package_path });
            }

            List<UObject> exports;
            if (object_name is null)
            {
                exports = package.GetExports().ToList();
            }
            else
            {
                var index = int.TryParse(object_name, out var parsed) ? parsed : package.GetExportIndex(object_name);
                if (index < 0 || index >= package.ExportMapLength)
                {
                    throw new FModelToolException(
                        "EXPORT_NOT_FOUND",
                        $"No export named or indexed '{object_name}' in '{package_path}' " +
                        $"(package has {package.ExportMapLength} exports).",
                        new { package_path, object_name });
                }

                exports = package.GetExports(index, 1).ToList();
            }

            var json = JsonConvert.SerializeObject(exports, Formatting.Indented);
            var truncated = max_chars > 0 && json.Length > max_chars;

            return new
            {
                package_path,
                export_count_in_package = package.ExportMapLength,
                exports_returned = exports.Select(e => new { name = e.Name, asset_class = e.ExportType }).ToList(),
                truncated,
                json = truncated ? json[..max_chars] : json,
            };
        });
}
