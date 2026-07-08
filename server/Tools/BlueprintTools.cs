using System.ComponentModel;
using System.Text.RegularExpressions;
using CUE4Parse.UE4.Assets;
using CUE4Parse.UE4.Objects.UObject;
using CUE4Parse.UE4.Objects.UObject.Editor;
using FModelMcpServer.Models;
using FModelMcpServer.Providers;
using ModelContextProtocol.Server;

namespace FModelMcpServer.Tools;

[McpServerToolType]
public static class BlueprintTools
{
    [McpServerTool(Name = "decompile_blueprint")]
    [Description(
        "Decompile a Blueprint package to pseudo-C++, using the same CUE4Parse Kismet decompiler FModel's " +
        "own 'Decompile' context-menu action uses. Requires FModel's 'Show Decompile Option' setting to be " +
        "enabled (mirrors FModel's own gate) unless force=true is passed.")]
    public static string DecompileBlueprint(
        SessionState session,
        [Description("Package path of the Blueprint, e.g. \"/Game/Weapons/BP_Rifle.uasset\".")] string package_path,
        [Description("Decompile even if FModel's 'Show Decompile Option' setting is disabled.")] bool force = false)
        => ToolResponse.Run(() =>
        {
            if (!force && !session.ShowDecompileOptionEnabled)
            {
                throw new FModelToolException(
                    "DECOMPILE_OPTION_DISABLED",
                    "Blueprint decompilation is disabled: FModel's 'Show Decompile Option' setting is off. " +
                    "Enable it in FModel (Settings > Advanced Options > Show Decompile Option) and reload, " +
                    "or call this tool again with force=true to bypass the check.",
                    new { package_path });
            }

            var provider = session.RequireProvider();
            var file = AssetResolver.Resolve(provider, package_path);

            if (file.Extension is not ("uasset" or "umap"))
            {
                throw new FModelToolException(
                    "NOT_A_PACKAGE",
                    $"'{package_path}' is a .{file.Extension} file, not a uasset/umap package.",
                    new { extension = file.Extension });
            }

            // Cooked metadata (default property values etc.) lives in a sibling ".o.uasset" editor
            // package and is optional - FModel silently proceeds without it if missing.
            UClassCookedMetaData? cookedMetaData = null;
            try
            {
                var editorPkg = provider.LoadPackage(file.Path.Replace(".uasset", ".o.uasset"));
                cookedMetaData = editorPkg.GetExport<UClassCookedMetaData>("CookedClassMetaData");
            }
            catch
            {
                // No editor package for this asset - expected for most games/assets.
            }

            IPackage pkg;
            try
            {
                pkg = provider.LoadPackage(file);
            }
            catch (Exception ex)
            {
                throw new FModelToolException(
                    "PACKAGE_LOAD_FAILED",
                    $"Failed to load package '{package_path}': {ex.Message}",
                    new { package_path });
            }

            var cppList = new List<string>();
            for (var i = 0; i < pkg.ExportMapLength; i++)
            {
                var pointer = new FPackageIndex(pkg, i + 1).ResolvedObject;
                if (pointer?.Object is null && pointer.Class?.Object?.Value is null)
                    continue;

                var dummy = ((AbstractUePackage)pkg).ConstructObject(pointer.Class, pkg);
                if (dummy is not UClass || pointer.Object.Value is not UClass blueprint)
                    continue;

                try
                {
                    cppList.Add(blueprint.DecompileBlueprintToPseudo(cookedMetaData));
                }
                catch (Exception ex)
                {
                    cppList.Add($"// Failed to decompile export '{blueprint.Name}': {ex.Message}");
                }
            }

            if (cppList.Count == 0)
            {
                throw new FModelToolException(
                    "NO_BLUEPRINT_CLASS_FOUND",
                    $"'{package_path}' does not contain a Blueprint-generated class (no UClass export found). " +
                    "It may be a data-only asset, or FModel/CUE4Parse may not support this game's Blueprint " +
                    "bytecode format yet.",
                    new { package_path });
            }

            var cpp = cppList.Count > 1 ? string.Join("\n\n", cppList) : cppList[0];

            // Mirrors FModel's own cosmetic cleanup pass over the decompiler's raw pseudocode.
            if (file.Path.Contains("_Verse.uasset"))
            {
                cpp = Regex.Replace(cpp, "__verse_0x[a-fA-F0-9]{8}_", "");
            }
            cpp = Regex.Replace(cpp, @"CallFunc_([A-Za-z0-9_]+)_ReturnValue", "$1");
            cpp = Regex.Replace(cpp, @"K2Node_DynamicCast_([A-Za-z0-9_]+)", "$1");
            cpp = Regex.Replace(cpp, @"K2Node_([A-Za-z0-9_]+)", "$1");

            return new
            {
                package_path,
                classes_decompiled = cppList.Count,
                had_cooked_metadata = cookedMetaData is not null,
                pseudocode = cpp,
            };
        });
}
