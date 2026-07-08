using System.ComponentModel;
using CUE4Parse.UE4.Assets.Exports.Animation;
using CUE4Parse.UE4.Assets.Exports.Material;
using CUE4Parse.UE4.Assets.Exports.Nanite;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Meshes;
using CUE4Parse_Conversion.Textures;
using CUE4Parse_Conversion.UEFormat.Enums;
using FModelMcpServer.Models;
using FModelMcpServer.Providers;
using ModelContextProtocol.Server;

namespace FModelMcpServer.Tools;

[McpServerToolType]
public static class MeshExportTools
{
    /// <summary>Formats CUE4Parse-Conversion actually implements today - EMeshFormat.OBJ exists in the
    /// enum but is explicitly marked "Not Implemented" upstream, so we reject it early with a clear
    /// error rather than letting the exporter fail deep inside TryWriteToDir.</summary>
    private static readonly HashSet<string> SupportedMeshFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(EMeshFormat.ActorX), nameof(EMeshFormat.Gltf2), nameof(EMeshFormat.UEFormat)
    };

    [McpServerTool(Name = "export_mesh")]
    [Description(
        "Export a StaticMesh/SkeletalMesh/Skeleton from a package to disk using CUE4Parse-Conversion's own " +
        "exporter (the same one FModel's 'Save Model(s)' action uses). Supported mesh_format values: " +
        "ActorX (.psk/.pskx), Gltf2 (.glb), UEFormat (.uemodel). Returns the absolute path(s) written.")]
    public static string ExportMesh(
        SessionState session,
        [Description("Package path, e.g. \"/Game/Characters/Hero_Skeleton.uasset\".")] string package_path,
        [Description("Optional: export only this export by name, if the package has multiple mesh exports.")] string? object_name = null,
        [Description("ActorX, Gltf2, or UEFormat. Defaults to UEFormat (FModel's own default).")] string mesh_format = "UEFormat",
        [Description("Directory to export into. Defaults to FModel's own configured Model export directory.")] string? output_directory = null)
        => ToolResponse.Run(() =>
        {
            if (!SupportedMeshFormats.Contains(mesh_format))
            {
                throw new FModelToolException(
                    "UNSUPPORTED_MESH_FORMAT",
                    $"'{mesh_format}' is not a supported mesh export format. Supported: " +
                    string.Join(", ", SupportedMeshFormats) + ". (OBJ exists in CUE4Parse-Conversion's enum " +
                    "but is not implemented upstream.)",
                    new { requested = mesh_format, supported = SupportedMeshFormats });
            }

            var provider = session.RequireProvider();
            var (_, config) = session.RequireActiveConfig();
            var file = AssetResolver.Resolve(provider, package_path);

            if (file.Extension is not ("uasset" or "umap"))
            {
                throw new FModelToolException(
                    "NOT_A_PACKAGE",
                    $"'{package_path}' is a .{file.Extension} file, not a uasset/umap package.",
                    new { extension = file.Extension });
            }

            var exports = provider.LoadPackage(file).GetExports().ToList();
            var meshCandidates = exports.Where(e => e is UStaticMesh or USkeletalMesh or USkeleton).ToList();

            if (meshCandidates.Count == 0)
            {
                throw new FModelToolException(
                    "NO_MESH_IN_PACKAGE",
                    $"'{package_path}' has no StaticMesh/SkeletalMesh/Skeleton export to export as a mesh. " +
                    $"Exports found: {string.Join(", ", exports.Select(e => e.ExportType).Distinct())}.",
                    new { package_path });
            }

            var target = object_name is null
                ? meshCandidates[0]
                : meshCandidates.FirstOrDefault(e => e.Name.Equals(object_name, StringComparison.OrdinalIgnoreCase));

            if (target is null)
            {
                throw new FModelToolException(
                    "MESH_EXPORT_NOT_FOUND",
                    $"No mesh export named '{object_name}' in '{package_path}'. Available mesh exports: " +
                    string.Join(", ", meshCandidates.Select(e => e.Name)),
                    new { package_path, object_name });
            }

            if (meshCandidates.Count > 1 && object_name is null)
            {
                // Ambiguous - exporting "all meshes silently" without being asked is exactly the kind of
                // broad/implicit action the safety requirements call out; make the caller be explicit.
                throw new FModelToolException(
                    "MULTIPLE_MESHES_FOUND",
                    $"'{package_path}' contains {meshCandidates.Count} mesh exports. Pass object_name to pick " +
                    "one: " + string.Join(", ", meshCandidates.Select(e => e.Name)),
                    new { candidates = meshCandidates.Select(e => e.Name).ToList() });
            }

            var options = new ExporterOptions
            {
                LodFormat = ELodFormat.FirstLod,
                MeshFormat = Enum.Parse<EMeshFormat>(mesh_format, ignoreCase: true),
                NaniteMeshFormat = ENaniteMeshFormat.OnlyNaniteLOD,
                MaterialFormat = EMaterialFormat.FirstLayer,
                TextureFormat = ETextureFormat.Png,
                SocketFormat = ESocketFormat.Bone,
                CompressionFormat = EFileCompressionFormat.ZSTD,
                Platform = config.TexturePlatform,
                ExportMorphTargets = true,
                ExportMaterials = true,
                ExportHdrTexturesAsHdr = true,
            };

            var outDir = new DirectoryInfo(string.IsNullOrWhiteSpace(output_directory) ? session.ModelDirectory : output_directory);

            bool success;
            string label;
            string savedFilePath;
            try
            {
                Directory.CreateDirectory(outDir.FullName);
                success = new Exporter(target, options).TryWriteToDir(outDir, out label, out savedFilePath);
            }
            catch (NotSupportedException ex)
            {
                throw new FModelToolException(
                    "MESH_EXPORT_UNSUPPORTED",
                    $"CUE4Parse-Conversion does not support exporting a '{target.ExportType}': {ex.Message}",
                    new { package_path, export_type = target.ExportType });
            }
            catch (Exception ex)
            {
                throw new FModelToolException(
                    "MESH_EXPORT_FAILED",
                    $"Export threw an exception: {ex.Message}",
                    new { package_path });
            }

            if (!success)
            {
                throw new FModelToolException(
                    "MESH_EXPORT_FAILED",
                    $"Exporter reported failure writing '{target.Name}' (format: {mesh_format}). This can happen " +
                    "for meshes with unsupported features for the chosen format - try a different mesh_format.",
                    new { package_path, mesh_format });
            }

            return new
            {
                package_path,
                exported_object = target.Name,
                asset_class = target.ExportType,
                mesh_format,
                label,
                absolute_path = Path.GetFullPath(savedFilePath),
            };
        });
}
